using System.Globalization;
using BadMotors.Core;

namespace BadMotors.Cli;

/// <summary>What was typed after the command. <see cref="Finish"/> complains about anything that nobody asked for, so a typing error isn't passed over in silence.</summary>
internal sealed class Arguments
{
    private static readonly HashSet<string> Switches = ["collision"];

    private readonly List<(string Name, string Value)> _options = [];
    private readonly HashSet<string> _used = [];

    /// <summary>Words that don't belong to an option.</summary>
    public List<string> Files { get; } = [];

    public Arguments(IEnumerable<string> words)
    {
        var left = new Queue<string>(words);
        while (left.TryDequeue(out var word))
        {
            if (!word.StartsWith("--")) Files.Add(word);
            else if (Switches.Contains(word[2..])) _options.Add((word[2..], ""));
            else _options.Add((word[2..], left.TryDequeue(out var value) ? value : throw new FormatException($"{word} needs a value.")));
        }
    }

    public string? Text(string name)
    {
        _used.Add(name);
        return _options.LastOrDefault(o => o.Name == name).Value;
    }

    public bool Has(string name) => Text(name) is not null;

    public double? Number(string name) => Text(name) is not { } text ? null
        : double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double number) ? number : throw new FormatException($"--{name} takes a number, not \"{text}\".");

    /// <summary>The recipe from a file, if one was named, with the options on top.</summary>
    public CarRecipe Recipe()
    {
        var recipe = Files.FirstOrDefault(f => f.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) is { } file ? Read(file) : new CarRecipe();
        recipe = recipe with
        {
            Type = Text("type") ?? recipe.Type, Era = Text("era") ?? recipe.Era, Purpose = Text("job") ?? recipe.Purpose, Paint = Text("paint") ?? recipe.Paint,
            Seed = (long?)Number("seed") ?? recipe.Seed, Lod = (int?)Number("lod") ?? recipe.Lod,
        };
        recipe = recipe with { Text = Text("text") ?? recipe.Text, Number = Text("number") ?? recipe.Number, Ink = Text("ink") ?? recipe.Ink };
        _used.Add("set");
        foreach (var (_, value) in _options.Where(o => o.Name == "set"))
        {
            if (value.Split('=', 2) is not [var key, var text]) throw new FormatException("--set is written like length=4.8");
            recipe = recipe.With(key, double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double number) ? number : text);
        }
        return recipe;
    }

    private static CarRecipe Read(string file)
    {
        var recipe = CarRecipe.FromJson(File.ReadAllText(file));
        if (!PictureGallery.LoadBeside(file, recipe)) Console.Error.WriteLine($"The picture painted on this car isn't in the folder art beside {file}, so it's left off.");
        return recipe;
    }

    public void Finish()
    {
        if (_options.FirstOrDefault(o => !_used.Contains(o.Name)).Name is { } unknown) throw new FormatException($"--{unknown} means nothing here. Try: badmotors help");
    }
}
