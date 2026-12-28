using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace BadMotors.Core;

/// <summary>One vehicle to export, under a name that no other in the batch has.</summary>
public sealed record BatchJob(string Name, CarRecipe Recipe, IReadOnlyList<int> Lods);

/// <summary>A file with its path below the export folder.</summary>
public sealed record BatchFile(string Name, byte[] Data);

/// <summary>Many vehicles in one go: a folder with GLB files for each, and two lists of everything that's in them. The app, the command line and the AI server all use this.</summary>
public static class Batch
{
    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    private static readonly string[] Columns = ["vehicle", "lod", "part", "parent", "kind", "opens", "axis", "max", "origin_x", "origin_y", "origin_z", "size_x", "size_y", "size_z", "triangles", "materials", "min"];

    /// <summary>Every recipe with every seed.</summary>
    /// <param name="seeds">Without them, each recipe keeps its own.</param>
    public static List<BatchJob> Plan(IEnumerable<CarRecipe> recipes, IReadOnlyList<long>? seeds, IReadOnlyList<int> lods)
    {
        var used = new HashSet<string>();
        var jobs = new List<BatchJob>();
        foreach (var recipe in recipes)
            foreach (long seed in seeds ?? [recipe.Seed ?? 0])
            {
                bool hasJob = recipe.Purpose is not (null or "civilian") && CarType.Get(recipe.Type).Shape is null;
                string plain = $"{recipe.Type}_{recipe.Era}{(hasJob ? "_" + recipe.Purpose : "")}_{seed.ToString(CultureInfo.InvariantCulture)}", name = plain;
                for (int n = 2; !used.Add(name); n++) name = $"{plain}_v{n}";
                jobs.Add(new(name, recipe with { Seed = seed, Lod = null }, lods));
            }
        return jobs;
    }

    /// <summary>Builds one vehicle: its files, and what the lists say about it.</summary>
    public static (List<BatchFile> Files, JsonObject Entry) Make(BatchJob job)
    {
        var files = new List<BatchFile>();
        var levels = new JsonArray();
        var entry = new JsonObject { ["name"] = job.Name, ["label"] = CarType.Get(job.Recipe.Type).Label, ["recipe"] = JsonNode.Parse(job.Recipe.ToJson(false)) };
        foreach (int lod in job.Lods)
        {
            var car = CarBuilder.Build(job.Recipe with { Lod = lod });
            var file = new BatchFile($"{job.Name}/{job.Name}_lod{lod}.glb", GlbWriter.Write(car, job.Name));
            files.Add(file);
            entry["vehicle"] ??= GlbWriter.Describe(car);
            levels.Add(new JsonObject { ["lod"] = lod, ["file"] = file.Name, ["bytes"] = file.Data.Length, ["triangles"] = car.Triangles, ["parts"] = new JsonArray([.. car.Parts.Select(Describe), .. car.Places.Select(p => Marker(p.Name, p.Parent, "place", p.Position)), .. car.Spaces.Select(p => Marker(p.Name, p.Parent, "cargo space", p.Position))]) });
        }
        entry["lods"] = levels;
        return (files, entry);
    }

    /// <summary>Somebody's place or room for cargo. There's nothing to see of it.</summary>
    private static JsonObject Marker(string name, string parent, string kind, Vec3 at) =>
        new() { ["name"] = name, ["parent"] = parent, ["kind"] = kind, ["origin"] = Triple(at), ["size"] = Triple(Vec3.Zero), ["triangles"] = 0, ["materials"] = new JsonArray() };

    private static JsonObject Describe(CarPart part)
    {
        var n = part.Node;
        var x = new JsonObject { ["name"] = n.Name, ["parent"] = n.Parent ?? "", ["kind"] = n.Part ?? (n.Light is null ? "" : "light") };
        void Moves(string how, Vec3? axis = null, double? max = null, double? min = null)
        {
            x["opens"] = how;
            if (axis is { } a) x["axis"] = new JsonArray(a.X, a.Y, a.Z);
            if (min is not null) x["min"] = min;
            if (max is not null) x["max"] = max;
        }
        if (n.Hinge is { } hinge) Moves("hinge", hinge.Axis, hinge.Max);
        else if (n.Slide is { } slide) Moves("slide", slide.Axis, slide.Max);
        else if (n.Joint is { } joint) Moves(joint.Slides ? "slide" : "joint", joint.Axis, joint.Max, joint.Min);
        else if (n.Aim is { } other) Moves("aims at " + other);
        else if (n.Hangs) Moves("hangs");
        else if (n.Reaches is { } end) Moves("reaches to " + end);
        else if (n.Bend is { } bend) Moves("bend", bend.Axis, Maths.Fixed(bend.Max * bend.Share, 4));
        else if (n.Wheel is not null || n.Spin is not null) Moves("spin", n.Spin ?? Vec3.Right);
        x["origin"] = Triple(n.Pivot);
        x["size"] = Triple(SizeOf(part));
        x["triangles"] = part.Primitives.Sum(p => p.Triangles);
        x["materials"] = new JsonArray([.. part.Primitives.Select(p => (JsonNode)p.Material.ToString())]);
        return x;
    }

    private static JsonArray Triple(Vec3 v) => new(Millimetres(v.X), Millimetres(v.Y), Millimetres(v.Z));
    private static double Millimetres(double metres) => Maths.Fixed(metres, 3) + 0.0;

    private static Vec3 SizeOf(CarPart part)
    {
        double Along(int axis)
        {
            double low = double.PositiveInfinity, high = double.NegativeInfinity;
            foreach (var p in part.Primitives)
                for (int i = axis; i < p.Positions.Length; i += 3) (low, high) = (Math.Min(low, p.Positions[i]), Math.Max(high, p.Positions[i]));
            return high < low ? 0 : high - low;
        }
        return new(Along(0), Along(1), Along(2));
    }

    // ---------------------------------------------------------------- lists

    /// <summary>The same facts twice: parts.csv for a spreadsheet, and batch.json for a game's importer. The recipes are in it, so the batch can be run again.</summary>
    public static List<BatchFile> Lists(IReadOnlyList<JsonObject> entries)
    {
        var all = new JsonObject { ["generator"] = "BadMotors", ["units"] = "metres, +Y up, nose +Z", ["vehicles"] = new JsonArray([.. entries.Select(e => e.DeepClone())]) };
        return [new("parts.csv", Encoding.UTF8.GetBytes(Table(entries))), new("batch.json", JsonSerializer.SerializeToUtf8Bytes(all, Indented))];
    }

    private static string Table(IEnumerable<JsonObject> entries)
    {
        var text = new StringBuilder(string.Join(',', Columns)).Append("\r\n");
        foreach (var entry in entries)
            foreach (var level in entry["lods"]!.AsArray())
                foreach (var part in level!["parts"]!.AsArray())
                    text.AppendJoin(',', Row(entry, level, part!).Select(Cell)).Append("\r\n");
        return text.ToString();
    }

    private static IEnumerable<string> Row(JsonNode vehicle, JsonNode level, JsonNode part)
    {
        static string Text(JsonNode? value) => value?.ToString() ?? "";
        static string List(JsonNode? values) => values is JsonArray a ? string.Join(' ', a.Select(Text)) : "";
        static string Axis(JsonNode? values) => List(values is JsonArray a ? new JsonArray([.. a.Select(v => (JsonNode)Millimetres((double)v!))]) : null);
        return
        [
            Text(vehicle["name"]), Text(level["lod"]), Text(part["name"]), Text(part["parent"]), Text(part["kind"]), Text(part["opens"]), Axis(part["axis"]), Text(part["max"]),
            .. part["origin"]!.AsArray().Select(Text), .. part["size"]!.AsArray().Select(Text), Text(part["triangles"]), List(part["materials"]), Text(part["min"]),
        ];
    }

    private static string Cell(string text) => text.AsSpan().IndexOfAny(",\"\n") < 0 ? text : $"\"{text.Replace("\"", "\"\"")}\"";

    /// <summary>The recipes in a file: one, a list of them, or an earlier batch.json.</summary>
    public static List<CarRecipe> ReadRecipes(string file)
    {
        JsonNode? json;
        try { json = JsonNode.Parse(File.ReadAllText(file)); }
        catch (JsonException e) { throw new FormatException($"{file} isn't JSON: {e.Message}", e); }
        IEnumerable<JsonNode?> found = json switch
        {
            JsonArray list => list,
            JsonObject one when one["vehicles"] is JsonArray vehicles => vehicles.Select(v => v?["recipe"]),
            JsonObject one => [one["recipe"] ?? one],
            _ => [],
        };
        var recipes = found.OfType<JsonNode>().Select(n => CarRecipe.FromJson(n.ToJsonString())).ToList();
        if (recipes.Count == 0) throw new FormatException($"There are no recipes in {file}.");
        foreach (var recipe in recipes) PictureGallery.LoadBeside(file, recipe);
        return recipes;
    }

    /// <summary>A folder name for the lists of a batch, which no other batch has.</summary>
    public static string ListFolder(IReadOnlyList<BatchJob> jobs) => jobs.Count == 1 ? jobs[0].Name : $"batch_{DateTime.Now:yyyyMMddHHmmss}";

    /// <summary>Writes files below a folder and says where they are.</summary>
    public static List<string> Save(string folder, IEnumerable<BatchFile> files) => [.. files.Select(f =>
    {
        string path = Path.GetFullPath(Path.Combine(folder, f.Name));
        SafeFile.Write(path, f.Data);
        return path;
    })];
}
