namespace BadMotors.Core;

/// <summary>The material slots of a car. Their names end up in the GLB; a game repaints a car by changing `Paint`.</summary>
public enum Material
{
    Paint, Paint2, Glass, GlassDark, Chrome, Trim, Plastic, Rubber, Rim, Interior, Leather, Underbody, Mechanical, LightHead, LightTail, LightIndicator, LightReverse, Canvas, Wood, Plate,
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
    };

    public static MaterialLook Of(Material material) => Looks[material];
}
