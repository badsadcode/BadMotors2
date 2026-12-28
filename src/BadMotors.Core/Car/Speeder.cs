namespace BadMotors.Core;

/// <summary>A hover bike: a saddle on an engine, with two vanes in front to steer by.</summary>
internal sealed class Speeder(BodyKit kit) : FutureKit(kit)
{
    public Drawn Draw()
    {
        HalfSection[] body =
        [
            Half2(0.75, 1, 0.42, 0.72, (0.1, 0.42), (0.16, 0.55), (0.1, 0.72)),
            Half2(0.35, 1, 0.34, 0.92, (0.16, 0.34), (0.24, 0.6), (0.14, 0.92)),
            Half2(-0.15, 1, 0.32, 0.84, (0.18, 0.32), (0.26, 0.58), (0.14, 0.84)),
            Half2(-0.8, 1, 0.34, 0.82, (0.2, 0.34), (0.3, 0.6), (0.17, 0.82)),
            Half2(-1.25, 1, 0.45, 0.74, (0.14, 0.45), (0.2, 0.58), (0.12, 0.74)),
        ];
        Skin(Body, body, (_, j) => j switch { 0 => Material.Underbody, 1 => Material.Paint2, _ => Material.Paint }, crease: 26);
        Kit.Beam(Kit.AddFixed("Seat"), [new(-0.02 * S, 0.93 * H, 0.82 * H, 0.1 * B), new(-0.45 * S, 0.89 * H, 0.8 * H, 0.15 * B), new(-0.95 * S, 0.95 * H, 0.8 * H, 0.13 * B)], Material.Leather);
        Kit.AddPlace(new(Body, At(0, 0.92, -0.35), "driver", "ride"));
        Kit.AddPlace(new(Body, At(0, 0.95, -0.75), "passenger", "ride"));

        DrawFront();
        Pad("R", At(0, 0.22, -0.65), 0.27 * U);
        foreach (var (side, letter) in Sides)
        {
            Kit.Tube(Body, [At(side * 0.33, 0.56, -0.35), At(side * 0.33, 0.56, -0.45), At(side * 0.33, 0.56, -1.2)], [0.07 * U, 0.12 * U, 0.12 * U], Material.Paint, 14);
            Nozzle(Body, At(side * 0.33, 0.56, -1.2), 0.12 * U, 0.26 * S);
            Prism(Body, Fin(side, -0.012), Fin(side, 0.012), Material.Paint2);
            if (HasGuns) LongGun(Body, At(side * 0.3, 0.48, 0.1), 0.95 * S, 0.028 * U);
            if (HasRockets) RocketPod(Body, At(side * 0.42, 0.72, -0.85), 0.17 * U);
            TailBlock(letter, Body, At(side * 0.1, 0.68, -1.25), At(side * 0.1, 0.68, -1.25));
            if (!Near) continue;
            Kit.Box(Body, At(side * 0.34, 0.36, -0.05), 0.2 * B, 0.035, 0.16 * S, Material.Mechanical, 0.01); // for the feet
            Kit.Tube(Body, [At(side * 0.1, 0.42, -0.05), At(side * 0.26, 0.36, -0.05), At(side * 0.42, 0.36, -0.05)], 0.018, Material.Mechanical, 6);
        }
        if (Detailed) DrawFittings();
        return new(new("cushion", Maths.Round(70 * D.Length * D.Height / 10) * 10) { Float = 0.32 });
    }

    private Vec3[] Fin(int side, double off) => [.. new[] { (0.1, 0.8, -0.95), (0.2, 1.12, -1.3), (0.2, 1.12, -1.5), (0.12, 0.72, -1.25) }.Select(p => At(side * p.Item1, p.Item2, p.Item3) + new Vec3(off, 0, 0))];

    /// <summary>Handlebars, screen and vanes turn together.</summary>
    private void DrawFront()
    {
        string front = Kit.AddNode(new("Fork", Body, At(0, 0.72, 0.62)) { Part = "steering", Joint = new(Vec3.Up, -0.4, 0.4), Cycle = [0, 0.3, 0.3, 0, -0.3, -0.3, 0, 0] });
        foreach (int side in CarBuild.BothSides)
        {
            Kit.Tube(front, [At(side * 0.09, 0.66, 0.6), At(side * 0.2, 0.52, 1.0), At(side * 0.22, 0.42, 1.35)], 0.035 * U, Material.Mechanical, 8);
            Vec3[] Vane(double off) => [At(side * 0.22, 0.62, 1.1) + new Vec3(off, 0, 0), At(side * 0.24, 0.5, 1.58) + new Vec3(off, 0, 0), At(side * 0.24, 0.24, 1.42) + new Vec3(off, 0, 0), At(side * 0.22, 0.28, 1.08) + new Vec3(off, 0, 0)];
            Prism(front, Vane(-0.02), Vane(0.02), Material.Paint);
            Kit.Tube(front, [At(side * 0.05, 0.9, 0.5), At(side * 0.22, 1.04, 0.42), At(side * 0.4, 1.02, 0.24)], 0.018, Material.Trim, 6);
            Kit.Tube(front, [At(side * 0.3, 1.03, 0.34), At(side * 0.43, 1.02, 0.21)], 0.026, Material.Rubber, 7);
        }
        Kit.Tube(front, [At(-0.22, 0.4, 1.3), At(0.22, 0.4, 1.3)], 0.03, Material.Mechanical, 7);
        string pad = Pad("F", At(0, 0.22, 1.1), 0.21 * U);
        Kit.Car.Nodes[pad].MoveTo(front);
        Kit.Tube(front, [At(0, 0.3, 1.1), At(0, 0.4, 1.3)], 0.04 * U, Material.Mechanical, 7);
        Lamp("Headlight_C", front, At(0, 0.74, 0.8), 0.075 * U, 1);
        Vec3[] Screen(double off) => [At(-0.16, 0.92, 0.6 + off), At(0.16, 0.92, 0.6 + off), At(0.11, 1.16, 0.44 + off), At(-0.11, 1.16, 0.44 + off)];
        Prism(front, Screen(-0.006), Screen(0.006), Material.Glass);
    }

    private void DrawFittings()
    {
        Kit.Box(Body, At(0, 0.93, 0.3), 0.14 * B, 0.03, 0.12 * S, Material.LightGlow);
        foreach (int side in CarBuild.BothSides)
        {
            Kit.Tube(Body, [At(side * 0.25, 0.62, 0.3), At(side * 0.28, 0.66, 0), At(side * 0.33, 0.62, -0.3)], 0.022, Material.Chrome, 6);
            Kit.Box(Body, At(side * 0.27, 0.68, -0.72), 0.07 * B, 0.18 * H, 0.42 * S, Material.Canvas, 0.03);
            foreach (double q in BodyKit.Spread(-1.05, -0.55, 4)) Kit.Tube(Body, [At(side * 0.33, 0.56, q), At(side * 0.33, 0.56, q + 0.03)], 0.13 * U, Material.Trim, 14);
        }
        Aerial(Body, At(0.1, 0.8, -1.1), 0.6);
    }
}
