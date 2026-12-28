namespace BadMotors.Core;

/// <summary>A scout car: four big wheels, a boat's belly, a pointed nose and a turret like a flowerpot.</summary>
internal sealed class ScoutCar : ArmourKit
{
    private readonly double _wheel, _between;
    /// <summary>Height of the belly, of the widest line and of the roof.</summary>
    private readonly double _floor, _belt, _roof;
    private readonly double _nose, _tail;
    /// <summary>Half the width of the hull and of its roof.</summary>
    private readonly double _halfHull, _halfRoof;
    /// <summary>The front edge of the roof, where it starts to narrow, and half its width in front.</summary>
    private readonly double _roofFront, _roofBend, _halfRoofFront;
    private readonly Slope _front;
    private readonly LeaningWall _wall;

    public ScoutCar(BodyKit kit) : base(kit)
    {
        _wheel = Math.Min(0.32, Half * 0.28);
        _between = Half - _wheel - 0.05;
        _belt = 2 * Radius + 0.1;
        _floor = Math.Min(D.Clearance, Radius);
        _nose = Math.Max(D.Length / 2, D.Wheelbase / 2 + Radius + 0.25);
        _tail = -_nose;
        _roof = Math.Max(_belt + 0.55, D.Height - 0.46);
        _halfHull = Half - 0.02;
        _halfRoof = _halfHull * 0.72;
        _roofFront = _nose - 1.62;
        const double slope = 0.55;
        _roofBend = _roofFront - slope * 0.62;
        _halfRoofFront = _halfRoof - slope * (_halfHull - _between);
        _front = new(kit, new(_nose, _belt), new(_roofFront, _roof));
        _wall = new(kit, (_halfHull, _belt), (_halfRoof, _roof));
    }

    public Drawn Draw()
    {
        DrawHull();
        foreach (var (side, letter) in Sides)
        {
            DrawWheels(side, letter);
            if (!Near) continue;
            DrawFront(side, letter);
            DrawFlank(side, letter);
        }
        if (Near) DrawRoof();
        DrawTurret();
        double mass = RoundTo(7000 * (D.Width / 2.3) * (D.Length / 5.7), 100);
        return new(new("road", mass) { Gauge = Maths.Fixed(2 * Half - _wheel - 0.04, 3), Wheelbase = D.Wheelbase });
    }

    /// <summary>Straight flanks, then in to the bow. The roof is the same shape with parallel edges.</summary>
    private void DrawHull()
    {
        double h = _halfHull, bend = _nose - 0.62, r = _halfRoof, q = _halfRoofFront;
        Loft(Body, [(h, _tail), (h, bend), (_between, _nose), (-_between, _nose), (-h, bend), (-h, _tail)], _belt,
            [(r, _tail + 0.3), (r, _roofBend), (q, _roofFront), (-q, _roofFront), (-r, _roofBend), (-r, _tail + 0.3)], _roof);
        Kit.Plate(Body, [new(_tail + 0.02, _belt + 0.01), new(_tail + 0.36, _floor), new(_nose - 1.0, _floor), new(_nose - 0.02, _belt + 0.01)], -_between, _between, Material.Paint);
    }

    private void DrawWheels(int side, char letter)
    {
        for (int i = 0; i < 2; i++)
        {
            double z = (i == 0 ? 1 : -1) * D.Wheelbase / 2;
            new MachineTyre(Radius, _wheel, Lugs: 14).Fit(Kit, $"Wheel_{(i == 0 ? 'F' : 'R')}{letter}", Body, new(side * (Half - _wheel / 2 - 0.02), Radius, z), axle: i, steer: i == 0 ? 0.55 : 0);
            Kit.Tube(Body, [new(side * (_between - 0.05), Radius, z), new(side * (_between + 0.08), Radius, z)], 0.13, Material.Trim, 8);
        }
    }

    /// <summary>A window with its shutter held up, and a headlight.</summary>
    private void DrawFront(int side, char letter)
    {
        double x = side * _halfRoofFront * 0.5, w = _halfRoofFront;
        _front.Box(x, 0.79, w * 0.78, 0.4, 0.03, Material.Trim, 0.012);
        _front.Box(x, 0.79, w * 0.66, 0.29, 0.03, Material.GlassDark, 0.022);
        string shutter = Kit.AddNode(new($"Shutter_{letter}", Body, _front.At(0.985, 0.04).At(x)) { Part = "shutter" });
        var above = _front.At(0.985);
        Kit.Box(shutter, new(x, above.Y + 0.1, above.Z + 0.12), w * 0.8, 0.03, 0.36, Material.Paint, frame: new(Vec3.Right, new(0, 0.96, 0.28), new(0, -0.28, 0.96)));
        var lamp = _front.At(0.22, 0.07);
        double at = side * _between * 0.72;
        Lamp($"Headlight_{letter}", Body, new(at, lamp.Y + 0.05, lamp.Z), 0.085, 1);
        if (Fine) LampGuard(at, lamp.Y - 0.06, lamp.Z + 0.1);
    }

    private void DrawFlank(int side, char letter)
    {
        double y = Maths.Lerp(_belt, _roof, 0.5), h = _halfHull, wb = D.Wheelbase;
        Lamp($"Taillight_{letter}", Body, new(side * h * 0.8, _belt + 0.14, _tail + 0.05), 0.045, -1, Material.LightTail);
        foreach (double z in new[] { _roofBend - 0.55, _roofBend - 1.15 })
        {
            _wall.Box(Body, side, z, y + 0.12, 0.05, 0.14, 0.26, Material.Paint, 0.02);
            _wall.Box(Body, side, z, y + 0.12, 0.02, 0.07, 0.18, Material.GlassDark, 0.045);
        }
        Kit.Box(Body, new(side * h, _belt + 0.01, 0), 0.09, 0.05, wb * 0.55, Material.Trim);
        foreach (double z in new[] { wb / 2, -wb / 2 }) Kit.Box(Body, new(side * (h - _wheel / 2), _belt - 0.005, z), _wheel + 0.08, 0.03, 2 * Radius + 0.2, Material.Paint); // a shelf over each wheel
        double pipe = side * (_halfRoof + 0.1);
        Kit.Tube(Body, [new(pipe, _belt + 0.34, _tail + 1.35), new(pipe, _belt + 0.34, _tail + 0.7)], 0.075, Material.Mechanical, 10);
        if (!Fine) return;
        Kit.Tube(Body, [new(side * _between * 0.5, _belt - 0.16, _nose - 0.25), new(side * _between * 0.5, _belt - 0.06, _nose - 0.02)], 0.035, Material.Mechanical, 6);
        _wall.Box(Body, side, -0.25, _belt + 0.13, 0.05, 0.05, 0.9, Material.Trim, 0.03); // a tool
        _wall.Box(Body, side, -0.25, _belt + 0.18, 0.03, 0.12, 0.03, Material.Wood, 0.05);
        _wall.Box(Body, side, _tail + 1.75, y, 0.14, (_roof - _belt) * 0.5, 0.36, Material.Paint, 0.06, 0.02);
    }

    private void DrawRoof()
    {
        _front.Box(0, 0.3, _between * 1.5, _front.Length * 0.42, 0.035, Material.Paint, 0.03);
        Kit.Box(Body, new(0, _belt - 0.04, _nose), _between * 1.2, 0.07, 0.05, Material.Trim);
        foreach (var (side, letter) in Sides) Hatch($"Hatch_F{letter}", Body, new(side * 0.34 * (_halfRoof / 0.8), _roof - 0.005, _roofBend - 0.12), 0.22);
        Louvres(0, _roof, (_tail + 0.42, _tail + 1.3), _halfRoof * 1.5, _halfRoof * 1.5 * 0.96, BodyKit.Spread(_tail + 0.48, _tail + 1.24, 7), 0.045);
        Kit.Tube(Body, [new(0, _belt - 0.24, _tail + 0.24), new(0, _belt - 0.24, _tail + 0.03)], 0.2, Material.Trim, 14);
        Aerial(Body, -_halfRoof + 0.1, _roof, -0.95, 1.2);
    }

    private void DrawTurret()
    {
        double z = Math.Min(_roofBend - 0.95, -0.05), r = Math.Min(0.56, _halfRoof * 0.8), up = Math.Max(0.32, D.Height - _roof - 0.04);
        AddTurret(new(0, _roof, z), Looking);
        Kit.Tube(Turret, [new(0, _roof - 0.02, z), new(0, _roof + 0.04, z)], r * 1.06, Material.Trim, 18);
        Kit.Tube(Turret, [new(0, _roof + 0.03, z), new(0, _roof + up * 0.9, z), new(0, _roof + up, z)], [r, r * 0.66, r * 0.5], Material.Paint, 16);
        AddGun(new(z + r * 0.62, _roof + up * 0.5), Math.Min(_nose - 0.15, z + r + 1.25), 0.034, (-0.55, 0.08), Aiming, Firing, 0.24);
        if (Near) Sight(new(-r * 0.5, _roof + up * 0.72, z + r * 0.42), 0.15, 0.15, 0.2, 0.1, 0.09, up * 0.02, 0.106);
    }
}
