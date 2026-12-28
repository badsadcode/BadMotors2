namespace BadMotors.Core;

/// <summary>A half-track: a truck in front, a tank behind, and no roof anywhere.</summary>
internal sealed class HalfTrack : ArmourKit
{
    /// <summary>Width of a front wheel, thickness of the walls, and half the width of the back door.</summary>
    private const double Wheel = 0.22, Thick = 0.03, HalfDoor = 0.3;

    /// <summary>Radius of the tracks, and where they and the front axle are.</summary>
    private readonly double _trackRadius, _trackBase, _front;
    private readonly double _nose, _tail;
    /// <summary>Half the width of the body and of the hood.</summary>
    private readonly double _halfBody, _halfHood;
    /// <summary>The windscreen, the front end of the hood, and the rear edge of the front doors.</summary>
    private readonly double _screen, _hoodNose, _doorRear;
    /// <summary>Height of the floor, the hood, the walls and the top of the windscreen.</summary>
    private readonly double _floor, _hood, _wall, _screenTop;

    public HalfTrack(BodyKit kit) : base(kit)
    {
        double wb = D.Wheelbase;
        _trackRadius = Radius * 0.84;
        _trackBase = Math.Min(1.5, wb * 0.44);
        _front = wb / 2;
        _nose = Math.Max(D.Length / 2, _front + Radius + 0.12);
        _tail = -Math.Max(D.Length / 2, wb / 2 + _trackBase / 2 + _trackRadius + 0.1);
        _floor = 2 * Math.Max(_trackRadius, Radius * 0.9) + 0.1;
        _halfBody = Half - 0.02;
        _halfHood = Half * 0.5;
        _screen = _front - Radius - 0.32;
        _hoodNose = _nose - 0.3;
        _hood = Math.Max(_floor + 0.5, D.Height - 0.98);
        _wall = _hood + 0.12;
        _screenTop = _hood + 0.44;
        _doorRear = _screen - 0.88;
    }

    public Drawn Draw()
    {
        double gauge = DrawTracks();
        DrawFrameAndHood();
        DrawBumper();
        foreach (var (side, letter) in Sides)
        {
            DrawWheel(side, letter);
            DrawSideWall(side, letter);
            if (!Near) continue;
            DrawLampsAndRack(side, letter);
            DrawSeats(side, letter);
            double middle = (_hood + _screenTop) / 2;
            Kit.Box(Body, new(side * _halfBody * 0.48, middle + 0.02, _screen - 0.03), _halfBody * 0.84, _screenTop - _hood - 0.06, 0.012, Material.Glass);
            Kit.Box(Body, new(side * (_halfBody - 0.05), middle, _screen - 0.03), 0.07, _screenTop - _hood, 0.045, Material.Paint);
        }
        DrawScreen();
        if (Near) DrawDashboard();
        DrawBackWall();
        DrawGun();
        double mass = RoundTo(8000 * (D.Width / 2.1) * (D.Length / 6.2), 100);
        return new(new("tracks", mass) { Gauge = gauge, Wheelbase = D.Wheelbase });
    }

    /// <summary>The tracks are made in the middle and then moved under the back.</summary>
    private double DrawTracks()
    {
        var car = Kit.Car;
        int first = car.Mesh.Points.Count;
        var known = car.Nodes.Keys.ToHashSet();
        var tracks = new CrawlerTracks(_trackRadius, _trackBase, Half - 0.04, Math.Min(D.Shoe!.Value, Half * 0.34), Math.Min(0.4, _trackRadius)).Fit(Kit);
        var back = new Vec3(0, 0, -D.Wheelbase / 2);
        for (int i = first; i < car.Mesh.Points.Count; i++) car.Mesh.Points[i] += back;
        foreach (var node in car.Nodes.Values.Where(n => !known.Contains(n.Name))) node.Pivot += back;
        return tracks.Gauge;
    }

    /// <summary>Straight plates to the radiator, and a chamfered lid.</summary>
    private void DrawFrameAndHood()
    {
        double h = _halfBody, w = _halfHood;
        foreach (int side in CarBuild.BothSides) Kit.Box(Body, new(side * 0.36, _floor - 0.22, (_nose + _tail) / 2 - 0.05), 0.08, 0.16, _nose - _tail - 0.3, Material.Underbody);
        Kit.Box(Body, new(0, _floor - 0.06, (_screen + _tail) / 2), h * 2 - 0.02, 0.06, _screen - _tail - 0.02, Material.Paint);
        (double X, double Z)[] plan = [(w + 0.1, _screen - 0.02), (w - 0.04, _hoodNose), (-w + 0.04, _hoodNose), (-w - 0.1, _screen - 0.02)];
        Loft(Body, plan, _floor - 0.16, plan, _hood - 0.1);
        Loft(Body, plan, _hood - 0.1, Shrink(plan, 0.86, (_screen + _hoodNose) / 2), _hood);
        double middle = (_floor + _hood) / 2;
        Kit.Box(Body, new(0, middle - 0.02, _screen - 0.03), h * 2 - 0.06, _hood - _floor + 0.12, 0.05, Material.Paint); // bulkhead under the screen
        if (!Near) return;
        Kit.Box(Body, new(0, middle - 0.13, _hoodNose + 0.005), w * 1.6, _hood - _floor - 0.06, 0.014, Material.Underbody);
        foreach (double y in BodyKit.Spread(_floor - 0.06, _hood - 0.2, Fine ? 7 : 4)) Kit.Box(Body, new(0, y, _hoodNose + 0.03), w * 1.6, 0.05, 0.012, Material.Paint, frame: new(Vec3.Right, new(0, 0.8, 0.6), new(0, -0.6, 0.8)));
    }

    /// <summary>The bumper, and the roller that pushes her out of a ditch.</summary>
    private void DrawBumper()
    {
        Kit.Box(Body, new(0, _floor - 0.26, _nose - 0.25), Half * 1.5, 0.14, 0.05, Material.Paint);
        if (!Near) return;
        Kit.Tube(Body, [new(-Half * 0.62, _floor - 0.3, _nose - 0.13), new(Half * 0.62, _floor - 0.3, _nose - 0.13)], 0.13, Material.Mechanical, 12);
        foreach (int side in CarBuild.BothSides) Kit.Box(Body, new(side * Half * 0.66, _floor - 0.28, _nose - 0.17), 0.03, 0.1, 0.2, Material.Trim);
    }

    /// <summary>Distance of a front wheel from the middle, and radius of its fender.</summary>
    private double WheelX => Half - Wheel / 2 - 0.06;
    private double Fender => Radius + 0.085;

    private void DrawWheel(int side, char letter)
    {
        new MachineTyre(Radius, Wheel, 0.58, Lugs: 10).Fit(Kit, $"Wheel_F{letter}", Body, new(side * WheelX, Radius, _front), steer: 0.55);
        Kit.Tube(Body, [new(side * 0.1, Radius, _front), new(side * (WheelX - 0.06), Radius, _front)], 0.045, Material.Trim, 8);
        int n = Kit.Car.ByDetail(3, 4, 7);
        Kit.Beam(Body, [.. Enumerable.Range(0, n + 1).Select(i =>
        {
            double a = Maths.Lerp(1.15, -1.45, (double)i / n);
            Side At(double r) => new(_front + Math.Sin(a) * r, Radius + Math.Cos(a) * r);
            return new BeamStation(At(Fender + 0.02), At(Fender), (Half - _halfHood + 0.06) / 2);
        })], Material.Paint, side * (Half + _halfHood - 0.06) / 2);
        Kit.Box(Body, new(side * (_halfBody - 0.13), Radius + 0.06, (_screen + _front - Radius) / 2 - 0.35), 0.26, 0.035, 0.9, Material.Paint);
    }

    /// <summary>A door by the seats, then one long plate.</summary>
    private void DrawSideWall(int side, char letter)
    {
        void Plate(string part, double front, double rear, double top) =>
            Kit.Box(part, new(side * (_halfBody - Thick / 2), (_floor - 0.06 + top) / 2, (front + rear) / 2), Thick, top - _floor + 0.06, front - rear, Material.Paint);
        Plate(Body, _doorRear, _tail, _wall);
        if (!Near)
        {
            Plate(Body, _screen, _doorRear, _wall - 0.02);
            return;
        }
        Plate(Body, _screen, _screen - 0.06, _wall);
        string door = Kit.AddNode(new($"Door_F{letter}", Body, new(side * _halfBody, _floor + 0.3, _screen - 0.07)) { Part = "door", Hinge = new(Vec3.Up, -side * 1.2) });
        Plate(door, _screen - 0.07, _doorRear + 0.01, _wall - 0.02);
        if (Fine) Kit.Box(door, new(side * (_halfBody + 0.015), _wall - 0.2, _doorRear + 0.13), 0.03, 0.03, 0.14, Material.Trim);
    }

    private void DrawLampsAndRack(int side, char letter)
    {
        double h = _halfBody, lamp = side * (WheelX - 0.04), rack = (_doorRear + _tail) / 2;
        Lamp($"Headlight_{letter}", Body, new(lamp, Radius + Fender + 0.14, _front + 0.12), 0.085, 1);
        Kit.Box(Body, new(lamp, Radius + Fender + 0.03, _front + 0.09), 0.05, 0.1, 0.05, Material.Trim);
        Lamp($"Taillight_{letter}", Body, new(side * (h - 0.12), _floor + 0.06, _tail - 0.01), 0.042, -1, Material.LightTail);
        Kit.Box(Body, new(side * (h + 0.1), _floor + 0.02, rack), 0.2, 0.03, _doorRear - _tail - 0.5, Material.Trim);
        if (Fine) // mines, as a precaution
        {
            foreach (double z in BodyKit.Spread(_doorRear - 0.35, _tail + 0.45, 6)) Kit.Tube(Body, [new(side * (h + 0.03), _floor + 0.18, z), new(side * (h + 0.1), _floor + 0.18, z)], 0.13, Material.Paint2, 10);
            Kit.Box(Body, new(side * (h + 0.17), _floor + 0.16, rack), 0.02, 0.04, _doorRear - _tail - 0.55, Material.Trim);
        }
        if (h > 0.85) FuelCan(new(side * (h - 0.33), _floor + 0.36, _tail - 0.07));
    }

    /// <summary>A bench along the wall, and a seat in front.</summary>
    private void DrawSeats(int side, char letter)
    {
        double h = _halfBody, middle = (_doorRear + _tail) / 2 - 0.05, length = _doorRear - _tail - 0.5;
        string bench = Kit.AddNode(new($"Seat_Bench{letter}", Body, new(side * (h - 0.25), _floor + 0.35, middle)) { Part = "seat" });
        Kit.Box(bench, new(side * (h - 0.25), _floor + 0.37, middle), 0.4, 0.07, length, Material.Wood);
        Kit.Box(bench, new(side * (h - 0.25), _floor + 0.16, middle), 0.34, 0.36, length - 0.06, Material.Paint2);
        Kit.Box(bench, new(side * (h - 0.065), _floor + 0.62, middle), 0.05, 0.3, length, Material.Wood);
        double x = side * Half * 0.46, z = _screen - 0.68;
        string seat = Kit.AddNode(new($"Seat_F{letter}", Body, new(x, _floor + 0.3, z)) { Part = "seat" });
        Kit.Box(seat, new(x, _floor + 0.14, z), 0.4, 0.3, 0.4, Material.Paint2);
        Kit.Box(seat, new(x, _floor + 0.33, z), 0.48, 0.1, 0.46, Material.Interior, 0.03);
        Kit.Box(seat, new(x, _floor + 0.62, z - 0.22), 0.46, 0.5, 0.08, Material.Interior, 0.03);
    }

    /// <summary>Two panes in an armoured frame, with the shutter held up in front.</summary>
    private void DrawScreen()
    {
        double h = _halfBody, z = _screen - 0.03, middle = (_hood + _screenTop) / 2, high = _screenTop - _hood, top = _screenTop;
        if (!Near)
        {
            Kit.Box(Body, new(0, middle, z), h * 2 - 0.03, high, 0.045, Material.GlassDark);
            return;
        }
        Kit.Box(Body, new(0, middle, z), 0.07, high, 0.045, Material.Paint);
        Kit.Box(Body, new(0, top, z), h * 2 - 0.03, 0.05, 0.05, Material.Paint);
        Kit.Box(Body, new(0, _hood + 0.02, z), h * 2 - 0.06, 0.05, 0.05, Material.Paint);
        string shutter = Kit.AddNode(new("Shutter", Body, new(0, top + 0.02, _screen)) { Part = "shutter", Hinge = new(Vec3.Right, 1.5) });
        Kit.Box(shutter, new(0, top + 0.035, _screen + 0.19), h * 2 - 0.1, 0.02, 0.4, Material.Paint);
        if (!Fine) return;
        foreach (int side in CarBuild.BothSides) Kit.Box(shutter, new(side * h * 0.48, top + 0.04, _screen + 0.2), 0.34, 0.024, 0.05, Material.Underbody);
        foreach (int side in CarBuild.BothSides) Kit.Tube(shutter, [new(side * (h - 0.08), top - 0.1, _screen), new(side * (h - 0.08), top + 0.03, _screen + 0.3)], 0.01, Material.Trim, 4);
    }

    private void DrawDashboard()
    {
        var wheel = new Vec3(Half * 0.46, _hood - 0.02, _screen - 0.28);
        SteeringWheel(Body, wheel, 0.2, 0.55);
        Kit.Tube(Body, [new(wheel.X, _floor, _screen - 0.08), wheel], 0.02, Material.Trim, 6);
        Kit.Box(Body, new(0, _hood - 0.13, _screen - 0.075), _halfBody * 1.7, 0.16, 0.05, Material.Trim);
        if (Fine) foreach (double x in new[] { 0.32, 0.5, 0.68 }) Kit.Tube(Body, [new(x * Half, _hood - 0.12, _screen - 0.09), new(x * Half, _hood - 0.12, _screen - 0.105)], 0.045, Material.Plate, 10);
    }

    private void DrawBackWall()
    {
        double h = _halfBody, high = _wall - _floor, z = _tail + Thick / 2;
        if (!Near)
        {
            Kit.Box(Body, new(0, (_floor + _wall) / 2, z), h * 2, high + 0.06, Thick, Material.Paint);
            return;
        }
        foreach (int side in CarBuild.BothSides) Kit.Box(Body, new(side * (h + HalfDoor) / 2, (_floor - 0.06 + _wall) / 2, z), h - HalfDoor, high + 0.06, Thick, Material.Paint);
        string door = Kit.AddNode(new("Door_R", Body, new(HalfDoor, _floor + 0.3, _tail)) { Part = "door", Hinge = new(Vec3.Up, -2.2) });
        Kit.Box(door, new(0, (_floor + _wall) / 2 - 0.02, z - 0.002), HalfDoor * 2 - 0.02, high, Thick, Material.Paint);
        if (Fine) Kit.Box(door, new(-HalfDoor + 0.1, _wall - 0.22, _tail - 0.02), 0.12, 0.03, 0.03, Material.Trim);
        Kit.Box(Body, new(0, _floor - 0.22, _tail + 0.08), 0.5, 0.12, 0.1, Material.Mechanical); // step
    }

    /// <summary>The gun on its post, over the backs of the front seats.</summary>
    private void DrawGun()
    {
        double z = _doorRear - 0.42, y = _wall + 0.42;
        AddTurret(new(0, _wall, z), Looking);
        Kit.Tube(Body, [new(0, _floor - 0.04, z), new(0, _wall - 0.02, z)], 0.045, Material.Mechanical, 8);
        Kit.Tube(Turret, [new(0, _wall - 0.04, z), new(0, y, z)], 0.032, Material.Trim, 8);
        if (Near) foreach (int side in CarBuild.BothSides) Kit.Box(Turret, new(side * 0.24, y + 0.06, z + 0.24), 0.36, 0.42, 0.025, Material.Paint);
        AddGun(new(z, y + 0.05), z + 1.45, 0.022, (-0.6, 0.08), Aiming, Firing, 0.12);
        if (!Near) return;
        Kit.Box(Gun, new(0.14, y + 0.02, z + 0.1), 0.13, 0.16, 0.22, Material.Paint2);
        foreach (int side in CarBuild.BothSides) Kit.Box(Gun, new(side * 0.045, y + 0.05, z - 0.14), 0.025, 0.1, 0.05, Material.Trim);
    }
}
