namespace BadMotors.Core;

/// <summary>A small open hovercraft: two seats in a tub, one engine, one fan in its duct, three rudders.</summary>
internal sealed class SmallHovercraft(BodyKit kit) : HoverKit(kit)
{
    /// <summary>Height of the skirt.</summary>
    private const double Skirts = 0.34;
    private const double CockpitFloor = Skirts + 0.09;

    private double _w, _end, _cockpitFront, _cockpitBack;
    private Outline _hull = null!, _cockpit = null!;
    /// <summary>The fan: its middle and radius, and the length of its duct.</summary>
    private Vec3 _fan;
    private double _radius;
    private const double DuctLength = 0.42;

    public Drawn Draw()
    {
        double bulge = Math.Min(0.2, D.Width * 0.09);
        (_w, _end) = (Half - bulge, D.Length / 2 - bulge);
        (_cockpitFront, _cockpitBack) = (0.21 * _end, -0.36 * _end);
        _hull = new(_w, -_end, _end, (_w, Math.Min(1.35, _end * 0.68)), (0.36, 0.3));
        _cockpit = new(_w * 0.68, _cockpitBack, _cockpitFront, (_w * 0.5, 0.32), (0.14, 0.14));
        Skirt(_hull, Skirts, bulge, 0.27);
        DrawHull();
        DrawCockpit();
        DrawWindshield();
        DrawFan();
        DrawEngine();
        DrawFittings();
        return Hovering(Maths.Round(46 * D.Length * D.Width / 10) * 10, 2 * _w);
    }

    /// <summary>Hull and cockpit in one skin: rubbing strip, side, sloping deck, coaming, down to the floor.</summary>
    private void DrawHull()
    {
        var spots = Outline.Bends(Kit.Car.ByDetail(4, 7, 12), Kit.Car.ByDetail(1, 2, 3));
        double Coaming(double x, double z) => 0.8 - 0.1 * Maths.Clamp((_cockpitFront - z) / (_cockpitFront - _cockpitBack), 0, 1);
        Vec3[] Side(double off, double up) => _hull.Ring(spots, off, Skirts + up);
        Vec3[] Edge(double off, double down) => _cockpit.Ring(spots, _ => off, (x, z) => Coaming(x, z) - down);
        (Vec3[] Loop, Material Material)[] rows =
        [
            (Side(-0.12, -0.1), Material.Paint2), (Side(0, -0.02), Material.Trim), (Side(0.045, 0.02), Material.Trim), (Side(0.045, 0.09), Material.Trim),
            (Side(0, 0.12), Material.Paint), (Side(-0.04, 0.2), Material.Paint), (Side(-0.12, 0.255), Material.Paint),
            (Edge(0.05, 0.05), Material.Trim), (Edge(0.025, 0), Material.Trim), (Edge(-0.015, 0), Material.Interior), (_cockpit.Ring(spots, -0.04, CockpitFloor), Material.Paint),
        ];
        var kept = rows.Where((_, i) => Near || i is not (2 or 4 or 6 or 8)).ToArray();
        Hull([.. kept.Select(r => r.Loop)], i => kept[i].Material, Material.Underbody, Material.Plastic, 32);
    }

    /// <summary>Two seats, the dashboard and the wheel.</summary>
    private void DrawCockpit()
    {
        double w = _cockpit.Half, x = w * 0.46, z = _cockpitBack + 0.36, y = CockpitFloor;
        foreach (int side in CarBuild.BothSides)
        {
            string seat = Kit.AddNode(new(side > 0 ? "Seat_Driver" : "Seat_Passenger", Body, new(side * x, y, z)) { Part = "seat" });
            Kit.Box(seat, new(side * x, y + 0.1, z), w * 0.8 * 0.9, 0.2, 0.4, Material.Plastic);
            Kit.Box(seat, new(side * x, y + 0.24, z + 0.02), w * 0.8, 0.1, 0.46, Material.Seat, 0.04);
            Kit.Box(seat, new(side * x, y + 0.52, z - 0.21), w * 0.8, 0.52, 0.1, Material.Seat, 0.05);
        }
        double zd = _cockpitFront - 0.1;
        Kit.Box(Body, new(0, 0.73, zd), w * 1.5, 0.2, 0.2, Material.Plastic, 0.04);
        if (Near)
        {
            Kit.Tube(Body, [new(x, 0.68, zd - 0.02), new(x, 0.83, zd - 0.24)], 0.02, Material.Mechanical, 6);
            SteeringWheel(Body, new(x, 0.84, zd - 0.25), 0.15, 0.7);
        }
        if (Fine) foreach (double o in new[] { -0.07, 0.05, 0.17 }) Kit.Tube(Body, [new(x + o - 0.05, 0.775, zd - 0.09), new(x + o - 0.05, 0.777, zd - 0.106)], 0.042, Material.GlassDark, 10);
    }

    private void DrawWindshield()
    {
        double w = _cockpit.Half * 0.98, z = _cockpitFront;
        string shield = Kit.AddNode(new("Windshield", Body, new(0, 0.78, z)) { Part = "glass" });
        Vec3[] foot = [.. new[] { (w, z - 0.4), (w * 0.8, z - 0.02), (w * 0.3, z + 0.09), (-w * 0.3, z + 0.09), (-w * 0.8, z - 0.02), (-w, z - 0.4) }.Select(p => new Vec3(p.Item1, 0.79, p.Item2))];
        Vec3[] top = [.. foot.Select((p, i) => new Vec3(p.X * 0.9, i % 5 != 0 ? 1.12 : 0.98, p.Z - 0.2))];
        for (int i = 0; i < 5; i++) Pane(shield, [foot[i], foot[i + 1], top[i + 1], top[i]], 0.012, Material.Glass);
        if (Near) Kit.Tube(shield, top, 0.014, Material.Trim, 5);
    }

    // ---------------------------------------------------------------- machinery

    /// <summary>The fan is as large as the height leaves room for.</summary>
    private void DrawFan()
    {
        const double low = 0.7, wall = 0.07;
        double height = Math.Max(D.Height, 1.5), r = _radius = Math.Min((height - low) / 2 - wall, _w * 0.86);
        double y = height - r - wall, z = -_end + 0.62;
        _fan = new(0, y, z);
        Vec3 Round(double angle, double radius, double at) => new(Math.Sin(angle) * radius, y + Math.Cos(angle) * radius, at);
        Duct(_fan, r, DuctLength, wall, Material.Paint2);
        Kit.Box(Body, new(0, (0.5 + y - r) / 2 - 0.005, z), r * 1.1, y - r - 0.5 + 0.05, DuctLength * 0.7, Material.Paint, 0.03);
        foreach (int side in CarBuild.BothSides) Kit.Tube(Body, [new(side * r * 0.72, y - r * 0.8, z + 0.05), new(side * _w * 0.8, 0.56, z + 0.14)], 0.028, Material.Mechanical, 6);

        new Airscrew(r * 0.965, Near ? 5 : 4, 0.09, 0.16, 0.15) { Spinner = Material.Mechanical, Run = 13, Lean = !Fine }.Draw(Kit, "Propeller", new(0, y, z + 0.02));
        Kit.Tube(Body, [new(0, y, z - 0.07), new(0, y, z - DuctLength * 0.46)], 0.075, Material.Mechanical, 10);
        if (Near)
        {
            double back = z - DuctLength * 0.38;
            for (int i = 0; i < 3; i++) Kit.Tube(Body, [new(0, y, back), Round(i * Math.PI * 2 / 3, r * 1.02, back)], 0.018, Material.Mechanical, 5);
            DrawGuard(z + DuctLength / 2 + 0.03, Round);
        }

        double behind = z - DuctLength / 2;
        Rudders("_", new(0, y, behind - 0.1), r, [-0.55, 0, 0.55], 0.3);
        foreach (int way in CarBuild.BothSides) Kit.Box(Body, new(0, y + way * r * 0.99, behind - 0.09), r * 1.35, 0.03, 0.05, Material.Mechanical);
    }

    /// <summary>Wire in front of the fan, to keep fingers out of it.</summary>
    private void DrawGuard(double z, Func<double, double, double, Vec3> round)
    {
        int steps = Fine ? 20 : 12, spokes = Fine ? 12 : 6;
        foreach (double share in Fine ? new[] { 0.3, 0.55, 0.8, 1.03 } : [1.0])
            Kit.Tube(Body, [.. Enumerable.Range(0, steps + 1).Select(i => round((double)i / steps * Math.PI * 2, _radius * share, z))], 0.007, Material.Mechanical, 3, caps: false);
        for (int i = 0; i < spokes; i++)
        {
            double a = (double)i / spokes * Math.PI * 2;
            Kit.Tube(Body, [round(a, _radius * 0.08, z), round(a, _radius * 1.03, z)], 0.007, Material.Mechanical, 3, caps: false);
        }
    }

    /// <summary>The engine sits between the seats and the fan.</summary>
    private void DrawEngine()
    {
        const double y = 0.62;
        double z = Maths.Lerp(_cockpitBack, _fan.Z + DuctLength / 2, 0.42);
        Kit.Box(Body, new(0, y + 0.13, z), 0.42, 0.34, 0.36, Material.Mechanical, 0.04);
        if (!Near) return;
        foreach (int side in CarBuild.BothSides)
        {
            Kit.Box(Body, new(side * 0.27, y + 0.17, z), 0.18, 0.18, 0.26, Material.Mechanical, 0.03);
            if (Fine) foreach (double q in new[] { 0.03, 0.09, 0.15, 0.21 }) Kit.Box(Body, new(side * 0.28, y + 0.05 + q, z), 0.24, 0.014, 0.3, Material.Trim);
            Kit.Tube(Body, [new(side * 0.3, y + 0.1, z), new(side * 0.42, y + 0.08, z - 0.02), new(side * 0.46, y + 0.1, z - 0.24), new(side * 0.46, y + 0.13, z - 0.42)], [0.03, 0.035, 0.05, 0.05], Material.Mechanical);
        }
        Kit.Tube(Body, [new(0, y + 0.28, z), new(0, y + 0.38, z)], 0.11, Material.Trim, 12);
    }

    /// <summary>Lamps, a cleat, grab rails, and a paddle for the day it all goes wrong.</summary>
    private void DrawFittings()
    {
        Vec3 OnNose(double t)
        {
            var (x, z) = _hull.At(-0.04, 1, t);
            return new(x, Skirts + 0.22, z);
        }
        foreach (var (side, letter) in Sides)
        {
            Vec3 lamp = OnNose(0.34), nav = OnNose(0.72);
            Lamp($"Headlight_{letter}", Body, new(side * lamp.X, lamp.Y + 0.03, lamp.Z - 0.08), 0.065, 1);
            Lamp($"Taillight_{letter}", Body, new(side * _w * 0.62, Skirts + 0.17, -_end + 0.03), 0.045, -1, Material.LightTail);
            if (!Near) continue;
            NavLight(side, new(side * nav.X, nav.Y + 0.05, nav.Z - 0.02), Body);
            double x = side * _w * 0.87, y = Skirts + 0.27;
            Kit.Tube(Body, [new(x, y, _cockpitFront - 0.35), new(x, y + 0.1, _cockpitFront - 0.41), new(x, y + 0.1, _cockpitBack + 0.16), new(x, y, _cockpitBack + 0.1)], 0.014, Material.Mechanical, 6);
        }
        if (!Near) return;
        Kit.Box(Body, new(0, Skirts + 0.29, _end - 0.24), 0.05, 0.08, 0.16, Material.Mechanical);
        Kit.Tube(Body, [new(0, Skirts + 0.33, _end - 0.31), new(0, Skirts + 0.33, _end - 0.17)], 0.02, Material.Mechanical, 6);
        if (!Fine) return;
        double xp = -_w * 0.76;
        Kit.Tube(Body, [new(xp, 0.73, _cockpitBack + 0.15), new(xp, 0.73, _cockpitFront - 0.28)], 0.013, Material.WoodPale, 6);
        Kit.Box(Body, new(xp, 0.73, _cockpitFront - 0.18), 0.11, 0.02, 0.26, Material.WoodPale, 0.008);
    }
}
