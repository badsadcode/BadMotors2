using System.Text.Json;

namespace BadMotors.Core;

/// <summary>
/// Compares bare body skins with a file made by the old version (`node tools/dump-old.mjs skins`).
/// It holds the finished design of every car the old version knows, so the skin can be checked long before those cars themselves are ported.
/// </summary>
public static class SkinCheck
{
    /// <summary>The two skins may differ by this much, in micrometres. The file itself is rounded to whole ones.</summary>
    private const double Tolerance = 2;

    /// <summary>Returns the number of skins and a line for each that differs.</summary>
    public static (int Count, List<string> Problems) Run(Stream file)
    {
        using var json = JsonDocument.Parse(file);
        var problems = new List<string>();
        foreach (var entry in json.RootElement.EnumerateArray())
            if (Compare(entry) is { } problem) problems.Add($"{entry.GetProperty("name").GetString()}: {problem}");
        return (json.RootElement.GetArrayLength(), problems);
    }

    private static string? Compare(JsonElement old)
    {
        var design = ReadDesign(old.GetProperty("design"));
        var skin = BodyBuilder.Build(design, DetailLevel.For(design, old.GetProperty("lod").GetInt32()));
        var patches = old.GetProperty("patches");
        foreach (var (name, grid) in new[] { ("band", skin.Band), ("house", skin.House), ("hood", skin.Hood), ("deck", skin.Deck), ("roof", skin.Roof) })
        {
            double[] mine = [.. grid.SelectMany(c => c).SelectMany(p => new[] { p.X * 1e6, p.Y * 1e6, p.Z * 1e6 })], theirs = [.. patches.GetProperty(name).EnumerateArray().Select(v => v.GetDouble())];
            if (mine.Length != theirs.Length) return $"the {name} has {mine.Length / 3} points instead of {theirs.Length / 3}";
            double worst = mine.Zip(theirs, (a, b) => Math.Abs(a - b)).Max();
            if (!(worst <= Tolerance)) return $"the {name} is off by {worst / 1000:F3} mm";
        }
        if (skin.Mesh.Faces.Count != old.GetProperty("faces").GetInt32()) return $"{skin.Mesh.Faces.Count} faces instead of {old.GetProperty("faces")}";
        if (skin.Mesh.Points.Count != old.GetProperty("points").GetInt32()) return $"{skin.Mesh.Points.Count} points instead of {old.GetProperty("points")}";
        if (skin.OpenEdges != old.GetProperty("rim").GetInt32()) return $"{skin.OpenEdges} open edges instead of {old.GetProperty("rim")}";
        return null;
    }

    /// <summary>Takes what the skin needs from an old design and skips the rest.</summary>
    private static CarDesign ReadDesign(JsonElement json)
    {
        var design = new CarDesign();
        foreach (var p in json.EnumerateObject().Where(p => CarDesign.Has(p.Name)))
        {
            object? value = p.Value.ValueKind switch
            {
                JsonValueKind.Number => p.Value.GetDouble(),
                JsonValueKind.String => p.Value.GetString(),
                JsonValueKind.True => true,
                JsonValueKind.False => false,
                _ => null,
            };
            if (value is not null) design.Set(p.Name, value);
        }
        return design;
    }
}
