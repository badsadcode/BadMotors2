namespace BadMotors.Core;

/// <summary>A hover car: a wedge for two under a canopy, with four emitters where the wheels would be.</summary>
internal sealed class HoverCar(BodyKit kit) : SciFiKit(kit)
{
    /// <summary>The sections between which the cockpit is open.</summary>
    private const int CockpitFront = 2, CockpitBack = 5;

    private double _end;
    private HalfSection[] _body = [];

    public Drawn Draw()
    {
        _end = D.Length / 2;
        DrawBody();
        DrawCockpit();
        DrawCanopy();
        DrawEmitters();
        foreach (int side in CarBuild.BothSides) DrawTail(side);
        DrawLights();
        return new(new("cushion", Maths.Round(9.6 * D.Length * D.Width) * 10) { Gauge = Maths.Fixed(Half * 1.4, 3), Float = 0.38 });
    }

    private void DrawBody()
    {
        double e = _end, w = Half;
        HalfSection Section(double z, double xBelly, double belly, double xWaist, double waist, double xShoulder, double shoulder, double xSill, double sill, double top) => new(z * e, new Vec3[]
        {
            new(0, belly, z * e), new(xBelly * w, belly, z * e), new(xWaist * w, waist, z * e + (z > 0.9 ? -0.05 * e : 0)),
            new(xShoulder * w, shoulder, z * e + (z > 0.9 ? -0.04 * e : 0)), new(xSill * w, sill, z * e), new(0, top, z * e),
        });
        _body =
        [
            Section(1, 0.42, 0.29, 0.66, 0.39, 0.62, 0.44, 0.34, 0.455, 0.46),
            Section(0.8, 0.8, 0.15, 0.92, 0.4, 0.86, 0.52, 0.42, 0.55, 0.56),
            Section(0.44, 0.88, 0.1, 0.96, 0.4, 0.9, 0.62, 0.5, 0.675, 0.68),
            Section(0.2, 0.8, 0.1, 0.9, 0.42, 0.88, 0.67, 0.53, 0.71, 0.71),
            Section(-0.06, 0.8, 0.1, 0.9, 0.43, 0.9, 0.7, 0.54, 0.735, 0.735),
            Section(-0.3, 0.88, 0.1, 0.98, 0.45, 0.95, 0.73, 0.5, 0.76, 0.76),
            Section(-0.68, 0.88, 0.12, 1, 0.48, 0.96, 0.74, 0.42, 0.78, 0.78),
            Section(-0.95, 0.7, 0.3, 0.9, 0.5, 0.86, 0.68, 0.36, 0.72, 0.72),
        ];
        Skin(Body, _body, (i, j) => j == 4 && i is >= CockpitFront and < CockpitBack ? null : j == 0 ? Material.Underbody : j == 1 ? Material.Paint2 : Material.Paint, Material.Trim, Material.Trim);
    }

    /// <summary>The cockpit: walls from the edge of the opening down to a floor, two seats, a glowing panel and a yoke.</summary>
    private void DrawCockpit()
    {
        const double floor = 0.22;
        double e = _end, w = Half;
        Vec3[] edge = [.. _body[CockpitFront..(CockpitBack + 1)].Select(s => new Vec3(s.Points[4].X, s.Points[4].Y, s.Z))];
        Vec3 Ridge(int i) => new(0, _body[i].Points[5].Y, _body[i].Z);
        Vec3[] loop = [.. edge, Ridge(CockpitBack), .. edge.Reverse().Select(p => p.OnSide(-1)), Ridge(CockpitFront)];
        var mesh = Kit.Car.Mesh;
        int[] top = [.. loop.Select(mesh.Loose)], foot = [.. loop.Select(p => mesh.Loose(p with { Y = floor }))];
        var faces = new List<Face>();
        Vec3 inside = new(0, 0.55, 0.07 * e);
        void Put(params int[] corners)
        {
            if (Kit.Car.AddFacing(corners, Material.Interior, inside - corners.Aggregate(Vec3.Zero, (q, v) => q + mesh.Points[v]) * (1.0 / corners.Length)) is { } f) faces.Add(f);
        }
        for (int i = 0; i < top.Length; i++)
        {
            int j = (i + 1) % top.Length;
            Put(top[i], top[j], foot[j], foot[i]);
        }
        Put(foot);
        Kit.Claim(faces, Body);

        Frame leaning = new(Vec3.Right, new(0, Math.Cos(0.5), -Math.Sin(0.5)), new(0, Math.Sin(0.5), Math.Cos(0.5)));
        foreach (int side in CarBuild.BothSides)
        {
            double x = side * w * 0.27, z = -0.12 * e;
            string seat = Kit.AddNode(new(side > 0 ? "Seat_Driver" : "Seat_Passenger", Body, new(x, floor, z)) { Part = "seat" });
            Kit.Box(seat, new(x, 0.33, z + 0.12), w * 0.44, 0.2, 0.52, Material.Seat, 0.04);
            Kit.Box(seat, new(x, 0.58, z - 0.24), w * 0.42, 0.52, 0.1, Material.Seat, 0.05, leaning);
            Kit.Box(seat, new(x, 0.83, z - 0.39), w * 0.24, 0.12, 0.07, Material.Seat, 0.03, leaning);
        }
        double zd = 0.32 * e, xd = w * 0.27;
        Kit.Box(Body, new(0, 0.62, zd), w * 0.98, 0.1, 0.22, Material.Plastic, 0.03);
        if (!Near) return;
        Kit.Box(Body, new(xd, 0.68, zd - 0.12), w * 0.36, 0.09, 0.015, Material.LightGlow);
        Kit.Tube(Body, [new(xd - 0.15, 0.7, zd - 0.24), new(xd - 0.13, 0.6, zd - 0.22), new(xd + 0.13, 0.6, zd - 0.22), new(xd + 0.15, 0.7, zd - 0.24)], 0.016, Material.Trim, 5);
        Kit.Box(Body, new(0, 0.46, 0), 0.12, 0.3, 0.6, Material.Plastic, 0.03);
    }

    /// <summary>A section of the bubble that sits on the sills, `height` from 0 to 1.</summary>
    private HalfSection Arch(double z, int section, double height)
    {
        HalfSection a = _body[section], b = section + 1 < _body.Length ? _body[section + 1] : a;
        double apart = b.Z - a.Z, t = Maths.Clamp((z - a.Z) / (apart != 0 ? apart : 1), 0, 1), r = height * (D.Height - 0.76);
        double x = Maths.Lerp(a.Points[4].X, b.Points[4].X, t), y = Maths.Lerp(a.Points[4].Y, b.Points[4].Y, t);
        return new(z, (0, y - 0.004), (x, y - 0.004), (x * 0.97, y + 0.012 + r * 0.42), (x * 0.72, y + 0.014 + r * 0.86), (x * 0.3, y + 0.016 + r), (0, y + 0.016 + r));
    }

    /// <summary>The canopy: one pane from sill to sill, hinged at the back. Behind it a spine runs down to the tail.</summary>
    private void DrawCanopy()
    {
        double back = _body[CockpitBack].Z;
        string canopy = Kit.AddNode(new("Canopy", Body, new(0, 0.77, back + 0.04)) { Part = "hatch", Hinge = new(Vec3.Right, -0.85) });
        HalfSection[] glass = [Arch(_body[2].Z - 0.01, 2, 0.02), Arch(Maths.Lerp(_body[2].Z, _body[3].Z, 0.5), 2, 0.46), Arch(_body[3].Z, 3, 0.76), Arch(_body[4].Z, 4, 0.99), Arch(back + 0.02, 4, 0.98)];
        Skin(canopy, glass, (_, j) => j > 0 ? Material.Glass : null, null, null, 60);
        if (Near) BothTubes(canopy, glass.Select(s => new Vec3(s.Points[1].X, s.Points[1].Y + 0.012, s.Z)), 0.014, Material.Trim);
        Skin(Body, [Arch(back + 0.015, 4, 0.985), Arch(Maths.Lerp(back, _body[6].Z, 0.5), 5, 0.8), Arch(_body[6].Z, 6, 0.45), Arch(_body[7].Z + 0.06, 6, 0.06)],
            (i, j) => j == 0 ? Material.Underbody : j == 1 && i < 2 ? Material.Trim : Material.Paint, crease: 35);
    }

    /// <summary>Glowing emitters that point down, under short pods.</summary>
    private void DrawEmitters()
    {
        const double top = 0.17;
        int segments = Kit.Car.ByDetail(8, 12, 20);
        foreach (var (side, letter) in Sides)
            foreach (var (place, id, wide, r) in new[] { (0.58, 'F', 0.6, 0.31), (-0.6, 'R', 0.62, 0.35) })
            {
                double x = side * Half * wide, z = place * _end;
                Vec3 Up(double y) => new(x, y, z);
                string pad = Kit.AddNode(new($"Pad_{id}{letter}", Body, Up(0.12)) { Part = "pad", Joint = new(Vec3.Right, -0.3, 0.3), Cycle = [0, 0.22, 0.22, 0, 0, -0.18, -0.18, 0] });
                Kit.Tube(pad, [Up(0.012), Up(0.05), Up(top)], [r * 0.94, r, r * 0.82], Material.Trim, segments);
                Kit.Tube(pad, [Up(0), Up(0.02)], r * 0.8, Material.LightGlow, segments);
                if (Near) Kit.Tube(pad, [Up(0.075), Up(0.1)], r * 0.985, Material.LightGlow, segments);
            }
    }

    /// <summary>A fin, a thruster, an air intake and a line of light.</summary>
    private void DrawTail(int side)
    {
        double e = _end, w = Half, foot = 0.7, tip = D.Height - 0.1;
        Vec3[] Fin(double off) => [.. new[] { (-0.58, foot), (-0.8, tip), (-0.98, tip), (-0.9, foot - 0.06) }.Select(p => new Vec3(side * (Maths.Lerp(w * 0.84, w * 0.96, (p.Item2 - foot) / (tip - foot)) + off), p.Item2, p.Item1 * e))];
        Prism(Body, Fin(-0.018), Fin(0.018), Material.Paint);

        double z = -0.95 * e;
        Vec3 Jet(double dz) => new(side * w * 0.44, 0.52, z + dz);
        Kit.Tube(Body, [Jet(0.12), Jet(-0.02), Jet(-0.05 * e + 0.001)], [0.15, 0.15, 0.125], Material.Mechanical, 16);
        Kit.Tube(Body, [Jet(-0.03), Jet(-0.05 * e - 0.002)], 0.1, Material.LightGlow, 14);
        if (!Near) return;
        Kit.Box(Body, new(side * w * 0.955, 0.56, -0.44 * e), 0.05, 0.16, 0.3 * e, Material.Trim);
        if (Fine) foreach (int q in new[] { -1, 0, 1 }) Kit.Box(Body, new(side * w * 0.975, 0.56 + q * 0.045, -0.44 * e), 0.045, 0.014, 0.28 * e, Material.Paint2);
        Kit.Tube(Body, [new(side * w * 0.915, 0.43, 0.32 * e), new(side * w * 0.905, 0.435, -0.18 * e)], 0.02, Material.LightGlow, 5);
    }

    private void DrawLights()
    {
        double e = _end, w = Half;
        void Strip(string name, string light, Material material, params Vec3[] points)
        {
            foreach (var (side, letter) in Sides) Kit.Tube(Kit.AddNode(new($"{name}_{letter}", Body, points[0].OnSide(side)) { Light = light }), [.. points.Select(p => p.OnSide(side))], 0.02, material, 6);
        }
        Strip("Headlight", "head", Material.LightHead, new(0.36 * w, 0.42, 0.985 * e), new(0.64 * w, 0.42, 0.945 * e), new(0.87 * w, 0.46, 0.8 * e));
        Strip("Taillight", "tail", Material.LightTail, new(0.36 * w, 0.69, -0.955 * e), new(0.8 * w, 0.655, -0.955 * e), new(0.9 * w, 0.58, -0.93 * e));
        if (!Fine) return;
        Kit.Box(Body, new(0, 0.37, 0.995 * e - 0.02), 0.5 * w, 0.03, 0.03, Material.Paint2);
        BothTubes(Body, [new(w * 0.48, 0.688, 0.36 * e), new(w * 0.76, 0.605, 0.62 * e)], 0.008, Material.Trim, 4);
    }
}
