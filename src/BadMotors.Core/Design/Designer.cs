namespace BadMotors.Core;

/// <summary>Turns a recipe into a design: type, then era, then seed, then the recipe's own settings, and at last whatever is needed to keep the car possible.</summary>
public static class Designer
{
    public static CarDesign Design(CarRecipe recipe)
    {
        var type = CarType.Get(recipe.Type);
        var era = CarEra.Get(recipe.Era);
        Check(recipe, era);

        var d = new CarDesign { Type = type.Id, Kind = type.Id, Era = era.Id };
        foreach (var (key, value) in type.Bones) d.Set(key, value);
        foreach (var (key, nudge) in era.Nudges) d.Set(key, d.Number(key)!.Value + nudge);
        foreach (var (key, value) in era.Choices) d.Set(key, value);

        long seed = recipe.Seed ?? 0;
        if (seed != 0) Vary(d, new Rng(seed));
        foreach (var (key, value) in recipe.Set ?? []) d.Set(key, value);
        KeepPossible(d);
        d.Paint = recipe.Paint ?? era.Paints[seed != 0 ? (int)(new Rng(seed + 77).Next() * 6) : type.PaintIndex % 6];
        return d;
    }

    /// <summary>What this version can't build is refused, rather than built as something else.</summary>
    private static void Check(CarRecipe recipe, CarEra era)
    {
        if (!era.Ready) throw new FormatException($"A {recipe.Type} of the {era.Label} needs a body that isn't in this version yet. Try another era.");
        if (recipe.Purpose is not (null or "civilian")) throw new FormatException($"The job \"{recipe.Purpose}\" isn't in this version yet. Only civilian cars are.");
        if (recipe.Lod is < 0 or > 2) throw new FormatException("The level of detail is 0, 1 or 2.");
        if (recipe.Paint is { } paint && !IsColour(paint)) throw new FormatException($"\"{paint}\" isn't a colour. Write it like #8f1d1f.");
        foreach (var (key, value) in recipe.Set ?? [])
        {
            // Settings of later stages are fine as long as they ask for nothing.
            if ((key, value) is ("condition", 100.0) or ("dirt", 0.0) or ("livery", "auto" or "plain")) continue;
            if (CarControl.ByKey.ContainsKey(key))
            {
                if (value is not double number || !double.IsFinite(number)) throw new FormatException($"The setting \"{key}\" has to be a number.");
            }
            else if (CarOption.ByKey.TryGetValue(key, out var option))
            {
                if (!option.Answers.Any(a => a.Id == value as string)) throw new FormatException($"\"{value}\" isn't an answer to \"{key}\" in this version. There are: {string.Join(", ", option.Answers.Select(a => a.Id))}.");
            }
            else throw new FormatException($"The setting \"{key}\" isn't in this version.");
        }
    }

    public static bool IsColour(string text) => text.Length == 7 && text[0] == '#' && text.Skip(1).All(char.IsAsciiHexDigit);

    /// <summary>No two seeds give exactly the same car: every number moves a little within its range.</summary>
    private static void Vary(CarDesign d, Rng random)
    {
        foreach (var c in CarControl.All)
        {
            if (c.Fixed || d.Number(c.Key) is not { } usual) continue;
            double roll = random.Next() + random.Next() - 1; // small changes are likelier
            d.Set(c.Key, Math.Min(Math.Max(c.Max, usual), Math.Max(Math.Min(c.Min, usual), usual + roll * (c.Max - c.Min) * Freedom(c.Key))));
        }
    }

    /// <summary>How much of its range a number may move: the size of a car little, its details more.</summary>
    private static double Freedom(string key)
    {
        if (ContainsAny(key, "length", "width", "height", "wheelbase", "clearance", "Radius", "Overhang")) return 0.022;
        if (ContainsAny(key, "Lamp", "lamp", "bumper") || key.EndsWith('Y')) return 0.018;
        return 0.075;
    }

    private static bool ContainsAny(string key, params ReadOnlySpan<string> parts)
    {
        foreach (string part in parts) if (key.Contains(part, StringComparison.Ordinal)) return true;
        return false;
    }

    /// <summary>Keeps the car physically possible, whatever the sliders say. The order matters: later limits use earlier results.</summary>
    private static void KeepPossible(CarDesign d)
    {
        // As everywhere here, the lowest value wins if the two limits contradict each other.
        static double Within(double x, double low, double high) => Math.Min(Math.Max(x, low), Math.Max(low, high));

        d.ArchLip = Math.Max(0.015, d.ArchLip);
        double arch = d.WheelRadius + d.ArchGap + d.ArchLip; // from the hub to the outer edge of the wheel opening
        double wheelTop = d.WheelRadius * 2;
        d.NoseBow = Math.Max(0.01, d.NoseBow);
        d.TailBow = Math.Max(0.005, d.TailBow);
        d.ScreenBow = Math.Max(0.02, d.ScreenBow);
        d.NoseCorner = Math.Max(0.06, d.NoseCorner);
        d.TailCorner = Math.Max(0.06, d.TailCorner);
        d.RoofCrown = Math.Max(0.012, d.RoofCrown);
        d.Clearance = Within(d.Clearance, 0.08, Math.Min(d.WheelRadius + 0.1, d.Height * 0.3)); // people have to fit in what's left

        d.Length = Math.Max(d.Length, arch * 4 + 1.45);
        d.FrontOverhang = Within(d.FrontOverhang, arch + d.NoseBow + 0.14, d.Length * 0.35);
        d.ScreenBase = Within(d.ScreenBase, -0.2, 1);
        d.Wheelbase = Within(d.Wheelbase, arch * 2 + 1.0, d.Length - d.FrontOverhang - arch - d.TailBow - 0.13);

        d.Height = Math.Max(d.Height, wheelTop + d.ArchGap + 0.5); // never lower than a cabin over the wheel arches allows
        d.CowlY = Within(d.CowlY, wheelTop + d.ArchGap + 0.1, d.Height - 0.32);
        d.BeltRearY = Within(d.BeltRearY, wheelTop + d.ArchGap + 0.1, d.Height - 0.32);
        d.NoseY = Within(d.NoseY, wheelTop + 0.03 - d.Wedge, d.CowlY + 0.03);
        d.TailY = Within(d.TailY, wheelTop + 0.05, d.Height - 0.1);
        d.LampTop = Within(d.LampTop, 0.4, d.NoseY - 0.045);
        d.LampBottom = Within(d.LampBottom, d.Clearance + 0.2, d.LampTop - 0.06);
        d.BumperTop = Within(d.BumperTop, d.Clearance + 0.14, d.LampBottom - 0.025);
        d.TailLampTop = Within(d.TailLampTop, 0.5, d.TailY - 0.05);
        d.TailLampBottom = Within(d.TailLampBottom, d.Clearance + 0.2, d.TailLampTop - 0.06);
        d.RearBumperTop = Within(d.RearBumperTop, d.Clearance + 0.14, d.TailLampBottom - 0.025);
        d.CharY = Within(d.CharY, wheelTop + d.ArchGap + 0.03, Math.Min(d.CowlY, d.BeltRearY) - 0.08);

        double rearAxle = d.Length / 2 - d.FrontOverhang - d.Wheelbase;
        d.RearBase = Within(d.RearBase, 0.24 - arch, d.Length / 2 + rearAxle - 0.06); // the rear pillar needs some width of its own
    }
}
