namespace BadMotors.Core;

/// <summary>An eight-wheeled carrier with a boat's bow and a small turret. It swims, on paper.</summary>
internal sealed class EightWheeledCarrier : ArmourKit
{
    private readonly double _wheel, _wheelbase, _between;
    /// <summary>Height of the belly, of the widest line and of the roof.</summary>
    private readonly double _floor, _belt, _roof;
    /// <summary>The nose (and, behind, the tail), the front edge of the roof, and half the roof's width.</summary>
    private readonly double _nose, _roofFront, _halfRoof;
    private readonly Slope _front;
    private readonly LeaningWall _wall;

    public EightWheeledCarrier(BodyKit kit) : base(kit)
    {
        _wheel = Math.Min(0.34, Half * 0.3);
        _wheelbase = Math.Max(D.Wheelbase, 3 * (2 * Radius + 0.07));
        _belt = 2 * Radius + 0.12;
        _floor = Math.Min(D.Clearance, Radius);
        _nose = Math.Max(D.Length / 2, _wheelbase / 2 + Radius + 0.12);
        _roof = Math.Max(_belt + 0.55, D.Height - 0.42);
        _between = Half - _wheel - 0.06;
        _roofFront = _nose - 1.75;
        _halfRoof = Half * 0.68;
        _front = new(kit, new(_nose, _belt), new(_roofFront, _roof));
        _wall = new(kit, (Half - 0.02, _belt), (_halfRoof, _roof));
    }

    public Drawn Draw()
    {
        Loft(Body, [(Half - 0.02, -_nose), (Half - 0.02, _nose), (-Half + 0.02, _nose), (-Half + 0.02, -_nose)], _belt, Rectangle(_halfRoof, -_nose + 0.28, _roofFront), _roof);
        Kit.Plate(Body, [new(-_nose + 0.02, _belt + 0.01), new(-_nose + 0.32, _floor), new(_nose - 1.15, _floor), new(_nose - 0.02, _belt + 0.01)], -_between, _between, Material.Paint);
        foreach (var (side, letter) in Sides)
        {
            DrawWheels(side, letter);
            if (!Near) continue;
            DrawDoor(side, letter);
            DrawFlank(side, letter);
        }
        if (Near) DrawRoof();
        DrawTurret();
        double mass = RoundTo(11500 * (D.Width / 2.8) * (D.Length / 7.4), 100);
        return new(new("road", mass) { Gauge = Maths.Fixed(2 * Half - _wheel, 3), Wheelbase = _wheelbase });
    }

    private void DrawWheels(int side, char letter)
    {
        for (int i = 0; i < 4; i++)
        {
            double z = _wheelbase / 2 - i * _wheelbase / 3;
            new MachineTyre(Radius, _wheel, 0.58, Lugs: 10).Fit(Kit, $"Wheel_{i + 1}{letter}", Body, new(side * (Half - _wheel / 2 - 0.02), Radius, z), axle: i, steer: i < 2 ? 0.5 - i * 0.15 : 0);
            Kit.Tube(Body, [new(side * (_between - 0.05), Radius, z), new(side * (_between + 0.1), Radius, z)], 0.12, Material.Trim, 8);
        }
    }

    /// <summary>A door between the wheels, hinged at its lower edge.</summary>
    private void DrawDoor(int side, char letter)
    {
        double y = Maths.Lerp(_belt, _roof, 0.5), foot = Maths.Lerp(_belt, _roof, 0.1), high = _roof - _belt;
        string door = Kit.AddNode(new($"Door_S{letter}", Body, new(side * (_wall.X(foot) + 0.03), foot, 0)) { Part = "door", Hinge = new(Vec3.Ahead, -side * 1.9) });
        _wall.Box(Body, side, 0, y, 0.012, high * 0.82, 0.74, Material.Underbody, 0.004);
        _wall.Box(door, side, 0, y, 0.045, high * 0.78, 0.7, Material.Paint, 0.034);
        if (Fine) _wall.Box(door, side, -0.2, y, 0.03, 0.04, 0.16, Material.Trim, 0.07);
        foreach (double z in new[] { -0.95, -1.6 }) // vision blocks
        {
            _wall.Box(Body, side, z, y + 0.12, 0.05, 0.13, 0.2, Material.Paint, 0.02);
            _wall.Box(Body, side, z, y + 0.12, 0.012, 0.07, 0.13, Material.GlassDark, 0.052);
        }
    }

    private void DrawFlank(int side, char letter)
    {
        Side OnFront(double t, double off) => new(Maths.Lerp(_nose, _roofFront, t) + off * 0.9, Maths.Lerp(_belt, _roof, t) + off * 0.5);
        var way = _front.Way;
        Kit.Box(Body, OnFront(0.78, 0.02).At(side * _halfRoof * 0.5), _halfRoof * 0.62, 0.2, 0.05, Material.GlassDark, frame: new(Vec3.Right, new(0, -way.Z, -way.Y), new(0, way.Y, -way.Z)));
        Lamp($"Headlight_{letter}", Body, OnFront(0.17, 0.07).At(side * Half * 0.7), 0.085, 1);
        Lamp($"Taillight_{letter}", Body, new(side * Half * 0.78, _belt + 0.12, -_nose + 0.03), 0.045, -1, Material.LightTail);
        Kit.Tube(Body, [new(side * (Half - 0.16), _belt + 0.3, -_nose + 1.5), new(side * (Half - 0.16), _belt + 0.32, -_nose + 0.75)], 0.09, Material.Mechanical, 10);
        Kit.Box(Body, new(side * (Half - 0.05), _belt + 0.02, 0), 0.12, 0.05, 2 * _nose - 0.5, Material.Trim);
        if (!Fine) return;
        Kit.Tube(Body, [new(side * (Half - 0.2), _belt + 0.16, _nose - 0.55), new(side * (Half - 0.2), _belt + 0.34, _nose - 0.72)], 0.013, Material.Trim, 5);
        Kit.Tube(Body, [new(side * Half * 0.35, _belt - 0.12, _nose - 0.2), new(side * Half * 0.35, _belt - 0.04, _nose + 0.02)], 0.04, Material.Mechanical, 6);
    }

    private void DrawRoof()
    {
        // The board that goes up when it swims.
        var way = _front.Way;
        Side board = new(Maths.Lerp(_nose, _roofFront, 0.42) + 0.027, Maths.Lerp(_belt, _roof, 0.42) + 0.015);
        Kit.Box(Body, board.At(0), _halfRoof * 1.5, 0.62, 0.035, Material.Paint, frame: new(Vec3.Right, new(0, way.Y, way.Z), new(0, -way.Z, way.Y)));
        foreach (double x in new[] { -0.42, 0.42 }) Hatch($"Hatch_F{(x > 0 ? 'L' : 'R')}", Body, new(x, _roof, _roofFront - 0.36), 0.24);
        Hatch("Hatch_R", Body, new(0, _roof, -0.95), 0.3);
        double tail = -_nose;
        Louvres(0, _roof, (tail + 0.55, tail + 1.35), _halfRoof * 1.4, _halfRoof * 1.36, BodyKit.Spread(tail + 0.58, tail + 1.32, 7), 0.045);
        Kit.Tube(Body, [new(0, _belt - 0.2, tail + 0.2), new(0, _belt - 0.2, tail + 0.02)], 0.24, Material.Trim, 14); // the jet it swims with
        double aerial = _halfRoof - 0.15;
        Kit.Tube(Body, [new(aerial, _roof, -1.5), new(aerial, _roof + 0.1, -1.5), new(_halfRoof - 0.1, _roof + 1.3, -1.75)], [0.02, 0.012, 0.005], Material.Trim, 4);
    }

    private void DrawTurret()
    {
        double z = Math.Min(_roofFront - 1.15, 0.35), r = Math.Min(0.62, _halfRoof * 0.72), high = Math.Max(0.32, D.Height - _roof - 0.04);
        AddTurret(new(0, _roof, z), Looking);
        (double X, double Z)[] ring = [.. Enumerable.Range(0, 10).Select(i =>
        {
            double a = (i + 0.5) / 10 * Math.PI * 2;
            return (Math.Sin(a) * r, z + Math.Cos(a) * r);
        })];
        Kit.Tube(Turret, [new(0, _roof - 0.02, z), new(0, _roof + 0.04, z)], r * 1.05, Material.Trim, 18);
        Loft(Turret, ring, _roof + 0.03, Shrink(ring, 0.6, z), _roof + high);
        AddGun(new(z + r * 0.72, _roof + high * 0.5), Math.Min(_nose - 0.1, z + r + 1.55), 0.034, (-0.55, 0.08), Aiming, Firing, 0.26);
        if (Near) Sight(new(-r * 0.42, _roof + high * 0.78, z + r * 0.34), 0.16, 0.16, 0.2, 0.1, 0.09, high * 0.02, 0.106);
    }
}
