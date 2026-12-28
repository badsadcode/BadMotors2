namespace BadMotors.Core;

/// <summary>The short version of <see cref="Designer"/>, for everything that isn't a car: only what the type itself has can be changed.</summary>
internal static class PlainDesigner
{
    /// <summary>Everything with a skin has these.</summary>
    private static readonly string[] Always = ["condition", "dirt", "livery"];

    public static CarDesign Design(CarRecipe recipe, CarType type, CarEra era)
    {
        var d = new CarDesign { Type = type.Id, Kind = type.Id, Era = era.Id, Purpose = "civilian" };
        d.Remove([.. CarControl.All.Select(c => c.Key).Concat(CarOption.All.Select(o => o.Key)).Where(k => !type.Bones.ContainsKey(k) && !Always.Contains(k))]);
        d.Set(type.Bones);

        long seed = recipe.Seed ?? 0;
        var random = new Rng(seed);
        foreach (var c in CarControl.All)
        {
            if (!type.Bones.ContainsKey(c.Key)) continue;
            var (low, high) = c.RangeOn(type);
            double value = d.Number(c.Key)!.Value;
            if (seed != 0 && c.Key != "windows" && (type.IsNew || !c.IsNew)) value *= 1 + (random.Next() + random.Next() - 1) * 0.04;
            if (recipe.Set?.GetValueOrDefault(c.Key) is double own) value = own;
            d.Set(c.Key, Math.Min(high, Math.Max(low, value)));
        }
        foreach (var (key, value) in recipe.Set ?? [])
            if (value is string answer && d.Applies(key)) d.Set(key, answer);
        if (d.Windows is { } windows) d.Windows = Maths.Round(windows);
        d.Condition = Maths.Clamp(recipe.Set?.GetValueOrDefault("condition") as double? ?? 100, 0, 100);
        d.Dirt = Maths.Clamp(recipe.Set?.GetValueOrDefault("dirt") as double? ?? 0, 0, 100);
        if (!d.Applies("clearance")) d.Clearance = type.OnWater ? 0 : type.OnRails ? 0.9 : d.Height * 0.35; // only the dirt asks for it
        d.LineNumber = recipe.Number;
        d.Paint = recipe.Paint ?? type.Paints![seed != 0 ? (int)Math.Floor(new Rng(seed + 77).Next() * type.Paints!.Length) : 0];
        return d;
    }
}
