using System.Globalization;
using BadMotors.Core;
using BadMotors.Rendering;

namespace BadMotors.Cli;

internal static class Program
{
    private const string Help = """
        BadMotors builds low-poly cars from a recipe.

          badmotors export [CAR] --out car.glb          write a GLB
          badmotors recipe [CAR] --out car.motor.json   write the recipe only
          badmotors picture [CAR | FILE.glb ...] --out picture.png
              [--view quarter,front,side,rear,top] [--size 800x500] [--open 0..1] [--mode shaded|triangles|shape] [--collision]
          badmotors list                                eras, sliders and options

        CAR is a recipe file (.json), or any of:
          --type sedan  --era 80s  --seed 7  --lod 0|1|2  --paint "#8f1d1f"  --set length=4.8  --set grille=slots ...

        Checks against the old version (see docs/porting-plan.md and tools/dump-old.mjs):
          badmotors cases few|many --out cases.json     the list of cars to compare
          badmotors compare few|many --old DIR          build the same cars and compare them with the old GLBs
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
                "picture" => Picture(a),
                "thumbnails" => Thumbnails(a),
                "list" => List(),
                "cases" => Cases(a),
                "compare" => Compare(a),
                "compare-skins" => CompareSkins(a),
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
        return Say($"{file}: {car.Triangles} triangles, {car.Parts.Count} parts, {car.DrawCalls} draw calls, {car.Mass:F0} kg");
    }

    private static int SaveRecipe(Arguments a)
    {
        var recipe = a.Recipe();
        string file = a.Text("out") ?? GlbWriter.DefaultName(recipe) + ".motor.json";
        a.Finish();
        Designer.Design(recipe); // complains if it can't be built
        Save(file, System.Text.Encoding.UTF8.GetBytes(recipe.ToJson()));
        return Say(file);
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
        Model[] models = files.Length > 0 ? [.. files.Select(f => Model.Of(new GlbFile(File.ReadAllBytes(f))))] : [Model.Of(CarBuilder.Build(a.Recipe()))];
        int[] size = [.. (a.Text("size") ?? "800x500").Split('x').Select(s => int.Parse(s))];
        if (size.Length != 2 || size.Any(s => s is < 16 or > 4096)) throw new FormatException("--size is written like 800x500, up to 4096.");
        float open = (float)(a.Number("open") ?? 0);
        var mode = Enum.TryParse<ViewMode>(a.Text("mode") ?? "shaded", true, out var m) ? m : throw new FormatException("--mode is shaded, triangles or shape.");
        bool collision = a.Has("collision");
        string file = a.Text("out") ?? "picture.png";
        a.Finish();

        using var snapshot = new Snapshot();
        var sheet = new Image(size[0] * views.Length, size[1] * models.Length);
        for (int row = 0; row < models.Length; row++)
            for (int column = 0; column < views.Length; column++)
                sheet.Paste(snapshot.Take(models[row], Portrait(models[row], views[column], size[0], size[1]) with { Open = open, Mode = mode, Collision = collision }), column * size[0], row * size[1]);
        Save(file, sheet.ToPng());
        return Say(file);
    }

    private static View Portrait(Model model, string view, int width, int height, float room = 1.08f)
    {
        var (yaw, pitch) = Cameras.Get(view);
        return View.Of(model.Min, model.Max, width, height, yaw, pitch, room);
    }

    /// <summary>The pictures on the tiles of the app.</summary>
    private static int Thumbnails(Arguments a)
    {
        string folder = a.Text("out") ?? throw new FormatException("Say where: --out src/BadMotors.App/Assets");
        a.Finish();
        using var snapshot = new Snapshot();
        foreach (var era in CarEra.All.Where(e => e.Ready))
        {
            var model = Model.Of(CarBuilder.Build(new CarRecipe { Era = era.Id }));
            Save(Path.Combine(folder, $"sedan-{era.Id}.png"), snapshot.Take(model, Portrait(model, "quarter", 240, 130, 0.62f) with { Background = new(0.149f, 0.173f, 0.2f) }).ToPng());
        }
        return 0;
    }

    private static int List()
    {
        Console.WriteLine("Types: " + string.Join(", ", CarType.All.Select(t => t.Id)));
        Console.WriteLine("Eras:  " + string.Join(", ", CarEra.All.Where(e => e.Ready).Select(e => e.Id)));
        Console.WriteLine("Later: " + string.Join(", ", CarEra.All.Where(e => !e.Ready).Select(e => e.Id)));
        Console.WriteLine("\nSliders:");
        foreach (var c in CarControl.All) Console.WriteLine($"  {c.Key,-16} {c.Min,6} to {c.Max,-6} {c.Label}");
        Console.WriteLine("\nOptions:");
        foreach (var o in CarOption.All) Console.WriteLine($"  {o.Key,-16} {string.Join(", ", o.Answers.Select(x => x.Id))}");
        return 0;
    }

    // ---------------------------------------------------------------- checks

    private static IEnumerable<CheckCase> CaseSet(Arguments a) => a.Files.FirstOrDefault() switch
    {
        "few" => CaseList.Few(),
        "many" => CaseList.Many(),
        _ => throw new FormatException("Which cars? Say \"few\" or \"many\"."),
    };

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
        int different = 0, mirrored = 0;
        foreach (var c in cases)
        {
            var car = CarBuilder.Build(c.Recipe);
            var result = GlbCheck.Compare(new(File.ReadAllBytes(Path.Combine(folder, c.Name + ".glb"))), new(GlbWriter.Write(car, c.Name)));
            if (car.OpenEdges != 0) result.Problems.Add($"the skin gapes at {car.OpenEdges} edges");
            if (result.Mirrored.Count > 0) mirrored++;
            if (result.Same) continue;
            different++;
            Console.WriteLine($"{c.Name}\n   {string.Join("\n   ", result.Problems.Take(8))}");
        }
        Console.WriteLine($"{cases.Count} cars, {different} differ. In {mirrored} a few triangles of the bulkhead are mirrored, which is fine.");
        return different == 0 ? 0 : 1;
    }

    private static int CompareSkins(Arguments a)
    {
        string file = a.Files.FirstOrDefault() ?? throw new FormatException("Which file? Make one with: node tools/dump-old.mjs skins --out FILE");
        a.Finish();
        using var stream = File.OpenRead(file);
        var (count, problems) = SkinCheck.Run(stream);
        foreach (string problem in problems.Take(20)) Console.WriteLine(problem);
        Console.WriteLine($"{count} skins, {problems.Count} differ");
        return problems.Count == 0 ? 0 : 1;
    }
}
