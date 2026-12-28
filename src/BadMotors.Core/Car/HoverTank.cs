namespace BadMotors.Core;

/// <summary>A tank without tracks: four pads carry it, two rails throw whatever it shoots.</summary>
internal sealed class HoverTank(BodyKit kit) : FutureKit(kit)
{
    public Drawn Draw()
    {
        DrawHull();
        foreach (var (side, letter) in Sides) DrawSide(side, letter);
        DrawTurret();
        return new(new("cushion", Maths.Round(150 * D.Length * D.Width * D.Height / 100) * 100) { Gauge = Maths.Fixed(2.6 * B, 3), Float = 0.4 });
    }

    private void DrawHull()
    {
        HalfSection[] hull =
        [
            Half2(3.6, 1, 0.55, 0.8, (0.9, 0.55), (1.05, 0.66), (0.85, 0.8)),
            Half2(2.5, 1, 0.3, 1.2, (1.1, 0.3), (1.35, 0.75), (1.1, 1.2)),
            Half2(1.3, 1, 0.25, 1.45, (1.15, 0.25), (1.4, 0.8), (1.15, 1.45)),
            Half2(-2.4, 1, 0.25, 1.5, (1.15, 0.25), (1.4, 0.8), (1.15, 1.5)),
            Half2(-3.4, 1, 0.5, 1.35, (1.05, 0.5), (1.25, 0.85), (1.0, 1.35)),
        ];
        Skin(Body, hull, (_, j) => j switch { 0 => Material.Underbody, 1 => Material.Paint2, _ => Material.Paint }, crease: 18);
        Kit.AddPlace(new(Body, At(0, 0.6, 1.5), "driver") { NoDoor = true });
        if (!Near) return;
        Kit.Box(Body, At(0, 1.33, 1.95), 0.7 * B, 0.12, 0.4 * S, Material.Trim, 0.04); // what the driver looks through
        Kit.Box(Body, At(0, 1.36, 2.06), 0.56 * B, 0.08, 0.3 * S, Material.GlassDark, 0.02);
        Vents(Body, At(0, 1.5, -2.2), 1.5 * B, 1.0 * S, 7);
        foreach (int side in CarBuild.BothSides) Nozzle(Body, At(side * 0.55, 0.95, -3.35), 0.27 * U, 0.5 * S);
        if (!Detailed) return;
        foreach (int side in CarBuild.BothSides)
        {
            Kit.Tube(Body, [At(side * 0.95, 0.62, 3.6), At(side * 0.95, 0.55, 3.75), At(side * 0.65, 0.55, 3.75), At(side * 0.65, 0.62, 3.6)], 0.035, Material.Mechanical, 6); // to tow it home
            Kit.Box(Body, At(side * 0.85, 1.52, -1.35), 0.5 * B, 0.16 * H, 0.5 * S, Material.Paint2, 0.04);
        }
        foreach (double x in new[] { -0.6, -0.2, 0.2, 0.6 }) Kit.Box(Body, At(x, 1.03, 2.95), 0.3 * B, 0.05, 0.5 * S, Material.Paint2, 0.015, new(Vec3.Right, new Vec3(0, 0.94, 0.34).Unit(), new Vec3(0, -0.34, 0.94).Unit()));
    }

    /// <summary>A long pod with two pads under it.</summary>
    private void DrawSide(int side, char letter)
    {
        Vec3[] Outline(double x, double thin) =>
            [At(side * x, 0.42 + thin, 3.3), At(side * x, 0.95 - thin, 2.7), At(side * x, 1.05 - thin, -2.9), At(side * x, 0.85 - thin, -3.5), At(side * x, 0.4 + thin, -3.4), At(side * x, 0.3 + thin, 2.6)];
        Prism(Body, Outline(1.3, 0), Outline(1.88, 0.09), Material.Paint);
        foreach (var (id, z) in new[] { ('F', 2.0), ('R', -2.2) }) Pad($"{id}{letter}", At(side * 1.5, 0.24, z), 0.52 * U);
        Lamp($"Headlight_{letter}", Body, At(side * 1.5, 0.68, 3.02), 0.08 * U, 1);
        TailBlock(letter, Body, At(side * 1.55, 0.72, -3.46), At(side * 1.55, 0.72, -3.47));
        if (!Near) return;
        Kit.Tube(Body, [At(side * 1.87, 0.6, 2.4), At(side * 1.89, 0.6, -2.8)], 0.025 * U, Material.LightGlow, 5);
        if (!Detailed) return;
        foreach (double z in BodyKit.Spread(-2.7, 2.3, 4))
        {
            Kit.Box(Body, At(side * 1.88, 0.8, z), 0.06, 0.2 * H, 1.1 * S, Material.Paint2, 0.02);
            if (Fine) foreach (double q in new[] { -0.45, 0.45 }) Kit.Tube(Body, [At(side * 1.89, 0.8, z + q), At(side * 1.92, 0.8, z + q)], 0.03, Material.Mechanical, 6);
        }
    }

    private void DrawTurret()
    {
        string turret = Kit.AddNode(new("Turret", Body, At(0, 1.5, -0.4)) { Part = "turret", Joint = new(Vec3.Up, -Math.PI, Math.PI), Cycle = [0, 0.7, 0.7, 0, -0.7, -0.7, 0, 0] });
        Kit.Tube(turret, [At(0, 1.42, -0.4), At(0, 1.58, -0.4)], 0.85 * U, Material.Trim, 20);
        HalfSection[] shell =
        [
            Half2(1.0, 1, 1.68, 1.92, (0.42, 1.68), (0.5, 1.78), (0.4, 1.92)),
            Half2(0.3, 1, 1.55, 2.2, (0.85, 1.55), (1.12, 1.76), (0.75, 2.2)),
            Half2(-1.1, 1, 1.55, 2.28, (0.9, 1.55), (1.18, 1.8), (0.8, 2.28)),
            Half2(-1.9, 1, 1.7, 2.16, (0.7, 1.7), (0.9, 1.86), (0.65, 2.16)),
        ];
        Skin(turret, shell, (_, j) => j == 0 ? Material.Underbody : Material.Paint, crease: 18);
        Kit.AddPlace(new(turret, At(0.4, 1.35, -0.6), "gunner"));
        Hatch("Hatch", turret, At(0.42, 2.27, -0.9), 0.27 * U);

        if (HasGuns) DrawGun(turret);
        if (HasRockets) foreach (int side in CarBuild.BothSides) RocketPod(turret, At(side * 1.32, 2.0, -0.55), 0.42 * U);
        if (!Near) return;
        Aerial(turret, At(-0.6, 2.2, -1.5), 1.1);
        Kit.Tube(turret, [At(-0.45, 2.22, -0.5), At(-0.45, 2.4, -0.5)], 0.1 * U, Material.Mechanical, 10);
        Kit.Box(turret, At(-0.45, 2.47, -0.5), 0.36 * U, 0.2 * U, 0.26 * U, Material.Trim, 0.03);
        Kit.Box(turret, At(-0.45, 2.47, -0.36), 0.26 * U, 0.11 * U, 0.03, Material.LightGlow);
        if (Detailed) foreach (int side in CarBuild.BothSides) foreach (double q in new[] { 0, 0.16, 0.32 }) Kit.Tube(turret, [At(side * 1.05, 1.95, 0.1 - q), At(side * 1.22, 2.06, 0.22 - q)], 0.055 * U, Material.Trim, 8); // smoke
    }

    /// <summary>Two rails with a glow between them.</summary>
    private void DrawGun(string turret)
    {
        string gun = Kit.AddNode(new("Gun", turret, At(0, 1.82, 0.7)) { Part = "gun", Joint = new(Vec3.Right, -0.3, 0.12), Cycle = [0, -0.12, -0.12, 0, 0, -0.18, 0, 0] });
        Kit.Box(gun, At(0, 1.82, 0.95), 0.62 * B, 0.4 * H, 0.7 * S, Material.Paint2, 0.08);
        string barrel = Kit.AddNode(new("Barrel", gun, At(0, 1.82, 1.2)) { Part = "barrel", Joint = new(Vec3.Ahead, -0.35, 0, true), Cycle = [0, 0, -0.3, 0, 0, -0.3, 0, 0] });
        foreach (int side in CarBuild.BothSides) Kit.Box(barrel, At(side * 0.13, 1.82, 2.75), 0.09 * B, 0.2 * H, 3.2 * S, Material.Mechanical, 0.02);
        Kit.Box(barrel, At(0, 1.82, 2.7), 0.05 * B, 0.06 * H, 3.0 * S, Material.LightGlow);
        foreach (double z in Near ? new[] { 1.5, 2.5, 3.5, 4.25 } : [1.5]) Kit.Box(barrel, At(0, 1.82, z), 0.42 * B, 0.28 * H, 0.14 * S, Material.Trim, 0.03);
    }
}
