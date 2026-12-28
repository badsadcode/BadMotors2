using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using BadMotors.Core;
using BadMotors.Rendering;

namespace BadMotors.Cli;

/// <summary>
/// BadMotors for AI helpers: a Model Context Protocol server on stdin and stdout, with one JSON message on each line.
/// Its tools do what the app does, with the same files, and `preview` answers with a picture.
/// </summary>
internal sealed class McpServer : IDisposable
{
    private const int MostVehicles = 200;
    private const string Newest = "2025-06-18";
    private static readonly string[] Protocols = ["2024-11-05", "2025-03-26", Newest];
    private static readonly JsonSerializerOptions Plain = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>What a tool answers: facts, and maybe a picture.</summary>
    private sealed record Answer(JsonNode Facts, byte[]? Picture = null);

    /// <param name="ReadOnly">It changes nothing, so an AI may use it freely.</param>
    /// <param name="Inputs">A JSON schema for each argument.</param>
    private sealed record Tool(string Name, string Description, bool ReadOnly, Dictionary<string, JsonNode> Inputs, string[] Required, Func<JsonObject, Answer> Run);

    private readonly Tool[] _tools;
    private Snapshot? _snapshot;

    public McpServer()
    {
        JsonNode levels = Schema("""{"type": "array", "items": {"type": "integer", "minimum": 0, "maximum": 2}, "description": "0 = everything opens, 1 = closed, 2 = far away; default all three"}""");
        JsonNode folder = Schema("""{"type": "string", "description": "where to write, as an absolute path; default the exports folder of BadMotors"}""");
        _tools =
        [
            new("list_vehicles", "Every vehicle type by group, with the eras and jobs that can be combined with them.", true, [], [], _ => ListVehicles()),
            new("describe_vehicle", "All sliders and options of one vehicle, with their range and present value.", true, new() { ["recipe"] = RecipeSchema() }, ["recipe"], a => DescribeVehicle(Recipe(a["recipe"]))),
            new("preview", "Builds a vehicle and returns a picture of it with its triangle count and parts. Look before you export.", true, new()
            {
                ["recipe"] = RecipeSchema(),
                ["view"] = new JsonObject { ["type"] = "string", ["enum"] = Words(Cameras.All.Keys), ["description"] = "default quarter, from the front at an angle" },
                ["lod"] = Schema("""{"type": "integer", "minimum": 0, "maximum": 2}"""),
            }, ["recipe"], Preview),
            new("export_vehicle", "Writes game-ready GLB files, one per detail level, plus parts.csv and batch.json.", false, new()
            {
                ["recipe"] = RecipeSchema(), ["lods"] = levels, ["folder"] = folder,
                ["seeds"] = Schema("""{"type": "array", "items": {"type": "integer", "minimum": 0}, "maxItems": 200, "description": "one variation per seed; default just the seed in the recipe"}"""),
            }, ["recipe"], a => Export([Recipe(a["recipe"])], a)),
            new("export_batch", "The same for many recipes at once, with one parts list for all of them.", false, new()
            {
                ["recipes"] = new JsonObject { ["type"] = "array", ["items"] = RecipeSchema(), ["minItems"] = 1, ["maxItems"] = MostVehicles }, ["lods"] = levels.DeepClone(), ["folder"] = folder.DeepClone(),
            }, ["recipes"], a => Export([.. (a["recipes"] as JsonArray ?? throw new FormatException("recipes must be a list.")).Select(Recipe)], a)),
            new("list_garage", "The vehicles saved in the app, with their recipes.", true, [], [], _ => ListGarage()),
            new("save_to_garage", "Saves a vehicle under a name; it appears in the app at once. A name already in use is refused unless replace is true.", false, new()
            {
                ["name"] = Schema("""{"type": "string"}"""), ["recipe"] = RecipeSchema(), ["replace"] = Schema("""{"type": "boolean"}"""),
            }, ["name", "recipe"], SaveToGarage),
            new("current_vehicle", "The vehicle on the screen of the app right now.", true, [], [], _ => CurrentVehicle()),
            new("show_in_app", "Puts a vehicle on the screen of the running app. The user can undo it.", false, new() { ["recipe"] = RecipeSchema() }, ["recipe"], ShowInApp),
        ];
    }

    private static JsonNode Schema(string json) => JsonNode.Parse(json)!;
    private static JsonArray Words(IEnumerable<string> words) => new([.. words.Select(w => (JsonNode)w)]);

    private static JsonObject RecipeSchema() => new()
    {
        ["type"] = "object",
        ["description"] = "A vehicle. `set` overrides sliders and options; ask describe_vehicle what a type accepts. Anything left out comes from the type, era and job.",
        ["required"] = Words(["type", "era"]),
        ["properties"] = new JsonObject
        {
            ["type"] = Schema("""{"type": "string", "description": "from list_vehicles"}"""),
            ["era"] = new JsonObject { ["type"] = "string", ["enum"] = Words(CarEra.All.Select(e => e.Id)) },
            ["purpose"] = new JsonObject { ["type"] = "string", ["enum"] = Words(CarJob.All.Select(j => j.Id)), ["description"] = "the job; default civilian" },
            ["seed"] = Schema("""{"type": "integer", "minimum": 0, "description": "0 is the pure design, any other number a small variation"}"""),
            ["paint"] = Schema("""{"type": "string", "description": "#rrggbb"}"""),
            ["text"] = Schema("""{"type": "string", "description": "lettering on the flanks, 18 characters"}"""),
            ["number"] = Schema("""{"type": "string", "description": "number on the flanks, 6 characters"}"""),
            ["ink"] = Schema("""{"type": "string", "description": "lettering colour, #rrggbb"}"""),
            ["art"] = Schema("""{"type": "string", "description": "name of a picture somebody painted on it; keep it as it is"}"""),
            ["set"] = Schema("""{"type": "object", "description": "for example {\"length\": 4.9, \"lift\": 0.4, \"armour\": \"full\", \"condition\": 35}", "additionalProperties": {"type": ["number", "string"]}}"""),
        },
    };

    // ---------------------------------------------------------------- the conversation

    /// <summary>Answers until the other side hangs up.</summary>
    public void Serve(TextReader input, TextWriter output)
    {
        while (input.ReadLine() is { } line)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            if (Handle(line) is not { } answer) continue;
            output.Write(answer.ToJsonString(Plain) + "\n");
            output.Flush();
        }
    }

    /// <returns>Null for a message that wants no answer.</returns>
    private JsonObject? Handle(string line)
    {
        JsonNode? message;
        try { message = JsonNode.Parse(line); }
        catch (JsonException) { return Error(null, -32700, "Not JSON"); }
        if (message is not JsonObject request) return Error(null, -32600, "One request per line, please");
        if (request["id"] is not { } id) return null; // a notification
        var parameters = request["params"] as JsonObject ?? [];
        switch (Word(request["method"]))
        {
            case "initialize": return Result(id, Introduce(Word(parameters["protocolVersion"])));
            case "ping": return Result(id, new JsonObject());
            case "tools/list": return Result(id, new JsonObject { ["tools"] = new JsonArray([.. _tools.Select(Describe)]) });
            case "tools/call":
                string? name = Word(parameters["name"]);
                return _tools.FirstOrDefault(t => t.Name == name) is { } tool ? Result(id, Use(tool, parameters["arguments"] as JsonObject ?? [])) : Error(id, -32602, "Unknown tool: " + name);
            case var other: return Error(id, -32601, "Unknown method: " + other);
        }
    }

    private static string? Word(JsonNode? node) => node is JsonValue value && value.TryGetValue(out string? text) ? text : null;
    private static JsonObject Result(JsonNode id, JsonNode result) => new() { ["jsonrpc"] = "2.0", ["id"] = id.DeepClone(), ["result"] = result };
    private static JsonObject Error(JsonNode? id, int code, string message) => new() { ["jsonrpc"] = "2.0", ["id"] = id?.DeepClone(), ["error"] = new JsonObject { ["code"] = code, ["message"] = message } };

    private static JsonObject Introduce(string? protocol) => new()
    {
        ["protocolVersion"] = Protocols.Contains(protocol) ? protocol : Newest,
        ["capabilities"] = new JsonObject { ["tools"] = new JsonObject() },
        ["serverInfo"] = new JsonObject { ["name"] = "badmotors", ["version"] = typeof(McpServer).Assembly.GetName().Version!.ToString(3) },
        ["instructions"] = "Builds low-poly, game-ready vehicles from recipes. Start with list_vehicles, use describe_vehicle for the settings of a type, look at the result with preview, then export or save it to the garage. Lengths are metres.",
    };

    private static JsonNode Describe(Tool tool) => new JsonObject
    {
        ["name"] = tool.Name, ["description"] = tool.Description,
        ["inputSchema"] = new JsonObject
        {
            ["type"] = "object", ["properties"] = new JsonObject(tool.Inputs.Select(i => KeyValuePair.Create(i.Key, (JsonNode?)i.Value.DeepClone()))),
            ["required"] = Words(tool.Required), ["additionalProperties"] = false,
        },
        ["annotations"] = new JsonObject { ["readOnlyHint"] = tool.ReadOnly, ["destructiveHint"] = false, ["openWorldHint"] = false },
    };

    /// <summary>What goes wrong in a tool is told to the AI, so that it can try something else.</summary>
    private static JsonObject Use(Tool tool, JsonObject arguments)
    {
        try
        {
            if (tool.Required.FirstOrDefault(r => arguments[r] is null) is { } missing) throw new FormatException($"{missing} is missing.");
            var (facts, picture) = tool.Run(arguments);
            var content = new JsonArray();
            if (picture is not null) content.Add(new JsonObject { ["type"] = "image", ["data"] = Convert.ToBase64String(picture), ["mimeType"] = "image/png" });
            content.Add(new JsonObject { ["type"] = "text", ["text"] = facts.ToJsonString(Plain) });
            return new() { ["content"] = content };
        }
        catch (Exception e)
        {
            return new() { ["content"] = new JsonArray(new JsonObject { ["type"] = "text", ["text"] = e.Message }), ["isError"] = true };
        }
    }

    // ---------------------------------------------------------------- arguments

    private static readonly string[] Known = ["type", "era", "purpose", "seed", "paint", "text", "number", "ink", "art", "set"];

    /// <summary>Tells what was wrong with a recipe instead of quietly dropping it.</summary>
    private static CarRecipe Recipe(JsonNode? json)
    {
        if (json is not JsonObject o || Word(o["type"]) is null || Word(o["era"]) is null) throw new FormatException("A recipe must be an object with a type and an era.");
        if (o.Select(p => p.Key).FirstOrDefault(k => !Known.Contains(k)) is { } strange) throw new FormatException($"A recipe has no \"{strange}\". Sliders and options go into set.");
        var recipe = CarRecipe.FromJson(o.ToJsonString());
        Designer.Design(recipe);
        PictureGallery.LoadBeside(Path.Combine(HomeFolder.Location, "recipe"), recipe);
        PictureGallery.LoadBeside(Path.Combine(HomeFolder.Garage.Folder, "recipe"), recipe);
        return recipe;
    }

    private static int[] Levels(JsonNode? json)
    {
        int[] lods = json is null ? [0, 1, 2] : [.. (json as JsonArray ?? throw new FormatException("lods must be a list.")).Select(n => (int)n!).Distinct()];
        return lods.Length > 0 && lods.All(l => l is >= 0 and <= 2) ? lods : throw new FormatException("lods must be some of 0, 1 and 2.");
    }

    // ---------------------------------------------------------------- tools

    private static JsonObject Facts(Car car) => new()
    {
        ["triangles"] = car.Triangles, ["parts"] = Words(car.Parts.Select(p => p.Node.Name)), ["vehicle"] = GlbWriter.Describe(car), ["colour"] = car.LookOf(Material.Paint).Colour,
    };

    private static Answer ListVehicles()
    {
        var groups = new JsonObject();
        foreach (var group in CarType.All.GroupBy(t => t.Group!))
            groups[group.Key] = new JsonArray([.. group.Select(t =>
            {
                var type = new JsonObject { ["type"] = t.Id, ["name"] = t.Label };
                if (t.Home is not null) type["home_era"] = t.Home;
                if (t.Shape is not null) type["note"] = "era and job do not apply";
                return (JsonNode)type;
            })]);
        return new(new JsonObject
        {
            ["groups"] = groups, ["eras"] = new JsonObject(CarEra.All.Select(e => KeyValuePair.Create(e.Id, (JsonNode?)e.Label))), ["jobs"] = Words(CarJob.All.Select(j => j.Id)),
        });
    }

    private static Answer DescribeVehicle(CarRecipe recipe)
    {
        var car = CarBuilder.Build(recipe);
        var design = car.Design;
        JsonObject facts = Facts(car), sliders = [], options = [];
        foreach (var slider in CarControl.All)
        {
            if (!design.Applies(slider.Key) || design.Number(slider.Key) is not { } value) continue;
            var (min, max) = slider.RangeOn(CarType.Get(recipe.Type));
            sliders[slider.Key] = new JsonObject { ["name"] = slider.Label, ["group"] = slider.Group, ["min"] = min, ["max"] = max, ["value"] = Maths.Fixed(value, 3) };
        }
        foreach (var option in CarOption.All.Where(o => design.Applies(o.Key)))
            options[option.Key] = new JsonObject { ["value"] = design.Choice(option.Key), ["choices"] = new JsonObject(option.Answers.Select(x => KeyValuePair.Create(x.Id, (JsonNode?)x.Label))) };
        (facts["sliders"], facts["options"]) = (sliders, options);
        return new(facts);
    }

    private Answer Preview(JsonObject a)
    {
        var car = CarBuilder.Build(Recipe(a["recipe"]) with { Lod = a["lod"] is { } lod ? Levels(new JsonArray(lod.DeepClone()))[0] : 0 });
        var (yaw, pitch) = Cameras.Get(Word(a["view"]) ?? "quarter");
        var model = Model.Of(car, CarPaint.Of(car, 0.75));
        return new(Facts(car), Camera.Take(model, View.Of(model.Min, model.Max, 800, 500, yaw, pitch)).ToPng());
    }

    /// <summary>Only opened when somebody wants a picture.</summary>
    private Snapshot Camera => _snapshot ??= new();

    private static Answer Export(List<CarRecipe> recipes, JsonObject a)
    {
        string folder = Word(a["folder"]) ?? HomeFolder.Exports;
        if (!Path.IsPathFullyQualified(folder)) throw new FormatException("folder must be an absolute path.");
        long[]? seeds = a["seeds"] is JsonArray { Count: > 0 } list ? [.. list.Select(n => (long)n!).Distinct()] : null;
        var jobs = Batch.Plan(recipes, seeds, Levels(a["lods"]));
        if (jobs.Count > MostVehicles) throw new FormatException($"At most {MostVehicles} vehicles at a time.");

        var (files, entries) = (new List<string>(), new List<JsonObject>());
        foreach (var job in jobs)
        {
            var (made, entry) = Batch.Make(job);
            files.AddRange(Batch.Save(folder, made));
            entries.Add(entry);
        }
        files.AddRange(Batch.Save(Path.Combine(folder, Batch.ListFolder(jobs)), Batch.Lists(entries)));
        var vehicles = entries.Select(e => (JsonNode)new JsonObject { ["name"] = e["name"]!.DeepClone(), ["triangles"] = new JsonArray([.. e["lods"]!.AsArray().Select(l => l!["triangles"]!.DeepClone())]) });
        return new(new JsonObject { ["folder"] = folder, ["files"] = Words(files), ["vehicles"] = new JsonArray([.. vehicles]) });
    }

    private static JsonNode Json(CarRecipe recipe) => JsonNode.Parse(recipe.ToJson(false))!;

    private static Answer ListGarage() =>
        new(new JsonObject { ["garage"] = new JsonArray([.. HomeFolder.Garage.List().Select(c => (JsonNode)new JsonObject { ["name"] = c.Name, ["recipe"] = Json(c.Recipe) })]) });

    private Answer SaveToGarage(JsonObject a)
    {
        string name = SafeFile.NameOf(Word(a["name"]));
        var recipe = Recipe(a["recipe"]);
        var garage = HomeFolder.Garage;
        if (a["replace"]?.GetValueKind() != JsonValueKind.True && garage.Find(name) is { } known)
            throw new FormatException($"The garage already has a {known.Name}. Choose another name, or pass replace: true if the user wants it replaced.");
        var car = CarBuilder.Build(recipe);
        var model = Model.Of(car, CarPaint.Of(car));
        return new(new JsonObject { ["saved"] = garage.Save(name, recipe, Camera.Take(model, View.Portrait(model)).ToPng()) });
    }

    private static Answer CurrentVehicle() => new(HomeFolder.Current.Take() is { } recipe ? new JsonObject { ["recipe"] = Json(recipe) } : new JsonObject { ["note"] = "The app has not been opened yet." });

    private static Answer ShowInApp(JsonObject a)
    {
        HomeFolder.Wanted.Put(Recipe(a["recipe"]));
        return new(new JsonObject { ["shown"] = true, ["note"] = "It appears if the app is open." });
    }

    public void Dispose() => _snapshot?.Dispose();
}
