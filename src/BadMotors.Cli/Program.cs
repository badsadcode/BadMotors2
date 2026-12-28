using System.Globalization;
using BadMotors.Core;
using BadMotors.Rendering;

namespace BadMotors.Cli;

internal static class Program
{
    private const string Help = """
        BadMotors builds low-poly vehicles from a recipe.

          badmotors export [CAR] --out car.glb          write a GLB
          badmotors recipe [CAR] --out car.motor.json   write the recipe only
          badmotors picture [CAR | FILE.glb ...] --out picture.png
              [--view quarter,front,side,rear,top] [--size 800x500] [--open 0..1] [--mode shaded|triangles|shape] [--collision]
              [--people] [--cargo]                      who sits where and gets out where, and the room for cargo
              [--work 5]                                the machinery at a beat of its working day
              [--control Ladder=1 ...]                  a control from -1 or 0 to 1
              [--bend 0.7]                              a long bus or a trailer at its joint, from -1 to 1
          badmotors controls [CAR]                      places, cargo spaces and controls of a car
          badmotors sheet [CAR] --out sheet.png         a template to paint on, in any program that writes PNG
          badmotors paint [CAR] --picture painted.png --out car.motor.json
                                                        puts the painted template on the car; the picture is kept in the folder art beside the recipe
          badmotors batch --types tipper,mixer --out trucks
              [--types a,b | all] [--group Construction] [--recipes FILE]    what to build; the file holds a recipe, a list of them or an earlier batch.json
              [--eras 70s,80s] [--jobs taxi,police]     for cars; the default is each type's own era
              [--seeds 3 | 1-5 | 1,4,9] [--lods 0,1,2] [--paint, --text, --number, --ink, --set as below]
                                                        a folder with GLB files for each vehicle, plus parts.csv and batch.json
          badmotors garage                              the vehicles saved in the app
          badmotors mcp                                 a server for AI helpers (Model Context Protocol, over stdin and stdout)
          badmotors list                                types, eras, jobs, sliders and options

        CAR is a recipe file (.json), or any of:
          --type sedan  --era 80s  --job taxi  --seed 7  --lod 0|1|2  --paint "#8f1d1f"
          --text "ZŁY POMYSŁ"  --number 42  --ink "#ffffff"  --set condition=30  --set dirt=60  --set livery=racing  --set length=4.8  --set grille=slots ...

        Checks against the old version (see docs/porting-plan.md and tools/dump-old.mjs):
          badmotors cases few|types|TYPE --out cases.json    the list of cars to compare: a handful, one of each type, or everything about one type
          badmotors compare few|types|TYPE --old DIR         build the same cars and compare them with the old GLBs; --only tram,coach takes those whose names start like that
          badmotors compare-sheets few|types|TYPE --old DIR  the same for painting templates and pictures
          badmotors compare-designs FILE                compare only what recipes turn into
          badmotors compare-skins FILE                  compare bare bodies
        """;

    private static int Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture; // decimal points, whatever Windows says
        try
        {
            var a = new Arguments(args.Skip(1));
            return (args.FirstOrDefault() ?? "help") switch
            {
                "export" => Export(a),
                "recipe" => SaveRecipe(a),
                "sheet" => Sheet(a),
                "paint" => Paint(a),
                "picture" => Picture(a),
                "controls" => Controls(a),
                "thumbnails" => Thumbnails(a),
                "batch" => BatchCommand.Run(a),
                "garage" => ListGarage(a),
                "mcp" => Mcp(a),
                "list" => List(),
                "cases" => Cases(a),
                "compare" => Compare(a),
                "compare-sheets" => CompareSheets(a),
                "compare-designs" => CompareFile(a, "designs", DesignCheck.Run),
                "compare-skins" => CompareFile(a, "skins", SkinCheck.Run),
                "help" or "--help" or "-h" => Say(Help),
                var other => throw new FormatException($"There's no command \"{other}\". Try: badmotors help"),
            };
        }
        catch (Exception e) when (e is FormatException or IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            Console.Error.WriteLine(e.Message);
            return 2;
        }
    }

    private static int Say(string text)
    {
        Console.WriteLine(text);
        return 0;
    }

    private static int Export(Arguments a)
    {
        var recipe = a.Recipe();
        string file = a.Text("out") ?? GlbWriter.DefaultName(recipe) + ".glb";
        a.Finish();
        var car = CarBuilder.Build(recipe);
        Save(file, GlbWriter.Write(car, Path.GetFileNameWithoutExtension(file)));
        return Say($"{file}: {car.Triangles} triangles, {car.Parts.Count} parts, {car.DrawCalls} draw calls, {car.Mass:F0} kg, {car.Places.Count} places, {car.Spaces.Count} cargo spaces, {car.Controls.Count} controls");
    }

    private static int SaveRecipe(Arguments a)
    {
        var recipe = a.Recipe();
        string file = a.Text("out") ?? GlbWriter.DefaultName(recipe) + ".motor.json";
        a.Finish();
        Designer.Design(recipe); // complains if it can't be built
        SaveRecipe(file, recipe);
        return Say(file);
    }

    private static void SaveRecipe(string file, CarRecipe recipe)
    {
        Save(file, System.Text.Encoding.UTF8.GetBytes(recipe.ToJson()));
        PictureGallery.SaveBeside(file, recipe);
    }

    private static int Sheet(Arguments a)
    {
        var recipe = a.Recipe() with { Lod = 0 };
        string file = a.Text("out") ?? GlbWriter.DefaultName(recipe) + "_sheet.png";
        a.Finish();
        Save(file, PaintingSheet.Draw(CarBuilder.Build(recipe)).ToTransparentPng());
        return Say(file);
    }

    private static int Paint(Arguments a)
    {
        var recipe = a.Recipe();
        string picture = a.Text("picture") ?? throw new FormatException("Which picture? --picture painted.png"), file = a.Text("out") ?? GlbWriter.DefaultName(recipe) + ".motor.json";
        a.Finish();
        var painted = OwnPicture.Read(File.ReadAllBytes(picture), Designer.Design(recipe));
        SaveRecipe(file, recipe with { Art = PictureGallery.Add(painted.Png) });
        return Say(file + (painted.WasOpaque ? ": the picture had no transparency, so everything in the colour of its corner was taken as empty" : ""));
    }

    private static void Save(string file, byte[] bytes)
    {
        if (Path.GetDirectoryName(file) is { Length: > 0 } folder) Directory.CreateDirectory(folder);
        File.WriteAllBytes(file, bytes);
    }

    /// <summary>One row for each car, one column for each view.</summary>
    private static int Picture(Arguments a)
    {
        string[] files = [.. a.Files.Where(f => f.EndsWith(".glb", StringComparison.OrdinalIgnoreCase))], views = (a.Text("view") ?? "quarter").Split(',');
        var car = files.Length > 0 ? null : CarBuilder.Build(a.Recipe());
        Model[] models = car is null ? [.. files.Select(f => Model.Of(new GlbFile(File.ReadAllBytes(f))))] : [Model.Of(car, CarPaint.Of(car))];
        var pose = car is null ? null : Pose(a, car);
        int[] size = [.. (a.Text("size") ?? "800x500").Split('x').Select(s => int.Parse(s))];
        if (size.Length != 2 || size.Any(s => s is < 16 or > 4096)) throw new FormatException("--size is written like 800x500, up to 4096.");
        float open = (float)(a.Number("open") ?? 0);
        var mode = Enum.TryParse<ViewMode>(a.Text("mode") ?? "shaded", true, out var m) ? m : throw new FormatException("--mode is shaded, triangles or shape.");
        bool collision = a.Has("collision"), people = a.Has("people"), cargo = a.Has("cargo");
        string file = a.Text("out") ?? "picture.png";
        var floating = car is not null && a.Number("work") is { } beat ? Floating.Of(car, Math.Max(0, beat), 1) : null;
        a.Finish();

        // Everything stays in the picture, however far a ladder or a lid reaches.
        View Look(Model model, string view)
        {
            var (min, max) = open > 0 || pose is not null ? model.Bounds(open, pose) : (model.Min, model.Max);
            var (yaw, pitch) = Cameras.Get(view);
            return View.Of(min, max, size[0], size[1], yaw, pitch) with { Open = open, Mode = mode, Pose = pose, Collision = collision, People = people, Cargo = cargo, Floating = floating };
        }

        using var snapshot = new Snapshot();
        var sheet = new Image(size[0] * views.Length, size[1] * models.Length);
        for (int row = 0; row < models.Length; row++)
            for (int column = 0; column < views.Length; column++)
                sheet.Paste(snapshot.Take(models[row], Look(models[row], views[column])), column * size[0], row * size[1]);
        Save(file, sheet.ToPng());
        return Say(file);
    }

    /// <summary>Where the machinery stands: at a beat of its work, or wherever the controls put it.</summary>
    private static Dictionary<string, PartPose>? Pose(Arguments a, Car car)
    {
        double? beat = a.Number("work");
        var settings = a.All("control").ToList();
        double bend = Math.Clamp(a.Number("bend") ?? 0, -1, 1);
        if (beat is null && settings.Count == 0 && bend == 0) return null;
        var motion = new Motion(car);
        var moves = beat is { } b ? motion.Work(Math.Max(0, b)) : [];
        foreach (string setting in settings)
        {
            if (setting.Split('=', 2) is not [var id, var text] || !double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double value)) throw new FormatException("--control is written like Ladder=1");
            var control = car.Controls.FirstOrDefault(c => c.Id == id) ?? throw new FormatException($"There's no control \"{id}\" on this car. There are: {string.Join(", ", car.Controls.Select(c => c.Id))}.");
            foreach (var (node, amount) in control.Moved(control.Kind == ControlKind.Spin ? value : Math.Clamp(value, control.FromBothSides ? -1 : 0, 1))) moves[node] = amount;
        }
        return motion.Pose(moves, bend);
    }

    private static int Controls(Arguments a)
    {
        var recipe = a.Recipe();
        a.Finish();
        var car = CarBuilder.Build(recipe);
        Console.WriteLine("Places:");
        foreach (var p in car.Places) Console.WriteLine($"  {p.Name,-18} {p.Role}, {p.Pose}{(p.Door is null ? "" : $", gets out by {p.Door}")}{(p.Controls.Count == 0 ? "" : $", works {string.Join(", ", p.Controls)}")}");
        Console.WriteLine("Cargo spaces:");
        foreach (var s in car.Spaces) Console.WriteLine($"  {s.Name,-18} {s.Size.X:F2} x {s.Size.Y:F2} x {s.Size.Z:F2} m, {s.Volume:F2} m3{(s.Open ? ", open" : "")}{(s.Doors.Count == 0 ? "" : $", through {string.Join(", ", s.Doors)}")}");
        Console.WriteLine("Controls:");
        foreach (var c in car.Controls) Console.WriteLine($"  {c.Id,-18} {c.Use}, moves {string.Join(", ", c.Parts.Select(p => p.Node))}, worked {(c.By.Count > 0 ? "from " + string.Join(", ", c.By) : "by hand")}");
        return 0;
    }

    private static Model Painted(CarRecipe recipe)
    {
        var car = CarBuilder.Build(recipe);
        return Model.Of(car, CarPaint.Of(car));
    }

    /// <summary>The pictures on the tiles of the app.</summary>
    private static int Thumbnails(Arguments a)
    {
        string folder = a.Text("out") ?? throw new FormatException("Say where: --out src/BadMotors.App/Assets");
        a.Finish();
        using var snapshot = new Snapshot();
        foreach (var type in CarType.All)
        {
            var model = Painted(new() { Type = type.Id, Era = type.Home ?? "80s" });
            Save(Path.Combine(folder, type.Id + ".png"), snapshot.Take(model, View.Portrait(model)).ToPng());
        }
        return 0;
    }

    private static int ListGarage(Arguments a)
    {
        a.Finish();
        var garage = HomeFolder.Garage;
        Console.WriteLine(garage.Folder);
        foreach (var car in garage.List()) Console.WriteLine($"  {car.Name}: {CarType.Get(car.Recipe.Type).Label}, {car.Recipe.Era}");
        return 0;
    }

    private static int Mcp(Arguments a)
    {
        a.Finish();
        HomeFolder.Create(); // from now on the app says here what it shows
        using var server = new McpServer();
        var utf8 = new System.Text.UTF8Encoding(false);
        server.Serve(new StreamReader(Console.OpenStandardInput(), utf8), new StreamWriter(Console.OpenStandardOutput(), utf8));
        return 0;
    }

    private static int List()
    {
        Console.WriteLine("Types:");
        foreach (var group in CarType.All.GroupBy(t => t.Group)) Console.WriteLine($"  {group.Key}: {string.Join(", ", group.Select(t => t.Id))}");
        Console.WriteLine("Eras:  " + string.Join(", ", CarEra.All.Select(e => e.Id)));
        Console.WriteLine("Jobs:  " + string.Join(", ", CarJob.All.Select(j => j.Id)));
        Console.WriteLine("\nSliders:");
        foreach (var c in CarControl.All) Console.WriteLine($"  {c.Key,-16} {c.Min,6} to {c.Max,-6} {c.Label}");
        Console.WriteLine("\nOptions:");
        foreach (var o in CarOption.All) Console.WriteLine($"  {o.Key,-16} {string.Join(", ", o.Answers.Select(x => x.Id))}");
        return 0;
    }

    // ---------------------------------------------------------------- checks

    private static IEnumerable<CheckCase> CaseSet(Arguments a)
    {
        var all = a.Files.FirstOrDefault() switch
        {
            "few" => CaseList.Few(),
            "types" => CaseList.Types(),
            { } type => CaseList.Of(type),
            _ => throw new FormatException("Which cars? Say \"few\", \"types\", or the name of a type."),
        };
        string[]? only = a.Text("only")?.Split(',');
        return only is null ? all : all.Where(c => only.Any(c.Name.StartsWith));
    }

    private static int Cases(Arguments a)
    {
        var cases = CaseSet(a).ToList();
        string file = a.Text("out") ?? "cases.json";
        a.Finish();
        Save(file, System.Text.Encoding.UTF8.GetBytes(CaseList.ToJson(cases)));
        return Say($"{file}: {cases.Count} cars");
    }

    private static int Compare(Arguments a)
    {
        var cases = CaseSet(a).ToList();
        string folder = a.Text("old") ?? throw new FormatException("Where are the GLBs of the old version? Say --old DIR.");
        a.Finish();
        int different = 0, ties = 0;
        foreach (var c in cases)
        {
            Car car;
            try { car = CarBuilder.Build(c.Recipe); }
            catch (Exception e)
            {
                different++;
                Console.WriteLine($"{c.Name}\n   {e.GetType().Name}: {e.Message} {e.StackTrace?.Split('\n')[0].Trim()}");
                continue;
            }
            var result = GlbCheck.Compare(new(File.ReadAllBytes(Path.Combine(folder, c.Name + ".glb"))), new(GlbWriter.Write(car, c.Name)));
            if (car.OpenEdges != 0) result.Problems.Add($"the skin gapes at {car.OpenEdges} edges");
            if (result.Ties.Count > 0) ties++;
            if (result.Same) continue;
            different++;
            Console.WriteLine($"{c.Name}\n   {string.Join("\n   ", result.Problems.Take(8))}");
        }
        Console.WriteLine($"{cases.Count} cars, {different} differ. In {ties} a tie was decided the other way, which is fine.");
        return different == 0 ? 0 : 1;
    }

    /// <summary>The painting template, what a painted one turns into, and the car that wears it.</summary>
    private static int CompareSheets(Arguments a)
    {
        var cases = CaseSet(a).ToList();
        string folder = a.Text("old") ?? throw new FormatException("Where are the sheets of the old version? Say --old DIR.");
        a.Finish();
        int different = 0;
        foreach (var c in cases)
        {
            byte[] Old(string ending) => File.ReadAllBytes(Path.Combine(folder, c.Name + ending));
            var problems = new List<string>();
            var car = CarBuilder.Build(c.Recipe);
            GlbCheck.ComparePictures("template", Png.Read(Old("_sheet.png")), PaintingSheet.Draw(car), problems);
            byte[] picture = OwnPicture.Read(Old("_painted.png"), car.Design).Png;
            GlbCheck.ComparePictures("picture", Png.Read(Old("_art.png")), Png.Read(picture), problems);
            var painted = CarBuilder.Build(c.Recipe with { Art = PictureGallery.Add(picture) });
            // The picture's name comes from its bytes, and those depend on who packed the PNG.
            problems.AddRange(GlbCheck.Compare(new(Old(".glb")), new(GlbWriter.Write(painted, c.Name))).Problems.Where(p => !p.StartsWith("recipe.art")));
            if (problems.Count == 0) continue;
            different++;
            Console.WriteLine($"{c.Name}\n   {string.Join("\n   ", problems.Take(8))}");
        }
        Console.WriteLine($"{cases.Count} sheets, {different} differ");
        return different == 0 ? 0 : 1;
    }

    private static int CompareFile(Arguments a, string what, Func<Stream, (int Count, List<string> Problems)> check)
    {
        string file = a.Files.FirstOrDefault() ?? throw new FormatException($"Which file? Make one with: node tools/dump-old.mjs {what} --out FILE");
        a.Finish();
        using var stream = File.OpenRead(file);
        var (count, problems) = check(stream);
        foreach (string problem in problems.Take(20)) Console.WriteLine(problem);
        Console.WriteLine($"{count} {what}, {problems.Count} differ");
        return problems.Count == 0 ? 0 : 1;
    }
}
