namespace BadMotors.Core;

/// <summary>A dropship: a blunt armoured hull with a hold behind the cockpit, a ramp for a tail, and four engines that swivel.</summary>
internal sealed class Dropship(BodyKit kit) : FutureKit(kit)
{
    /// <summary>Where the hull ends, on one of the usual size.</summary>
    private const double Tail = -5.6;

    /// <summary>How much longer, wider and higher than usual it is. The hull itself stretches less.</summary>
    private double _s, _b, _h, _wide;
    private HalfSection[] _hull = [];

    public Drawn Draw()
    {
        (_s, _b, _h) = (D.Length / 12.35, D.Width / 9.4, D.Height / 4.4);
        _wide = Maths.Clamp(_b, 0.85, 1.15) * Hull;
        DrawHull();
        if (Opens) foreach (int side in CarBuild.BothSides) Kit.AddPlace(new(Body, new(side * 0.4 * _wide, 1.42 * _h, 4.05 * _s), side > 0 ? "driver" : "copilot"));
        DrawHold();
        (char Id, double Z)[] engines = D.Thrusters switch { "two" => [('M', -0.7)], "six" => [('F', 2.75), ('M', -0.4), ('R', -3.55)], _ => [('F', 2.75), ('R', -3.55)] };
        foreach (var (side, letter) in Sides)
            foreach (var (id, z) in engines) DrawEngine(side, $"{id}{letter}", z * _s, id == engines[0].Id);
        foreach (var (side, letter) in Sides) DrawSide(side, letter);
        if (D.TailShape == "single") DrawTallFin();
        if (HasGuns) DrawChinGun();
        if (HasRockets) foreach (int side in CarBuild.BothSides) DrawRockets(side);
        if (Detailed)
        {
            DrawRoof();
            foreach (int side in CarBuild.BothSides) DrawPlating(side);
        }
        if (Near)
        {
            Kit.Tube(Body, [new(0, 3.2 * _h, 1.4 * _s), new(0, 3.95 * _h, 1.15 * _s)], [0.022, 0.008], Material.Trim, 5);
            Kit.Tube(Body, [new(0, 3.25 * _h, 2.2 * _s), new(0, 3.25 * _h + 0.12, 2.2 * _s)], [0.3, 0.24], Material.Paint2, 14);
        }
        return new(new("air", Maths.Round(110 * D.Length * D.Width / 500) * 500) { Gauge = Maths.Fixed(2.6 * _wide, 3), Float = 1.6 });
    }

    // ---------------------------------------------------------------- hull

    /// <summary>The skin runs from the nose to the tail, and from there back in as the walls of the hold.</summary>
    private void DrawHull()
    {
        HalfSection Section(double z, double belly, double x1, double x2, double y2, double x3, double y3, double x4, double y4, double top) =>
            new(z * _s, (0, belly * _h), (x1 * _wide, belly * _h), (x2 * _wide, y2 * _h), (x3 * _wide, y3 * _h), (x4 * _wide, y4 * _h), (0, top * _h));
        HalfSection Inside(double z) => Section(z, 0.95, 0.98, 1.2, 1.25, 1.16, 2.25, 0.74, 2.78, 2.82);
        _hull =
        [
            Section(6.5, 1.32, 0.42, 0.6, 1.46, 0.58, 1.72, 0.36, 1.86, 1.88),
            Section(5.5, 1.0, 0.78, 1.08, 1.3, 1.04, 1.95, 0.66, 2.28, 2.32),
            Section(4.15, 0.85, 0.98, 1.36, 1.25, 1.28, 2.32, 0.84, 3.05, 3.1),
            Section(3.3, 0.8, 1.1, 1.5, 1.25, 1.42, 2.4, 0.98, 3.24, 3.28),
            Section(-4.3, 0.8, 1.18, 1.56, 1.25, 1.5, 2.4, 1.02, 3.28, 3.32),
            Section(Tail, 0.82, 1.14, 1.42, 1.25, 1.36, 2.32, 0.92, 3.02, 3.06),
            Inside(Tail),
            Inside(1.6),
        ];
        Skin(Body, _hull, (i, j) => (i, j) switch
        {
            (5, _) => Material.Trim,
            (6, 0) => Material.DeckGrey,
            (6, _) => Material.Interior,
            (1, > 2) => Material.GlassDark,
            (_, 0) or (0, 1) => Material.Paint2,
            _ => Material.Paint,
        }, Material.Trim, Material.Interior, 20);
        if (!Near) return;

        // the frame of the windows
        foreach (int side in CarBuild.BothSides)
        {
            Vec3 At(int i, int j) => _hull[i].Points[j].OnSide(side);
            foreach (int j in new[] { 3, 4 }) Kit.Tube(Body, [At(1, j), At(2, j)], 0.045, Material.Paint, 5);
            Kit.Tube(Body, [Vec3.Mix(At(1, 3), At(2, 3), 0.52), Vec3.Mix(At(1, 4), At(2, 4), 0.52)], 0.035, Material.Paint, 5);
        }
        Kit.Tube(Body, [_hull[1].Points[5], _hull[2].Points[5]], 0.035, Material.Paint, 5);
    }

    /// <summary>The hold with its benches, and the ramp that shuts it.</summary>
    private void DrawHold()
    {
        double floor = 0.95 * _h, z = Tail * _s - 0.02, length = (2.82 - 0.95) * _h;
        (double X, double Y)[] half = [.. _hull[6].Points[1..5].Select(p => (p.X * 0.985, p.Y))];
        string ramp = Kit.AddNode(new("Ramp", Body, new(0, floor, z)) { Part = "ramp", Hinge = new(Vec3.Right, -Maths.Fixed(Math.PI / 2 + Math.Asin(Math.Min(0.95, (floor - 0.03) / length)), 3)) });
        Kit.FrontPlate(ramp, [.. half, .. half.Reverse().Select(p => (-p.X, p.Y))], z - 0.05, z + 0.05, Material.Paint);
        if (D.Payload != "none") Load(Kit.AddFixed("Cargo"), new(0, floor + 0.02, -2 * _s), 1.9 * _wide, 1.55 * _h, 5.8 * _s);
        if (Near)
        {
            Kit.Box(ramp, new(0, floor + length * 0.5, z - 0.06), 1.5 * _wide, length * 0.7, 0.03, Material.Paint2);
            if (Fine) foreach (double q in BodyKit.Spread(0.06, 0.86, 6)) Kit.Box(ramp, new(0, floor + length * q, z + 0.058), 1.5 * _wide, 0.04, 0.02, Material.Mechanical);
            foreach (var (side, letter) in D.Payload == "none" ? Sides : [])
            {
                double x = side * 0.86 * _wide, middle = -2 * _s;
                string bench = Kit.AddNode(new($"Seat_Bench{letter}", Body, new(x, floor, middle)) { Part = "seat" });
                Kit.Box(bench, new(x, floor + 0.42, middle), 0.42, 0.08, 5.6 * _s, Material.Canvas);
                Kit.Box(bench, new(side * 1.1 * _wide, floor + 0.8, middle), 0.07, 0.5, 5.6 * _s, Material.Canvas);
                foreach (double foot in new[] { -4.4, -2, 0.4 }) Kit.Box(bench, new(x, floor + 0.2, foot * _s), 0.34, 0.4, 0.05, Material.Mechanical);
            }
        }
        double back = z + 0.06, front = 1.55 * _s;
        Kit.AddSpace(new(Body, new(0, floor, (back + front) / 2), 2 * _wide, 1.8 * _h, front - back));
    }

    // ---------------------------------------------------------------- engines

    /// <summary>A stub wing with an engine on its end that swivels. Air goes in at the top.</summary>
    private void DrawEngine(int side, string id, double z, bool hasLight)
    {
        double r = Math.Min(Math.Min(0.86 * _b, 0.86 * _h), 1.05) * (D.Thrusters == "two" ? 1.35 : 1), x = D.Width / 2 - r - 0.02, y = 2.72 * _h;
        Vec3[] Rib(double at, double chord, double thick) => [new(side * at, y + thick, z + chord * 0.6), new(side * at, y + thick, z - chord * 0.6), new(side * at, y - thick, z - chord * 0.6), new(side * at, y - thick, z + chord * 0.6)];
        Prism(Body, Rib(1.0 * _wide, 1.15 * _s, 0.2 * _h), Rib(x - r * 0.7, 0.62 * _s, 0.13 * _h), Material.Paint);

        Vec3 Up(double share) => new(side * x, y + share * r, z);
        string engine = Kit.AddNode(new($"Engine_{id}", Body, Up(0)) { Part = "engine", Joint = new(Vec3.Right, -0.4, 1.4), Cycle = [0, 0, 0.5, 1.25, 1.25, 0.5, -0.25, 0] });
        Kit.Tube(engine, [Up(-1.12), Up(-0.75), Up(-0.3), Up(0.55), Up(0.85), Up(0.93)], [r * 0.62, r * 0.8, r, r, r * 0.92, r * 0.8], Material.Paint, 20);
        Kit.Tube(engine, [Up(0.9), Up(0.935)], r * 0.76, Material.Underbody, 20);
        Kit.Tube(engine, [Up(-1.36), Up(-1.24), Up(-1.1)], [r * 0.54, r * 0.6, r * 0.6], Material.Mechanical, 18);
        Kit.Tube(engine, [Up(-1.37), Up(-1.3)], r * 0.44, Material.LightGlow, 16);
        if (Near) Kit.Tube(engine, [Up(-0.34), Up(-0.3), Up(-0.22), Up(-0.18)], [r * 1.0, r * 1.03, r * 1.03, r * 1.0], Material.Paint2, 20, caps: false);

        string fan = Kit.AddNode(new($"Fan_{id}", engine, Up(0.94)) { Part = "fan", Spin = Vec3.Up, Run = 11 });
        Kit.Tube(fan, [Up(0.92), Up(0.98), Up(1.06)], [r * 0.24, r * 0.2, r * 0.03], Material.Rim, 10);
        int blades = Fine ? 9 : 5;
        if (Near)
            for (int i = 0; i < blades; i++)
            {
                double a = (double)i / blades * Math.PI * 2, c = Math.Cos(a), s = Math.Sin(a);
                Kit.Box(fan, new(side * x + s * r * 0.47, y + r * 0.95, z + c * r * 0.47), r * 0.17, 0.02, r * 0.52, Material.Mechanical, frame: new(new(c * 0.85, 0.5, -s * 0.85), new(-c * 0.5, 0.85, s * 0.5), new(s, 0, c)));
            }
        if (hasLight) NavLight(side, new(side * (x + r * 0.98), y, z), engine);
        if (Detailed) DrawEngineFittings(side, engine, Up(0), r);
    }

    // ---------------------------------------------------------------- the rest

    /// <summary>A tail fin, legs with feet, lamps, small windows and what's bolted on.</summary>
    private void DrawSide(int side, char letter)
    {
        double top = D.Height - 4.38 * _h;
        (double Z, double Y)[] fin = [(-3.7 * _s, 3.1 * _h), (-5.0 * _s, 4.34 * _h + top), (-5.85 * _s, 4.34 * _h + top), (-5.45 * _s, 3.0 * _h)];
        Vec3[] Fin(double off) => [.. fin.Select(p => new Vec3(side * Maths.Lerp(0.85 * _wide, 1.35 * _wide, (p.Y - 3 * _h) / (1.4 * _h)) + off, p.Y, p.Z))];
        if (D.TailShape == "twin") Prism(Body, Fin(-0.05), Fin(0.05), Material.Paint);

        foreach (var (id, place) in new[] { ('F', 3.5), ('R', -4.0) })
        {
            double x = side * 1.18 * _wide, z = place * _s, y = 1.0 * _h, up = Maths.Fixed(0.5 * _h, 3);
            string leg = Kit.AddNode(new($"Leg_{id}{letter}", Body, new(x, y, z)) { Part = "gear", Joint = new(Vec3.Up, 0, Maths.Fixed(0.55 * _h, 3), true), Cycle = [0, 0, up, up, up, up, 0, 0] });
            Kit.Box(Body, new(x, 1.02 * _h, z), 0.5, 0.5 * _h, 0.9, Material.Paint2, 0.06);
            Kit.Tube(leg, [new(x, y, z), new(x, 0.1, z)], [0.1, 0.075], Material.Mechanical, 9);
            Kit.Box(leg, new(x, 0.06, z), 0.44, 0.12, 0.74, Material.Mechanical, 0.03);
        }
        Lamp($"Headlight_{letter}", Body, new(side * 0.45 * _wide, 1.2 * _h, 6.1 * _s), 0.1, 1);
        Lamp($"Taillight_{letter}", Body, new(side * 1.12 * _wide, 2.72 * _h, Tail * _s), 0.08, -1, Material.LightTail);
        if (!Near) return;
        foreach (double z in new[] { 1.2, 0.1, -1.0 })
        {
            double x = side * 1.455 * _wide;
            Kit.Box(Body, new(x, 2.0 * _h, z * _s), 0.13, 0.36 * _h, 0.5 * _s, Material.Trim, 0.04);
            Kit.Box(Body, new(x + side * 0.03, 2.0 * _h, z * _s), 0.09, 0.26 * _h, 0.4 * _s, Material.GlassDark);
        }
        Kit.Box(Body, new(side * 1.56 * _wide, 1.5 * _h, -0.4 * _s), 0.12, 0.3 * _h, 5.2 * _s, Material.Paint2, 0.04);
        Kit.Box(Body, new(side * 0.5 * _wide, 3.33 * _h, -1.4 * _s), 0.5, 0.18, 1.7 * _s, Material.Trim, 0.05);
        if (Fine) foreach (double q in BodyKit.Spread(-0.8, 0.8, 6)) Kit.Box(Body, new(side * 0.5 * _wide, 3.4 * _h, (-1.4 + q * 0.95) * _s), 0.44, 0.1, 0.08, Material.Paint2);
    }

    // ---------------------------------------------------------------- fittings

    /// <summary>A point given on a dropship of the usual size.</summary>
    private Vec3 On(double x, double y, double z) => new(x * _wide, y * _h, z * _s);

    /// <summary>Ribs round the casing, a bracket on the wing and a ram that swivels it.</summary>
    private void DrawEngineFittings(int side, string engine, Vec3 centre, double r)
    {
        for (int i = 0; i < 10; i++)
        {
            double a = (i + 0.5) / 10 * Math.PI * 2, c = Math.Cos(a), s = Math.Sin(a);
            Kit.Box(engine, centre + new Vec3(s * r * 1.0, r * 0.18, c * r * 1.0), 0.1, r * 0.55, 0.05, Material.Paint2, frame: new(new(c, 0, -s), Vec3.Up, new(s, 0, c)));
        }
        Kit.Box(engine, centre + new Vec3(-side * r * 1.02, 0, 0), 0.16, r * 0.6, r * 0.8, Material.Mechanical, 0.04);
        Vec3 wing = centre + new Vec3(-side * r * 1.7, 0.2 * _h, 0);
        Kit.Tube(Body, [wing + new Vec3(0, 0, 0.3), wing + new Vec3(side * r * 0.5, -0.05, 0.3)], 0.07, Material.Mechanical, 8);
        Kit.Tube(Body, [wing + new Vec3(side * r * 0.4, -0.04, 0.3), wing + new Vec3(side * r * 0.75, -0.08, 0.3)], 0.045, Material.Chrome, 8);
        foreach (double turn in new[] { 0.6, 2.17 })
        {
            Vec3 way = new(Math.Cos(turn) * r * 0.88, r * 0.9, Math.Sin(turn) * r * 0.88);
            Kit.Tube(engine, [centre + way, centre + way with { X = -way.X, Z = -way.Z }], 0.035, Material.Mechanical, 5);
        }
    }

    /// <summary>One fin in the middle instead of two.</summary>
    private void DrawTallFin()
    {
        Vec3[] Fin(double off, double lift) => [On(0, 3.2, -2.6) + new Vec3(off, 0, 0), On(0, 5.0, -4.9) + new Vec3(off * 0.5, 0, 0), On(0, 5.0, -5.9) + new Vec3(off * 0.5, 0, 0), On(0, 2.95 + lift, -5.55) + new Vec3(off, 0, 0)];
        Prism(Body, Fin(-0.08, 0), Fin(0.08, 0), Material.Paint);
        if (Near) Kit.Box(Body, On(0, 4.9, -5.45), 0.2, 0.14, 1.1 * _s, Material.Paint2, 0.04);
    }

    /// <summary>A pod with rockets under a pylon, on the flank behind the front engine.</summary>
    private void DrawRockets(int side)
    {
        Kit.Strut(Body, On(side * 1.5, 1.7, 0.9), On(side * 1.95, 1.35, 0.9), 0.14, 0.5 * _s, Material.Paint2);
        RocketPod(Body, On(side * 2.1, 1.1, 0.9), 0.52 * _h);
    }

    /// <summary>A spine with pipes, a hatch, aerials and a beacon.</summary>
    private void DrawRoof()
    {
        Kit.Box(Body, On(0, 3.4, -2.2), 0.3, 0.22 * _h, 3.9 * _s, Material.Paint2, 0.05);
        BothTubes(Body, [On(0.86, 3.32, 1.5), On(0.88, 3.36, 0.9), On(0.88, 3.36, -3.6), On(0.84, 3.24, -4.4)], 0.045, Material.Mechanical, 7);
        foreach (double z in new[] { 0.5, -1.2, -2.9 }) foreach (int side in CarBuild.BothSides) Kit.Box(Body, On(side * 0.88, 3.33, z), 0.16, 0.12, 0.12, Material.Trim);
        Kit.Tube(Body, [On(0.45, 3.28, 0.3), On(0.45, 3.42, 0.3)], [0.17, 0.12], Material.Mechanical, 12);
        Kit.Tube(Body, [On(-0.45, 3.26, 0.5), On(-0.48, 4.1, 0.2)], [0.02, 0.008], Material.Trim, 5);
        Kit.Tube(Body, [On(0, 3.5, -3.9), On(0, 3.62, -3.9)], [0.09, 0.06], Material.LightTail, 10);
        foreach (double z in new[] { 3.0, -3.2 }) Kit.Box(Body, On(0, 0.77, z), 1.1 * _wide, 0.06, 1.3 * _s, Material.Trim, 0.02); // plates on the belly
        Kit.Tube(Body, [On(0, 0.82, 1.2), On(0, 0.72, 1.2)], [0.18, 0.15], Material.LightHead, 14);
    }

    /// <summary>What's on one flank: a door, armour, small jets to steer by in space, boosters and a probe.</summary>
    private void DrawPlating(int side)
    {
        // the door, with its frame, window, handle and rail
        Kit.Box(Body, On(side * 1.545, 1.86, -2.05), 0.1, 1.24 * _h, 1.12 * _s, Material.Trim, 0.05);
        Kit.Box(Body, On(side * 1.58, 1.86, -2.05), 0.1, 1.14 * _h, 1.0 * _s, Material.Paint, 0.05);
        Kit.Box(Body, On(side * 1.61, 2.12, -2.05), 0.08, 0.3 * _h, 0.42 * _s, Material.GlassDark, 0.03);
        Kit.Box(Body, On(side * 1.625, 1.72, -1.72), 0.08, 0.06, 0.22, Material.Mechanical);
        Kit.Tube(Body, [On(side * 1.6, 2.5, -1.45), On(side * 1.6, 2.5, -3.0)], 0.03, Material.Mechanical, 6);

        foreach (double z in new[] { 3.1, 2.3 }) Kit.Box(Body, On(side * 1.545, 1.86, z), 0.12, 0.74 * _h, 0.68 * _s, Material.Paint2, 0.04);
        Kit.Box(Body, On(side * 1.545, 1.78, -3.45), 0.12, 0.66 * _h, 1.3 * _s, Material.Paint2, 0.04);
        if (Fine)
            foreach (var (z, y) in new[] { (3.3, 2.12), (2.9, 2.12), (3.3, 1.6), (2.9, 1.6), (2.5, 2.12), (2.1, 2.12), (2.5, 1.6), (2.1, 1.6), (-2.95, 1.98), (-3.95, 1.98), (-2.95, 1.58), (-3.95, 1.58) })
                Kit.Tube(Body, [On(side * 1.6, y, z), On(side * 1.6, y, z) + new Vec3(side * 0.03, 0, 0)], 0.03, Material.Mechanical, 6);

        Kit.Box(Body, On(side * 1.12, 1.62, 5.0), 0.2, 0.3 * _h, 0.42, Material.Trim, 0.04);
        foreach (double z in new[] { -0.12, 0.12 }) Kit.Tube(Body, [On(side * 1.2, 1.62, 5.0) + new Vec3(0, 0, z), On(side * 1.2, 1.62, 5.0) + new Vec3(side * 0.09, 0, z)], [0.04, 0.07], Material.Mechanical, 8);
        Kit.Tube(Body, [On(side * 0.9, 1.72, 5.6), On(side * 1.0, 1.72, 5.8), On(side * 1.0, 1.72, 6.45)], [0.035, 0.03, 0.012], Material.Chrome, 6);

        Kit.Tube(Body, [On(side * 1.2, 3.02, -3.9), On(side * 1.2, 3.02, -4.2), On(side * 1.2, 3.02, -5.3)], [0.1, 0.2, 0.2], Material.Paint, 14);
        Nozzle(Body, On(side * 1.2, 3.02, -5.3), 0.2, 0.42 * _s);
        Kit.Tube(Body, [On(side * 1.64, 1.5, 2.1), On(side * 1.64, 1.5, -2.9)], 0.02, Material.LightGlow, 5);
    }

    private void DrawChinGun()
    {
        double z = 4.6 * _s, y = 0.86 * _h;
        string turret = Kit.AddNode(new("Turret", Body, new(0, y, z)) { Part = "turret", Joint = new(Vec3.Up, -1.6, 1.6), Cycle = [0, 0.6, 0.6, 0, -0.6, -0.6, 0, 0] });
        Kit.Tube(turret, [new(0, y + 0.1, z), new(0, y - 0.08, z), new(0, y - 0.24, z), new(0, y - 0.32, z)], [0.34, 0.34, 0.25, 0.1], Material.Mechanical, 14);
        foreach (double x in new[] { -0.09, 0.09 }) Kit.Tube(turret, [new(x, y - 0.15, z + 0.1), new(x, y - 0.15, z + 1.0)], 0.035, Material.Trim, 7);
    }
}
