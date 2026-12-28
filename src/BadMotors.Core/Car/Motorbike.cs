namespace BadMotors.Core;

/// <summary>A motorbike, with or without a sidecar. z = 0 is between the axles and the rider sits at x = 0.</summary>
internal sealed class Motorbike : MachineKit
{
    /// <summary>Width of a tyre, and how far the fork leans.</summary>
    private const double Tyre = 0.1, Rake = 0.47;

    /// <summary>The front axle; the rear one is as far behind.</summary>
    private readonly double _axle;
    /// <summary>Height of the handlebar's foot, of the seat and of the frame.</summary>
    private readonly double _top, _seat, _low;
    /// <summary>Where the fork turns, and its length up to there.</summary>
    private readonly Side _head;
    private readonly double _fork;
    /// <summary>Half the width of the handlebar.</summary>
    private readonly double _halfBar;

    public Motorbike(BodyKit kit) : base(kit)
    {
        _axle = D.Wheelbase / 2;
        _top = Math.Max(D.Height, Radius + 0.66) - 0.17;
        _head = new(_axle - Math.Tan(Rake) * (_top - 0.06 - Radius), _top - 0.06);
        _fork = (_top - 0.06 - Radius) / Math.Cos(Rake);
        _seat = Radius + 0.45;
        _low = Radius * 0.62;
        _halfBar = Math.Min(Half, 0.5) * 0.92;
    }

    public Drawn Draw()
    {
        DrawFront();
        DrawFrame();
        DrawTankAndSeat();
        DrawEngine();
        DrawBack();
        if (D.Sidecar) DrawSidecar();
        double mass = Maths.Round((D.Sidecar ? 330 : 175) * (D.Wheelbase / 1.4));
        return new(new("road", mass) { Wheelbase = D.Wheelbase });
    }

    private void Bar(string part, double radius, Material material, int segments, params Vec3[] points) => Kit.Tube(part, points, radius, material, segments);

    private void SpokedWheel(string name, string parent, Vec3 at, double radius, double width, int axle = 0, double steer = 0)
    {
        double w = width / 2, r = radius * 0.74, tyre = Maths.Lerp(r, radius, 0.55);
        int segments = Kit.Car.ByDetail(10, 16, 26);
        string part = Kit.AddNode(new(name, parent, at) { Part = "wheel", Wheel = new(Maths.Fixed(radius, 3), Maths.Fixed(width, 3), at.X > 0 ? 1 : -1, axle, steer) });
        (double, double)[] profile = Near
            ? [(w * 0.7, r), (w, tyre), (w * 0.62, radius - 0.012), (0, radius), (-w * 0.62, radius - 0.012), (-w, tyre), (-w * 0.7, r), (w * 0.7, r)]
            : [(w * 0.8, r), (w * 0.8, radius), (-w * 0.8, radius), (-w * 0.8, r), (w * 0.8, r)];
        var rubber = Kit.Car.Mesh.Lathe(at, profile, segments, _ => Material.Rubber, 45);
        rubber.ForEach(f => f.Flip());
        Kit.Claim(rubber, part);
        Hoop(part, at, r + 0.004, r - 0.022, w * 0.62, Material.Chrome, segments);
        Kit.Tube(part, [at with { X = at.X - w * 1.05 }, at with { X = at.X + w * 1.05 }], 0.035, Material.Chrome, 8);
        Kit.Tube(part, [at with { X = at.X - w * 0.55 }, at with { X = at.X + w * 0.55 }], radius * 0.27, Material.Mechanical, 14); // brake drum
        if (!Near)
        {
            Hoop(part, at, r, radius * 0.2, 0.004, Material.Mechanical, segments);
            return;
        }
        int n = Fine ? 24 : 10;
        for (int i = 0; i < n; i++)
        {
            double a = (double)i / n * Math.PI * 2, b = a + (i % 2 != 0 ? 0.28 : -0.28);
            int side = i % 4 < 2 ? 1 : -1;
            Vec3 Spoke(double x, double angle, double q) => at + new Vec3(side * x, Math.Cos(angle) * q, Math.Sin(angle) * q);
            Kit.Strut(part, Spoke(w * 0.4, b, radius * 0.26), Spoke(w * 0.12, a, r - 0.014), 0.006, 0.006, Material.Chrome, Vec3.Right);
        }
    }

    /// <summary>A strip round the wheel, between two angles measured from the top towards the front.</summary>
    private void Mudguard(string part, Side hub, double radius, double from, double to, double halfWidth, double x = 0)
    {
        int n = Kit.Car.ByDetail(4, 4, 12);
        var made = Kit.Beam(part, [.. Enumerable.Range(0, n + 1).Select(i =>
        {
            double a = Maths.Lerp(from, to, (double)i / n);
            Side At(double r) => new(hub.Z + Math.Sin(a) * r, hub.Y + Math.Cos(a) * r);
            return new BeamStation(At(radius + 0.012), At(radius), halfWidth);
        })], Material.Paint, x);
        Kit.Car.Mesh.Shade(made, 40);
    }

    // ---------------------------------------------------------------- the front end, which turns about its own slanted axis

    private void DrawFront()
    {
        var axis = new Vec3(0, Maths.Fixed(Math.Cos(Rake), 4), -Maths.Fixed(Math.Sin(Rake), 4));
        string fork = Kit.AddNode(new("Fork", Body, _head.At(0)) { Part = "fork", Joint = new(axis, -0.6, 0.6), Cycle = [0, 0.45, 0.45, -0.45, -0.45] });
        Vec3 Along(double s, double x = 0) => new(x, Radius + Math.Cos(Rake) * s, _axle - Math.Sin(Rake) * s);

        SpokedWheel("Wheel_F", fork, new(0, Radius, _axle), Radius, Tyre, steer: 0.6);
        foreach (int side in CarBuild.BothSides)
        {
            double x = side * 0.075;
            Bar(fork, 0.024, Material.Chrome, 9, Along(0, x), Along(_fork * 0.45, x));
            Bar(fork, 0.031, Material.Trim, 9, Along(_fork * 0.42, x), Along(_fork + 0.03, x));
        }
        Mudguard(fork, new(_axle, Radius), Radius + 0.035, -1.25, 0.95, 0.062);
        Bar(fork, 0.016, Material.Chrome, 7, Along(0, -0.1), Along(0, 0.1));
        foreach (double s in new[] { _fork * 0.8, _fork + 0.01 }) Kit.Box(fork, Along(s), 0.2, 0.035, 0.09, Material.Mechanical);
        DrawHeadlight(fork, new(0, _head.Y + 0.005, _head.Z + 0.17));
        DrawHandlebar(fork);
        if (Fine) Kit.Tube(fork, [new(0, _head.Y + 0.11, _head.Z + 0.09), new(0, _head.Y + 0.125, _head.Z + 0.085)], 0.045, Material.GlassDark, 10); // speedometer
    }

    private void DrawHeadlight(string fork, Vec3 at)
    {
        Vec3 Ahead(double z) => at with { Z = at.Z + z };
        Kit.Tube(fork, [Ahead(-0.13), Ahead(-0.05), Ahead(0.01)], [0.05, 0.088, 0.095], Material.Paint, 14);
        string lamp = Kit.AddNode(new("Headlight", fork, at) { Light = "head" });
        Kit.Tube(lamp, [Ahead(0.008), Ahead(0.022)], 0.098, Material.Chrome, 14);
        Kit.Tube(lamp, [Ahead(0.02), Ahead(0.03), Ahead(0.04)], [0.084, 0.08, 0.05], Material.LightHead, 14);
    }

    private void DrawHandlebar(string fork)
    {
        double y = _top + 0.04, z = _head.Z - 0.06;
        foreach (int side in CarBuild.BothSides)
        {
            Vec3 At(double x, double up, double ahead) => new(side * _halfBar * x, y + up, z + ahead);
            Bar(fork, 0.012, Material.Chrome, 7, new(0, y, z), new(side * 0.1, y, z), At(0.55, 0.08, -0.02), At(0.98, 0.05, -0.16));
            Bar(fork, 0.018, Material.Rubber, 7, At(0.72, 0.068, -0.075), At(1, 0.048, -0.165));
            if (Near) Bar(fork, 0.006, Material.Chrome, 4, At(0.66, 0.07, -0.045), At(0.95, 0.05, -0.08)); // lever
            if (!Fine) continue;
            Bar(fork, 0.005, Material.Chrome, 4, At(0.6, 0.08, -0.03), At(0.72, 0.2, 0)); // mirror
            Kit.Tube(fork, [At(0.74, 0.23, 0.012), At(0.74, 0.23, 0)], 0.045, Material.Chrome, 10);
        }
    }

    // ---------------------------------------------------------------- the rest

    private void DrawFrame()
    {
        double r = Radius, rear = -_axle, end = rear + 0.2;
        Bar(Body, 0.022, Material.Trim, 7, new(0, _head.Y - 0.02, _head.Z), new(0, _seat - 0.02, 0.02), new(0, _seat - 0.06, end + 0.1));
        Bar(Body, 0.02, Material.Trim, 7, new(0, _head.Y - 0.12, _head.Z + 0.05), new(0, _low + 0.04, 0.3), new(0, _low, 0.2), new(0, _low, -0.25), new(0, _seat - 0.06, -0.3));
        foreach (int side in CarBuild.BothSides)
        {
            double x = side * 0.09;
            Bar(Body, 0.018, Material.Trim, 7, new(side * 0.07, r, rear), new(side * 0.07, r + 0.01, -0.24), new(0, r + 0.02, -0.22));
            Bar(Body, 0.014, Material.Trim, 7, new(side * 0.1, _seat - 0.05, -0.2), new(side * 0.1, _seat - 0.05, rear - 0.02));
            Bar(Body, 0.018, Material.Trim, 7, new(x, r + 0.02, rear + 0.02), new(x, r + 0.16, rear + 0.055)); // shock absorber
            Bar(Body, 0.03, Material.Chrome, 9, new(x, r + 0.14, rear + 0.05), new(x, _seat - 0.05, rear + 0.12));
        }
    }

    private void DrawTankAndSeat()
    {
        double front = _head.Z - 0.1, length = front + 0.16, rise = _top - _seat - 0.16, rear = -_axle;
        string tank = Kit.AddNode(new("Tank", Body, new(0, _seat, front - length / 2)) { Part = "tank" });
        (double T, double Up, double W, double H)[] shape = [(0, 0.02, 0.05, 0.04), (0.06, 0.03, 0.1, 0.085), (0.3, 0.035, 0.145, 0.115), (0.62, 0.01, 0.12, 0.095), (0.9, -0.02, 0.08, 0.06), (1, -0.03, 0.04, 0.03)];
        Kit.Pod(tank, [.. shape.Select(s => new PodRing(front - s.T * length, _seat + 0.1 + s.Up + (1 - s.T) * rise * 0.5, s.W, s.H))], Material.Paint);
        if (Fine) Kit.Tube(tank, [new(0, _seat + 0.24 + rise * 0.35, front - length * 0.3), new(0, _seat + 0.27 + rise * 0.35, front - length * 0.3)], 0.03, Material.Chrome, 10); // cap
        string seat = Kit.AddNode(new("Seat", Body, new(0, _seat, -0.3)) { Part = "seat" });
        (double T, double Up, double W, double H)[] cushion = [(0, 0.03, 0.04, 0.02), (0.05, 0.035, 0.09, 0.05), (0.3, 0.02, 0.135, 0.055), (0.55, 0.03, 0.14, 0.055), (0.92, 0.05, 0.12, 0.05), (1, 0.05, 0.08, 0.03)];
        Kit.Pod(seat, [.. cushion.Select(s => new PodRing(-0.14 - s.T * (0.14 - rear), _seat + s.Up, s.W, s.H))], Material.Trim, boxy: 3);
    }

    /// <summary>A finned single, leaning forward a little.</summary>
    private void DrawEngine()
    {
        double r = Radius;
        string engine = Kit.AddNode(new("Engine", Body, new(0, r + 0.02, 0.02)) { Part = "engine" });
        Kit.Box(engine, new(0, r, -0.02), 0.24, 0.26, 0.46, Material.Mechanical, 0.05);
        foreach (int side in CarBuild.BothSides) Kit.Tube(engine, [new(side * 0.1, r + 0.01, 0.07), new(side * 0.15, r + 0.01, 0.07), new(side * 0.16, r + 0.01, 0.07)], [0.115, 0.11, 0.08], Material.Rim, 14);
        Vec3 Cylinder(double t) => new(0, r + 0.13 + t * 0.27, 0.08 + t * 0.05);
        Kit.Tube(engine, [Cylinder(0), Cylinder(1)], 0.062, Material.Mechanical, 10);
        foreach (double t in BodyKit.Spread(0.05, 1, Kit.Car.ByDetail(2, 4, 8))) Kit.Box(engine, Cylinder(t), 0.18, 0.012, 0.18, Material.Rim);
        Kit.Box(engine, Cylinder(1.06), 0.13, 0.05, 0.14, Material.Mechanical, 0.02);

        Bar(engine, 0.02, Material.Chrome, 9, new(-0.03, Cylinder(0.85).Y, 0.16), new(-0.08, Cylinder(0.8).Y, 0.25), new(-0.13, r + 0.05, 0.27), new(-0.14, _low - 0.02, 0.12), new(-0.14, _low, -0.22));
        Kit.Tube(engine, [new(-0.14, _low, -0.2), new(-0.14, _low + 0.02, -0.3), new(-0.14, _low + 0.1, -_axle - 0.28), new(-0.14, _low + 0.11, -_axle - 0.34)], [0.022, 0.042, 0.048, 0.025], Material.Chrome, 10); // silencer
        if (!Near) return;
        Kit.Box(engine, new(0, Cylinder(0.6).Y, -0.07), 0.09, 0.1, 0.14, Material.Mechanical); // carburettor
        foreach (int side in CarBuild.BothSides) Kit.Box(Body, new(side * 0.11, _seat - 0.16, -0.2), 0.05, 0.2, 0.26, Material.Paint, 0.02);
        foreach (int side in CarBuild.BothSides)
            if (!D.Sidecar || side > 0) Bar(Body, 0.018, Material.Rubber, 7, new(side * 0.1, _low + 0.02, -0.02), new(side * 0.27, _low + 0.02, -0.02)); // footrest
    }

    /// <summary>The back wheel, its guard, lamp and plate, and something to lean on.</summary>
    private void DrawBack()
    {
        double r = Radius, rear = -_axle, z = rear - Math.Sin(1.0) * (r + 0.06), y = r + Math.Cos(1.0) * (r + 0.06);
        SpokedWheel("Wheel_R", Body, new(0, r, rear), r, Tyre * 1.1, axle: 1);
        Mudguard(Body, new(rear, r), r + 0.045, -1.75, 0.75, 0.075);
        Lamp("Taillight", Body, new(0, y + 0.04, z - 0.03), 0.034, -1, Material.LightTail);
        if (Near)
        {
            Kit.Box(Body, new(0, y - 0.07, z - 0.075), 0.17, 0.12, 0.008, Material.Plate);
            Kit.Box(Body, new(0, y - 0.02, z - 0.03), 0.03, 0.05, 0.09, Material.Trim);
        }
        if (Fine) Bar(Body, 0.02, Material.Trim, 7, new(0.085, r, rear), new(0.085, r + 0.05, -0.1)); // chain guard
        if (!D.Sidecar) Bar(Body, 0.011, Material.Trim, 7, new(0.08, _low, 0), new(0.24, 0.012, 0.05));
    }

    // ---------------------------------------------------------------- sidecar

    /// <summary>One seat on the right, on a frame of its own with the third wheel.</summary>
    private void DrawSidecar()
    {
        double rear = -_axle, wheelX = -(D.Width - _halfBar - 0.07), w = Math.Min(0.3, (-wheelX - 0.36) / 2), x = (wheelX - 0.12) / 2 - 0.02, r = Radius * 0.94;
        double bottom = _low + 0.03, back = rear - 0.12, length = _axle + 0.18 - back;
        string car = Kit.AddNode(new("Sidecar", Body, new(x, _low, 0)) { Part = "sidecar" });
        (double T, double Up, double W, double H)[] shape = [(0, 0.3, 0.12, 0.1), (0.05, 0.3, 0.6, 0.19), (0.25, 0.29, 0.98, 0.25), (0.5, 0.28, 1, 0.26), (0.75, 0.24, 0.8, 0.2), (0.94, 0.2, 0.46, 0.11), (1, 0.19, 0.2, 0.05)];
        Kit.Pod(car, [.. shape.Select(s => new PodRing(back + s.T * length, bottom + s.Up, s.W * w, s.H))], Material.Paint, x, boxy: 3, sides: 16);
        DrawCockpit(car, x, w, bottom + 0.535, back + length * 0.38, length);

        double low = _low + 0.02, z = rear + 0.16, link = wheelX + 0.09;
        foreach (double at in new[] { rear + 0.3, 0.25 }) Kit.Tube(Body, [new(0, low, at), new(x, low, at), new(link, low, at)], 0.02, Material.Trim, 8);
        Kit.Tube(Body, [new(link, low, 0.25), new(link, low, rear + 0.12), new(link, r, z)], 0.02, Material.Trim, 8);
        Kit.Tube(Body, [new(0, _seat - 0.05, -0.12), new(x + w * 0.9, _low + 0.1, -0.12)], 0.015, Material.Trim, 6);
        SpokedWheel("Wheel_S", Body, new(wheelX, r, z), r, 0.1, axle: 1);
        Kit.Tube(Body, [new(wheelX + 0.1, r, z), new(wheelX, r, z)], 0.018, Material.Trim, 7);
        Mudguard(Body, new(z, r), r + 0.04, -1.35, 1.2, 0.07, wheelX);
        if (Near)
        {
            Kit.Strut(Body, new(wheelX + 0.06, r + r * 0.99, z), new(wheelX + 0.1, r, z), 0.014, 0.014, Material.Trim);
            Lamp("Headlight_S", Body, new(wheelX, 2 * r + 0.08, z + 0.06), 0.032, 1);
        }
        if (!Fine) return;
        double y = bottom + 0.36;
        string spare = Kit.AddNode(new("Spare", car, new(x, y, back - 0.05)) { Part = "spare" });
        Kit.Tube(spare, [new(x, y, back - 0.09), new(x, y, back)], r * 0.62, Material.Rubber, 18);
        Kit.Tube(spare, [new(x, y, back - 0.1), new(x, y, back - 0.088)], r * 0.4, Material.Rim, 14);
    }

    private void DrawCockpit(string car, double x, double w, double top, double z, double length)
    {
        Kit.Box(car, new(x, top + 0.004, z), w * 1.45, 0.03, length * 0.36, Material.Interior);
        foreach (int side in CarBuild.BothSides) Kit.Tube(car, [new(x + side * w * 0.76, top + 0.02, z - length * 0.18), new(x + side * w * 0.76, top + 0.03, z + length * 0.18)], 0.022, Material.Seat, 7);
        Kit.Box(car, new(x, top + 0.11, z - length * 0.17), w * 1.4, 0.26, 0.09, Material.Seat, 0.04);
        Kit.Box(car, new(x, top + 0.035, z - length * 0.05), w * 1.2, 0.05, length * 0.2, Material.Seat, 0.02);
        double screen = z + length * 0.2;
        string glass = Kit.AddNode(new("Windshield", car, new(x, top, screen)) { Part = "glass" });
        Kit.Box(glass, new(x, top + 0.12, screen), w * 1.3, 0.26, 0.012, Material.Glass, frame: new(Vec3.Right, new(0, 0.88, -0.47), new(0, 0.47, 0.88)));
        if (Near) Kit.Box(car, new(x, top, z + length * 0.235), w * 1.36, 0.03, 0.03, Material.Trim);
    }
}
