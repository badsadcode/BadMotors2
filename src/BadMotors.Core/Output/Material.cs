namespace BadMotors.Core;

/// <summary>The material slots of a car. Their names end up in the GLB; a game repaints a car by changing `Paint`.</summary>
public enum Material
{
    Paint, Paint2, Glass, GlassDark, Chrome, Trim, Plastic, Rubber, Rim, Interior, Leather, Underbody, Mechanical, LightHead, LightTail, LightIndicator, LightReverse, Canvas, Wood, Plate,
    LightBeacon, LensDead, WoodPale, Cargo, Gravel, Sand, Scrap, Roof, Coal, Hay, Lining, Seat, Fabric, Frame, Bin, LightGreen,
    LightGlow, SolarBlue, Antifoul, DeckGreen, DeckGrey, Tarred, Tallow, Gilt, Bronze, Lantern, BoxBlue, BoxGreen, BoxGrey, BoxYellow, Sailcloth, FlagBlack, Net, Rope, Crate, LifeRed, LifeOrange,
}

public static class Materials
{
    /// <summary>True for everything that gives light.</summary>
    public static bool IsLamp(this Material m) => m is Material.LightHead or Material.LightTail or Material.LightIndicator or Material.LightReverse or Material.LightBeacon or Material.LightGreen or Material.LightGlow;
}

/// <summary>How a slot looks when it's new. Colours are written like #rrggbb.</summary>
/// <param name="Glow">Colour of the light it gives when switched on, or null.</param>
/// <param name="ClearCoat">Roughness of the lacquer on top, or null for none.</param>
public sealed record MaterialLook(string Colour, double Metal, double Rough, double Opacity = 1, string? Glow = null, double? ClearCoat = null)
{
    private static readonly Dictionary<Material, MaterialLook> Looks = new()
    {
        [Material.Paint] = new("#888888", 0.25, 0.38, ClearCoat: 0.06),
        [Material.Paint2] = new("#eeeeea", 0.1, 0.4, ClearCoat: 0.08),
        [Material.Glass] = new("#10171a", 0, 0.04, Opacity: 0.72),
        [Material.GlassDark] = new("#0c1113", 0, 0.05),
        [Material.Chrome] = new("#d3d6d8", 1, 0.16),
        [Material.Trim] = new("#17181a", 0, 0.55),
        [Material.Plastic] = new("#2a2c2e", 0, 0.75),
        [Material.Rubber] = new("#141414", 0, 0.9),
        [Material.Rim] = new("#b4b8bb", 0.85, 0.32),
        [Material.Interior] = new("#2b2725", 0, 0.9),
        [Material.Leather] = new("#8a4f2c", 0, 0.55),
        [Material.Underbody] = new("#0d0e0f", 0, 0.95),
        [Material.Mechanical] = new("#5a5d60", 0.6, 0.55),
        [Material.LightHead] = new("#e9f0f2", 0.1, 0.08, Glow: "#ffffff"),
        [Material.LightTail] = new("#a01212", 0, 0.15, Glow: "#ff1a10"),
        [Material.LightIndicator] = new("#e07a12", 0, 0.15, Glow: "#ff8a10"),
        [Material.LightReverse] = new("#e6e8e6", 0, 0.15),
        [Material.Canvas] = new("#2b2b2c", 0, 0.95),
        [Material.Wood] = new("#6a4527", 0, 0.6),
        [Material.Plate] = new("#e9e6da", 0, 0.6),
        [Material.LightBeacon] = new("#1c48d8", 0, 0.1, Glow: "#2050ff"),
        [Material.LensDead] = new("#1b1c1c", 0, 0.6),
        [Material.WoodPale] = new("#a5824f", 0, 0.75),
        [Material.Cargo] = new("#8a3a24", 0.1, 0.6),
        [Material.Gravel] = new("#857f72", 0, 1),
        [Material.Sand] = new("#b89a63", 0, 1),
        [Material.Scrap] = new("#6d5240", 0.45, 0.78),
        [Material.Roof] = new("#54585a", 0.1, 0.75),
        [Material.Coal] = new("#131314", 0.1, 0.7),
        [Material.Hay] = new("#b3984a", 0, 1),
        [Material.Lining] = new("#a79f8b", 0, 0.8),
        [Material.Seat] = new("#6b3a2a", 0, 0.7),
        [Material.Fabric] = new("#b4562a", 0, 0.95),
        [Material.Frame] = new("#888888", 0.2, 0.45),
        [Material.Bin] = new("#2f4a38", 0, 0.7),
        [Material.LightGreen] = new("#128a3a", 0, 0.15, Glow: "#18e060"), // the right wing tip of an aircraft, and starboard
        // things that hover, and things that live off the sun
        [Material.LightGlow] = new("#2fb4e8", 0, 0.2, Glow: "#38c8ff"),
        [Material.SolarBlue] = new("#14264d", 0.4, 0.25),
        // boats
        [Material.Antifoul] = new("#6b2620", 0, 0.75),
        [Material.DeckGreen] = new("#3f5a4c", 0, 0.85),
        [Material.DeckGrey] = new("#565e61", 0, 0.9),
        [Material.Tarred] = new("#35261b", 0, 0.7),
        [Material.Tallow] = new("#8f8468", 0, 0.85),
        [Material.Gilt] = new("#c08f34", 0.55, 0.42),
        [Material.Bronze] = new("#a8813c", 0.9, 0.38),
        [Material.Lantern] = new("#f2d58c", 0, 0.35),
        [Material.Sailcloth] = new("#ddd3b8", 0, 0.95),
        [Material.FlagBlack] = new("#17171a", 0, 0.95),
        [Material.Net] = new("#2f6a58", 0, 1),
        [Material.Rope] = new("#c2b189", 0, 1),
        [Material.Crate] = new("#2d6f95", 0, 0.7),
        [Material.LifeRed] = new("#c8371c", 0, 0.5),
        [Material.LifeOrange] = new("#d9591c", 0, 0.5),
        // containers, together with Cargo
        [Material.BoxBlue] = new("#1f4e79", 0.1, 0.6),
        [Material.BoxGreen] = new("#2f6b4f", 0.1, 0.6),
        [Material.BoxGrey] = new("#a3a8a6", 0.1, 0.6),
        [Material.BoxYellow] = new("#c8921c", 0.1, 0.6),
    };

    public static MaterialLook Of(Material material) => Looks[material];

    /// <summary>What age does to everything that isn't painted metal: the colour it goes to, how far, how much rougher it gets and which share of its shine it loses.</summary>
    private static readonly Dictionary<Material, (string Colour, double Share, double Rougher, double Duller)> Age = new()
    {
        [Material.Chrome] = ("#8a6a4c", 0.55, 0.4, 0.35), [Material.Rim] = ("#6d4429", 0.7, 0.5, 0.6), [Material.Mechanical] = ("#5c3a24", 0.7, 0.3, 0.5),
        [Material.Trim] = ("#5b5a56", 0.4, 0.3, 0), [Material.Plastic] = ("#6a6862", 0.45, 0.2, 0), [Material.Rubber] = ("#55524c", 0.35, 0.1, 0),
        [Material.Glass] = ("#565a50", 0.3, 0.15, 0), [Material.GlassDark] = ("#454840", 0.3, 0.2, 0), [Material.LightHead] = ("#b9ab7a", 0.5, 0.3, 0),
        [Material.Canvas] = ("#8c8468", 0.4, 0, 0), [Material.Wood] = ("#6f675c", 0.55, 0.3, 0), [Material.WoodPale] = ("#7d7568", 0.4, 0.2, 0),
        [Material.Cargo] = ("#6e3f28", 0.5, 0.3, 0), [Material.Scrap] = ("#5a3523", 0.5, 0.15, 0.5), [Material.Roof] = ("#6b4b37", 0.45, 0.2, 0),
        [Material.Frame] = ("#6b4b37", 0.45, 0.35, 0.3), [Material.Interior] = ("#4c443a", 0.35, 0, 0), [Material.Lining] = ("#7d6f55", 0.5, 0, 0), [Material.Plate] = ("#9c927a", 0.4, 0.2, 0),
    };
    /// <summary>How much of the dirt sticks to it.</summary>
    private static readonly Dictionary<Material, double> Dust = new()
    {
        [Material.Chrome] = 0.35, [Material.Rim] = 0.55, [Material.Mechanical] = 0.5, [Material.Trim] = 0.4, [Material.Plastic] = 0.4, [Material.Rubber] = 0.6, [Material.Glass] = 0.45,
        [Material.GlassDark] = 0.4, [Material.LightHead] = 0.3, [Material.LightTail] = 0.25, [Material.LightIndicator] = 0.25, [Material.Canvas] = 0.35, [Material.Fabric] = 0.35,
        [Material.Wood] = 0.3, [Material.Cargo] = 0.35, [Material.Scrap] = 0.35, [Material.Roof] = 0.35, [Material.Frame] = 0.4, [Material.Plate] = 0.45, [Material.Underbody] = 0.3,
        [Material.BoxBlue] = 0.35, [Material.BoxGreen] = 0.35, [Material.BoxGrey] = 0.35, [Material.BoxYellow] = 0.35, [Material.DeckGreen] = 0.35, [Material.DeckGrey] = 0.35, [Material.Net] = 0.3,
        [Material.Rope] = 0.35, [Material.LifeRed] = 0.25, [Material.LifeOrange] = 0.25, [Material.Sailcloth] = 0.3, [Material.Tarred] = 0.3, [Material.Gilt] = 0.3, [Material.Crate] = 0.35,
    };

    /// <summary>The same material after some years. Wear and dirt go from 0 to 1.</summary>
    public MaterialLook After(Material material, double wear, double dirt)
    {
        var look = this;
        if (wear != 0 && Age.TryGetValue(material, out var age))
            look = look with { Colour = Blend(look.Colour, age.Colour, age.Share * wear), Rough = Math.Min(1, look.Rough + age.Rougher * wear), Metal = look.Metal * (1 - age.Duller * wear) };
        if (dirt != 0 && Dust.TryGetValue(material, out double sticks))
            look = look with { Colour = Blend(look.Colour, "#73624c", sticks * dirt), Rough = Math.Min(1, look.Rough + 0.5 * dirt), Metal = look.Metal * (1 - 0.6 * dirt) };
        return look.Opacity < 1 ? look with { Opacity = Math.Min(0.93, look.Opacity + 0.08 * wear + 0.12 * dirt) } : look;
    }

    private static string Blend(string from, string to, double share)
    {
        static int Part(string colour, int i) => Convert.ToInt32(colour.Substring(1 + i * 2, 2), 16);
        return "#" + string.Concat(Enumerable.Range(0, 3).Select(i => ((int)Maths.Round(Part(from, i) + (Part(to, i) - Part(from, i)) * share)).ToString("x2")));
    }
}
