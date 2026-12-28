namespace BadMotors.Core;

/// <summary>A tracked troop carrier: an aluminium box with a slanted nose. It's hollow, because its whole back wall comes down as a ramp.</summary>
internal sealed class TroopCarrier : ArmourKit
{
    /// <summary>Thickness of the walls.</summary>
    private const double Thick = 0.07;

    private readonly CrawlerTracks _tracks;
    /// <summary>Half the width between the tracks, of the hull and of the room inside.</summary>
    private readonly double _between, _halfHull, _inside;
    /// <summary>Half the length of the tracks; then the nose, the back and the front edge of the roof.</summary>
    private readonly double _end, _nose, _rear, _roofFront;
    /// <summary>Height of the floor, of the foot of the slope, of the ramp's top and of the roof.</summary>
    private readonly double _floor, _slopeFoot, _rampTop, _roof;
    private readonly Slope _front;

    public TroopCarrier(BodyKit kit) : base(kit)
    {
        double shoe = Math.Min(D.Shoe!.Value, Half * 0.36);
        _tracks = new(Radius, D.Wheelbase, Half, shoe, Math.Min(D.Clearance, 2 * Radius - 0.3), RoadWheels: 5);
        _between = Half - shoe - 0.03;
        _end = D.Wheelbase / 2 + Radius;
        _nose = Math.Max(D.Length / 2, _end + 0.2);
        _rear = -Math.Max(D.Length / 2, _end + 0.08) + 0.06;
        _floor = 2 * Radius + 0.07;
        _roof = Math.Max(_floor + 1.15, D.Height - 0.42);
        _halfHull = Half - 0.03;
        _inside = _halfHull - Thick;
        _roofFront = _nose - 1.0;
        _slopeFoot = _floor + 0.16;
        _rampTop = _roof - 0.14;
        _front = new(kit, new(_nose, _slopeFoot), new(_roofFront, _roof));
    }

    public Drawn Draw()
    {
        _tracks.Fit(Kit);
        DrawHull();
        DrawRamp();
        if (Opens) foreach (var (side, letter) in Sides) DrawBench(side, letter);
        foreach (var (side, letter) in Sides) DrawFlank(side, letter);
        if (Near) DrawFrontAndRoof();
        DrawTurret();
        double mass = RoundTo(11000 * (D.Width / 2.7) * (D.Length / 5.2), 100);
        return new(new("tracks", mass) { Gauge = _tracks.Gauge });
    }

    private void DrawHull()
    {
        double clear = _tracks.Clear, h = _halfHull;
        Kit.Plate(Body, [new(_rear, _floor), new(_rear + 0.3, clear), new(_nose - 0.6, clear), new(_nose - 0.06, _floor - 0.12), new(_nose - 0.06, _floor)], -_between, _between, Material.Paint);
        Kit.Box(Body, new(0, _floor + 0.02, (_rear + _nose - 0.3) / 2), h * 2 - 0.02, 0.05, _nose - 0.3 - _rear, Material.Paint);
        foreach (int side in CarBuild.BothSides)
            Kit.Plate(Body, [new(_rear, _floor), new(_rear, _roof), new(_roofFront, _roof), new(_nose, _slopeFoot), new(_nose, _floor)], Math.Min(side * _inside, side * h), Math.Max(side * _inside, side * h), Material.Paint);
        Kit.Box(Body, new(0, _roof - Thick / 2, (_rear + _roofFront) / 2), _inside * 2 + 0.002, Thick, _roofFront - _rear, Material.Paint);
        Kit.Plate(Body, [new(_nose, _slopeFoot), new(_roofFront, _roof), new(_roofFront - 0.02, _roof - Thick), new(_nose - 0.09, _slopeFoot - 0.02)], -_inside - 0.001, _inside + 0.001, Material.Paint);
        Kit.Box(Body, new(0, (_floor + _slopeFoot) / 2, _nose - 0.04), _inside * 2, _slopeFoot - _floor, 0.078, Material.Paint);
        Kit.Box(Body, new(0, (_floor + _roof) / 2, _roofFront - 0.12), _inside * 2, _roof - _floor - 0.1, 0.05, Material.Paint); // engine and driver sit ahead of this wall
    }

    private void DrawRamp()
    {
        double w = _halfHull * 0.72, high = _rampTop - _floor;
        Kit.Box(Body, new(0, (_rampTop + _roof) / 2, _rear + 0.035), _inside * 2, _roof - _rampTop, 0.066, Material.Paint);
        foreach (int side in CarBuild.BothSides) Kit.Box(Body, new(side * (w + _inside) / 2, (_floor + _rampTop) / 2, _rear + 0.035), _inside - w, high, 0.066, Material.Paint);
        // It turns until its edge touches the ground.
        double turn = Math.PI / 2 + Math.Asin(Math.Min(0.96, (_floor + 0.02) / high));
        string ramp = Kit.AddNode(new("Ramp", Body, new(0, _floor + 0.03, _rear)) { Part = "ramp", Hinge = new(Vec3.Right, -turn) });
        Kit.Box(ramp, new(0, _floor + high / 2 + 0.01, _rear), w * 2 - 0.02, high - 0.02, 0.08, Material.Paint);
        if (!Near) return;
        Kit.Box(ramp, new(-w * 0.3, _floor + high * 0.54, _rear - 0.045), w * 0.86, high * 0.8, 0.02, Material.Paint);
        if (!Fine) return;
        Kit.Box(ramp, new(-w * 0.62, _floor + high * 0.55, _rear - 0.07), 0.05, 0.2, 0.04, Material.Trim);
        foreach (double y in BodyKit.Spread(_floor + 0.2, _rampTop - 0.2, 5)) Kit.Box(ramp, new(0, y, _rear + 0.046), w * 1.5, 0.03, 0.014, Material.Mechanical);
    }

    private void DrawBench(int side, char letter)
    {
        string seat = Kit.AddNode(new($"Seat_Bench{letter}", Body, new(side * (_halfHull - 0.36), _floor + 0.4, 0)) { Part = "seat" });
        double z = (_rear + _roofFront) / 2 - 0.12, length = _roofFront - _rear - 0.75;
        Kit.Box(seat, new(side * (_inside - 0.24), _floor + 0.44, z), 0.44, 0.08, length, Material.Interior, 0.02);
        Kit.Box(seat, new(side * (_inside - 0.05), _floor + 0.78, z), 0.06, 0.42, length, Material.Interior);
        foreach (double q in BodyKit.Spread(z - length / 2 + 0.1, z + length / 2 - 0.1, 3)) Kit.Box(seat, new(side * (_inside - 0.26), _floor + 0.22, q), 0.36, 0.36, 0.04, Material.Trim);
    }

    private void DrawFlank(int side, char letter)
    {
        if (!Near) return;
        double h = _halfHull, shoe = _tracks.Shoe, wall = side * (h + 0.02);
        Kit.Box(Body, new(side * (Half - 0.005), _floor - 0.1, 0), 0.025, 0.3, D.Wheelbase + Radius * 0.9, Material.Rubber);
        var lamp = _front.At(0.13, 0.08);
        Lamp($"Headlight_{letter}", Body, new(side * h * 0.74, lamp.Y + 0.04, lamp.Z), 0.08, 1);
        if (Fine) LampGuard(side * h * 0.74, lamp.Y - 0.06, lamp.Z + 0.09);
        Lamp($"Taillight_{letter}", Body, new(side * (h - 0.09), _rampTop - 0.06, _rear), 0.045, -1, Material.LightTail);
        Kit.Box(Body, new(side * (h + 0.05), Maths.Lerp(_floor, _roof, 0.72), -0.35), 0.1, 0.26, 1.5, Material.Paint2, 0.03);
        if (Fine) // a spade
        {
            Kit.Tube(Body, [new(wall, _floor + 0.24, -1.1), new(wall, _floor + 0.24, 0.75)], 0.02, Material.Wood, 6);
            Kit.Box(Body, new(wall, _floor + 0.24, 0.78), 0.03, 0.18, 0.2, Material.Trim);
            foreach (double z in new[] { -0.8, 0.45 }) Kit.Box(Body, new(wall, _floor + 0.24, z), 0.05, 0.07, 0.04, Material.Trim);
        }
        Kit.Box(Body, new(side * (h - shoe / 2), _floor - 0.12, _nose - 0.02 - Math.Max(0, _nose - _end - 0.24)), shoe * 0.94, 0.26, 0.02, Material.Rubber);
        Kit.Tube(Body, [new(side * _between * 0.6, _floor - 0.1, _nose - 0.12), new(side * _between * 0.6, _floor - 0.04, _nose + 0.02)], 0.04, Material.Mechanical, 6);
    }

    private void DrawFrontAndRoof()
    {
        double h = _halfHull, driver = -h * 0.5, z = _roofFront - 0.36;
        _front.Box(0, 0.36, h * 1.5, _front.Length * 0.5, 0.035, Material.Paint, 0.02);
        _front.Box(h * 0.42, 0.82, h * 0.5, _front.Length * 0.2, 0.03, Material.Trim, 0.012);
        if (Fine) for (int i = 0; i < 4; i++) _front.Box(h * 0.42, 0.75 + i * 0.045, h * 0.46, 0.03, 0.03, Material.Paint, 0.025);
        Hatch("Hatch_Driver", Body, new(driver, _roof - 0.005, z), 0.26);
        if (Fine) foreach (double a in new[] { -0.5, 0, 0.5 }) Kit.Box(Body, new(driver + Math.Sin(a) * 0.36, _roof + 0.04, z + Math.Cos(a) * 0.36), 0.16, 0.08, 0.06, Material.GlassDark);
        Kit.Box(Body, new(0, _roof + 0.02, _rear + 0.75), h, 0.045, 0.95, Material.Paint, 0.012);
        double pipe = h * 0.7;
        Kit.Tube(Body, [new(pipe, _roof, _roofFront - 0.35), new(pipe, _roof + 0.12, _roofFront - 0.35), new(pipe, _roof + 0.16, _roofFront - 0.6)], 0.05, Material.Mechanical, 8);
        Aerial(Body, h - 0.12, _roof, _rear + 0.25, 1.4);
    }

    /// <summary>A cupola with a machine gun behind two shields.</summary>
    private void DrawTurret()
    {
        double z = Math.Min(_roofFront - 1.15, 0.15);
        AddTurret(new(0, _roof, z), Looking);
        Kit.Tube(Turret, [new(0, _roof - 0.01, z), new(0, _roof + 0.06, z)], 0.46, Material.Trim, 18);
        Kit.Tube(Turret, [new(0, _roof + 0.05, z), new(0, _roof + 0.2, z)], [0.4, 0.36], Material.Paint, 16);
        Hatch("Hatch_Commander", Turret, new(0, _roof + 0.2, z - 0.03), 0.25);
        if (Near) foreach (int side in CarBuild.BothSides) Kit.Box(Turret, new(side * 0.3, _roof + 0.3, z + 0.42), 0.36, 0.34, 0.03, Material.Paint, frame: new(new(0.9, 0, -side * 0.43), Vec3.Up, new(side * 0.43, 0, 0.9)));
        AddGun(new(z + 0.42, _roof + 0.32), z + 1.7, 0.022, (-0.6, 0.1), Aiming, Firing, 0.14);
        if (Near) Kit.Box(Turret, new(0.15, _roof + 0.29, z + 0.5), 0.14, 0.16, 0.22, Material.Paint2);
    }
}
