using System.Text.Json;

namespace BadMotors.Core;

/// <summary>Compares finished designs with a file made by the old version (`node tools/dump-old.mjs designs`): every number and choice, before anything is built from them.</summary>
public static class DesignCheck
{
    /// <summary>What the old version keeps in a design and this one doesn't: things of later stages, and things that belong to the type.</summary>
    private static readonly HashSet<string> Elsewhere = ["label", "group", "home", "paints"];

    /// <summary>Returns the number of designs and a line for each that differs.</summary>
    public static (int Count, List<string> Problems) Run(Stream file)
    {
        using var json = JsonDocument.Parse(file);
        var problems = new List<string>();
        foreach (var entry in json.RootElement.EnumerateArray())
        {
            string recipe = entry.GetProperty("recipe").GetRawText();
            var differences = Compare(Designer.Design(CaseList.AsBefore(CarRecipe.FromJson(recipe))), entry.GetProperty("design"));
            if (differences.Count > 0) problems.Add($"{recipe}: {string.Join(", ", differences)}");
        }
        return (json.RootElement.GetArrayLength(), problems);
    }

    /// <summary>What the old version doesn't know, or keeps somewhere else.</summary>
    private static readonly string[] New = 
    [
        nameof(CarDesign.LineNumber), .. CarControl.All.Where(c => c.IsNew).Select(c => char.ToUpperInvariant(c.Key[0]) + c.Key[1..]),
        .. CarOption.All.Where(o => o.IsNew).Select(o => char.ToUpperInvariant(o.Key[0]) + o.Key[1..]),
    ];

    private static List<string> Compare(CarDesign mine, JsonElement old)
    {
        var theirs = Read(old);
        var problems = old.EnumerateObject().Where(p => !CarDesign.IsKnown(p.Name) && !Elsewhere.Contains(p.Name)).Select(p => p.Name + " is unknown").ToList();
        foreach (var property in typeof(CarDesign).GetProperties().Where(p => p.CanWrite && !New.Contains(p.Name))) // the old one keeps that among the words to paint
        {
            object? a = property.GetValue(mine), b = property.GetValue(theirs);
            if (a is double x && b is double y ? Math.Abs(x - y) > 1e-9 : !Equals(a, b)) problems.Add($"{property.Name} is {a ?? "nothing"} instead of {b ?? "nothing"}");
        }
        return problems;
    }

    /// <summary>An old design as one of ours. What it doesn't mention keeps its usual value.</summary>
    public static CarDesign Read(JsonElement json)
    {
        var design = new CarDesign();
        foreach (var p in json.EnumerateObject().Where(p => CarDesign.IsKnown(p.Name)))
        {
            object? value = p.Value.ValueKind switch
            {
                JsonValueKind.Number => p.Value.GetDouble(),
                JsonValueKind.String => p.Value.GetString(),
                JsonValueKind.True or JsonValueKind.False when p.Name == "wings" => p.Value.GetBoolean() ? "bolted" : "none",
                JsonValueKind.True => true,
                JsonValueKind.False => false,
                _ => null,
            };
            if (value is not null) design.Set(p.Name, value);
        }
        return design;
    }
}
