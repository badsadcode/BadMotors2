namespace BadMotors.Core;

/// <summary>A round lamp in a ring, as trains and buses have them.</summary>
internal static class RoundLamp
{
    /// <param name="way">1 when it looks ahead, -1 when it looks back.</param>
    public static void Draw(BodyKit kit, string name, Vec3 at, double radius, int way, Material material = Material.LightHead, Material ring = Material.Chrome)
    {
        string part = kit.AddNode(new(name, "Body", at) { Light = material == Material.LightTail ? "tail" : "head" });
        Vec3 Ahead(double z) => at with { Z = at.Z + way * z };
        kit.Tube(part, [Ahead(-0.06), Ahead(0.03)], radius * 1.18, ring, 12);
        kit.Tube(part, [Ahead(0.025), Ahead(0.042), Ahead(0.055)], [radius, radius, radius * 0.6], material, 12);
    }
}
