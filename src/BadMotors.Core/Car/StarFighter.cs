namespace BadMotors.Core;

/// <summary>A fighter for space: a long nose, one seat under a canopy, engines on both flanks, and wings to carry the guns.</summary>
internal sealed class StarFighter(BodyKit kit) : FutureKit(kit)
{
    private const int CockpitFront = 3, CockpitBack = 5;

    private HalfSection[] _hull = [];

    public Drawn Draw()
    {
        _hull =
        [
            Half2(5.75, Hull, 1.42, 1.5, (0.05, 1.42), (0.08, 1.46), (0.05, 1.5)),
            Half2(4.6, Hull, 1.24, 1.66, (0.24, 1.24), (0.36, 1.44), (0.2, 1.66)),
            Half2(3.0, Hull, 1.08, 1.86, (0.4, 1.08), (0.62, 1.42), (0.34, 1.86)),
            Half2(2.4, Hull, 1.03, 1.93, (0.46, 1.03), (0.7, 1.42), (0.4, 1.93)),
            Half2(1.5, Hull, 1.0, 1.98, (0.52, 1.0), (0.78, 1.42), (0.42, 1.98)),
            Half2(0.5, Hull, 0.98, 2.02, (0.56, 0.98), (0.84, 1.42), (0.42, 2.02)),
            Half2(-2.6, Hull, 0.98, 2.1, (0.62, 0.98), (0.92, 1.45), (0.5, 2.1)),
            Half2(-4.6, Hull, 1.14, 1.9, (0.5, 1.14), (0.72, 1.48), (0.42, 1.9)),
        ];
        Skin(Body, _hull, (i, j) => j == 3 && i is >= CockpitFront and < CockpitBack ? null : j == 0 || i == 0 ? Material.Paint2 : Material.Paint, crease: 20);
        DrawCockpit();
        foreach (var (side, letter) in Sides)
        {
            DrawEngines(side, letter);
            DrawWings(side);
            DrawFin(side, letter);
            NavLight(side, At(side * 0.93 * Hull, 1.45, -1.2), Body);
            LandingLeg($"R{letter}", At(side * 0.95 * Hull, 1.05, -2.2), 0.34 * U);
        }
        if (D.TailShape == "single")
        {
            Vec3[] Tall(double off) => [At(off, 2.0, -2.2), At(off * 0.5, 3.3, -4.3), At(off * 0.5, 3.3, -5.1), At(off, 1.8, -4.55)];
            Prism(Kit.AddFixed("Fin_C"), Tall(-0.05), Tall(0.05), Material.Paint2);
        }
        LandingLeg("F", At(0, 1.1, 3.0), 0.3 * U);
        Lamp("Headlight_C", Body, At(0, 1.12, 4.0), 0.09 * U, 1);
        if (HasGuns) DrawNoseGuns();
        if (Detailed) DrawFittings();
        return new(new("air", Maths.Round(75 * D.Length * D.Width / 100) * 100) { Gauge = Maths.Fixed(1.9 * B * Hull, 3), Float = 1.8 });
    }

    // ---------------------------------------------------------------- cockpit

    private void DrawCockpit()
    {
        double floor = 1.12 * H, back = _hull[CockpitBack].Z;
        Tub(_hull, CockpitFront, CockpitBack, floor);
        double z = 1.05 * S;
        string seat = Kit.AddNode(new("Seat_Driver", Body, new(0, floor, z)) { Part = "seat" });
        Frame leaning = new(Vec3.Right, new(0, Math.Cos(0.35), -Math.Sin(0.35)), new(0, Math.Sin(0.35), Math.Cos(0.35)));
        Kit.Box(seat, new(0, floor + 0.16, z + 0.12), 0.46, 0.18, 0.5, Material.Seat, 0.04);
        Kit.Box(seat, new(0, floor + 0.52, z - 0.24), 0.44, 0.74, 0.12, Material.Seat, 0.05, leaning);
        Kit.Box(Body, new(0, 1.8 * H, 2.2 * S), 0.62 * B * Hull, 0.2 * H, 0.22 * S, Material.Plastic, 0.03);
        if (Near)
        {
            Kit.Box(Body, new(0, 1.8 * H, 2.075 * S), 0.44 * B * Hull, 0.13 * H, 0.02, Material.LightGlow);
            Kit.Tube(Body, [new(0, floor, z + 0.55), new(0, floor + 0.42, z + 0.48)], 0.022, Material.Trim, 6);
        }

        string canopy = Kit.AddNode(new("Canopy", Body, new(0, _hull[CockpitBack].Points[^1].Y, back)) { Part = "hatch", Hinge = new(Vec3.Right, -0.85) });
        HalfSection Arch(double at, double high)
        {
            int i = at > 1.5 ? CockpitFront : CockpitFront + 1;
            HalfSection a = _hull[i], b = _hull[i + 1];
            var rim = Vec3.Mix(a.Points[^2], b.Points[^2], (a.Z - at * S) / (a.Z - b.Z));
            double x = rim.X + 0.02, y = rim.Y + 0.005, h = high * 0.62 * H;
            return new(at * S, (0, y), (x, y), (x * 0.98, y + h * 0.4), (x * 0.72, y + h * 0.84), (x * 0.3, y + h), (0, y + h));
        }
        HalfSection[] glass = [Arch(2.42, 0.03), Arch(1.95, 0.62), Arch(1.45, 0.95), Arch(0.95, 1), Arch(0.48, 0.86)];
        Skin(canopy, glass, (_, j) => j > 0 ? Material.Glass : null, null, null, 60);
        if (Near)
        {
            BothTubes(canopy, glass.Select(g => g.Points[1]), 0.022, Material.Trim);
            foreach (int i in new[] { 1, 4 }) BothTubes(canopy, glass[i].Points[1..], 0.022, Material.Trim);
        }
        // the hump behind it
        HalfSection last = Arch(0.46, 0.84);
        HalfSection End(double at, double share) => new(at * S, [.. last.Points.Select((p, j) => new Vec3(p.X * share, Maths.Lerp(2.0 * H, p.Y, j < 2 ? 0 : share), at * S))]);
        Skin(Body, [last, End(-0.6, 0.85), End(-2.4, 0.3)], (_, j) => j == 0 ? Material.Underbody : Material.Paint, crease: 35);
    }

    // ---------------------------------------------------------------- engines, wings, guns

    private void DrawEngines(int side, char letter)
    {
        (double X, double Y, double R)[] places = D.Thrusters switch
        {
            "six" => [(1.25, 1.95, 0.34), (1.25, 1.08, 0.34), (1.85, 1.5, 0.34)],
            "four" => [(1.35, 1.94, 0.42), (1.35, 1.04, 0.42)],
            _ => [(1.42, 1.5, 0.6)],
        };
        for (int i = 0; i < places.Length; i++)
        {
            var (px, y, share) = places[i];
            double x = side * (0.9 * Hull + px - 0.9), r = share * U;
            string engine = Kit.AddNode(new($"Engine_{letter}{(places.Length > 1 ? i + 1 : "")}", Body, At(x, y, -2.6)) { Part = "engine" });
            Vec3 Along(double z) => At(x, y, z);
            Kit.Tube(engine, [Along(0.3), Along(0.1), Along(-1.2), Along(-3.6), Along(-4.6)], [r * 0.86, r * 0.96, r, r * 0.95, r * 0.76], Material.Paint, 18);
            Kit.Tube(engine, [Along(0.24), Along(0.32)], r * 0.76, Material.Underbody, 18);
            Kit.Tube(engine, [Along(0.2), Along(0.42), Along(0.62)], [r * 0.4, r * 0.3, r * 0.04], Material.Mechanical, 12);
            Nozzle(engine, Along(-4.75), r * 0.86, 0.95 * S);
            if (!Near) continue;
            foreach (double z in new[] { -0.5, -3.2 }) Kit.Tube(engine, [Along(z), Along(z - 0.22)], r * 1.04, Material.Paint2, 18);
        }
        Kit.Box(Body, At(side * (0.9 * Hull + 0.1), 1.5, -2.0), 0.8 * B, 0.42 * H, 2.6 * S, Material.Paint2, 0.08);
    }

    private void DrawWings(int side)
    {
        double root = 0.9 * Hull + 0.35, tip = Half / B - 0.14;
        if (D.WingShape == "cross")
            foreach (int up in new[] { 1, -1 }) DrawWing(side, root, tip, 1.5 + up * 0.12, Math.Clamp(1.5 + up * 1.05, 0.62, 2.7), 0.1, -3.3, -1.5, -3.2);
        else if (D.WingShape == "forward") DrawWing(side, root, tip, 1.5, 1.62, -0.8, -3.7, 1.3, 0.0);
        else DrawWing(side, root, tip, 1.5, 1.34, 0.5, -3.4, -2.6, -3.9);
    }

    /// <summary>A flat wing with a coloured tip, a gun or a pod on its end.</summary>
    private void DrawWing(int side, double root, double tip, double yRoot, double yTip, double frontRoot, double backRoot, double frontTip, double backTip)
    {
        Vec3 On(double across, double chord, double up) =>
            At(side * Maths.Lerp(root, tip, across), Maths.Lerp(yRoot, yTip, across), Maths.Lerp(Maths.Lerp(frontRoot, frontTip, across), Maths.Lerp(backRoot, backTip, across), chord)) + new Vec3(0, up * Maths.Lerp(0.11, 0.035, across) * H, 0);
        Vec3[] Rib(double across) => [On(across, 0, 0), On(across, 0.3, 1), On(across, 0.7, 0.8), On(across, 1, 0), On(across, 0.7, -0.8), On(across, 0.3, -1)];
        Prism(Body, Rib(-0.1), Rib(0.78), Material.Paint);
        Prism(Body, Rib(0.78), Rib(1), Material.Paint2);
        var end = On(1, 0.5, 0);
        if (HasGuns)
        {
            Kit.Tube(Body, [end with { Z = end.Z - 0.9 * S }, end with { Z = end.Z - 0.7 * S }, end with { Z = end.Z + 0.6 * S }, end with { Z = end.Z + 0.8 * S }], [0.05 * U, 0.12 * U, 0.12 * U, 0.07 * U], Material.Paint, 12);
            LongGun(Body, end with { Z = end.Z + 0.6 * S }, 1.7 * S, 0.04 * U);
        }
        else Kit.Box(Body, end, 0.06, 0.34 * H, 1.2 * S, Material.Paint2, 0.02);
        if (HasRockets)
        {
            var pod = On(0.45, 0.4, 0) + new Vec3(0, -0.42 * H, 0);
            Kit.Box(Body, pod + new Vec3(0, 0.26 * H, 0), 0.07, 0.3 * H, 0.6 * S, Material.Mechanical);
            RocketPod(Body, pod, 0.42 * U);
        }
        if (!Detailed) return;
        Vec3[] Flap(double lift) => [.. new[] { On(0.3, 0.76, 0.85), On(0.72, 0.76, 0.85), On(0.72, 0.96, 0.5), On(0.3, 0.96, 0.5) }.Select(p => p + new Vec3(0, lift, 0))];
        Prism(Body, Flap(-0.03), Flap(0.02), Material.Paint2);
    }

    private void DrawFin(int side, char letter)
    {
        TailBlock(letter, Body, At(side * 0.3 * Hull, 1.6, -4.6), At(side * 0.3 * Hull, 1.6, -4.61));
        if (D.TailShape != "twin") return;
        double x = 0.9 * Hull;
        Vec3[] Fin(double off) => [At(side * x + off, 1.85, -2.6), At(side * (x + 0.45) + off * 0.5, 3.3, -4.2), At(side * (x + 0.45) + off * 0.5, 3.3, -5.0), At(side * x + off, 1.75, -4.4)];
        Prism(Kit.AddNode(new($"Fin_{letter}", Body, At(side * x, 1.85, -3.6))), Fin(-0.05), Fin(0.05), Material.Paint2);
    }

    private void DrawNoseGuns()
    {
        foreach (int side in CarBuild.BothSides) LongGun(Body, At(side * 0.5 * Hull, 1.22, 2.7), 1.7 * S, 0.035 * U);
    }

    private void DrawFittings()
    {
        Vents(Body, At(0, 2.1, -3.0), 0.55 * B * Hull, 1.0 * S, 7);
        Kit.Tube(Body, [At(0, 2.12, -1.95), At(0, 2.24, -1.95)], [0.17 * U, 0.13 * U], Material.Mechanical, 14); // where a robot would sit
        Kit.Tube(Body, [At(0, 2.2, -1.95), At(0, 2.3, -1.95)], [0.12 * U, 0.05 * U], Material.LightGlow, 12);
        foreach (int side in CarBuild.BothSides)
        {
            Kit.Box(Body, At(side * 0.5 * Hull, 1.62, 3.4), 0.1, 0.12 * H, 0.5 * S, Material.Trim, 0.02);
            foreach (double z in new[] { 3.28, 3.52 }) Kit.Tube(Body, [At(side * 0.53 * Hull, 1.62, z), At(side * 0.6 * Hull, 1.64, z)], [0.03, 0.05], Material.Mechanical, 8);
            Kit.Tube(Body, [At(side * 0.84 * Hull, 1.42, 0.7), At(side * 0.74 * Hull, 1.42, 2.0)], 0.02, Material.LightGlow, 5);
        }
    }
}
