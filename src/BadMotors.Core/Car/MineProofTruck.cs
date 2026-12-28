namespace BadMotors.Core;

/// <summary>A mine-proof truck: a V under the floor, thick little windows, high enough to need a ladder, and a gunner behind plates on the roof.</summary>
internal sealed class MineProofTruck : ArmourKit
{
    private readonly double _wheel, _between;
    /// <summary>Height of the floor, of the roof, of the hood behind and in front.</summary>
    private readonly double _floor, _roof, _hood, _hoodFront;
    /// <summary>The nose, the front of the hood, the front and back of the cab.</summary>
    private readonly double _nose, _hoodNose, _cabFront, _cabRear;
    /// <summary>Half the width of the roof and of the hood.</summary>
    private readonly double _halfRoof, _halfHood;
    /// <summary>The front and rear edge of the front doors.</summary>
    private readonly double _doorFront, _doorRear;
    private readonly Slope _screen;
    private readonly LeaningWall _wall;

    public MineProofTruck(BodyKit kit) : base(kit)
    {
        _wheel = Math.Min(0.38, Half * 0.31);
        _between = Half - _wheel - 0.04;
        _floor = 2 * Radius + 0.12;
        _nose = Math.Max(D.Length / 2, D.Wheelbase / 2 + Radius + 0.18);
        _cabRear = -_nose + 0.1;
        _roof = Math.Max(_floor + 1.2, D.Height - 0.45);
        _cabFront = D.Wheelbase / 2 - Radius * 0.45;
        _halfRoof = Half * 0.9;
        _hoodNose = _nose - 0.14;
        (_hood, _hoodFront) = (_floor + 0.6, _floor + 0.42);
        _halfHood = Half * 0.64;
        _doorFront = _cabFront - 0.52;
        _doorRear = _doorFront - 0.92;
        _screen = new(kit, new(_cabFront, _floor), new(_cabFront - 0.42, _roof));
        _wall = new(kit, (Half, _floor), (_halfRoof, _roof));
    }

    public Drawn Draw()
    {
        double clear = Math.Min(D.Clearance, _floor - 0.4);
        Kit.FrontPlate(Body, [(0.24, clear), (_between, _floor + 0.01), (-_between, _floor + 0.01), (-0.24, clear)], -_nose + 0.35, _nose - 0.45, Material.Paint);
        Loft(Body, Rectangle(Half, _cabRear, _cabFront), _floor, Rectangle(_halfRoof, _cabRear, _cabFront - 0.42), _roof);
        Kit.Plate(Body, [new(_cabFront - 0.2, _floor), new(_hoodNose, _floor - 0.12), new(_hoodNose, _hoodFront), new(_cabFront - 0.2, _hood + 0.03)], -_halfHood, _halfHood, Material.Paint);
        foreach (var (side, letter) in Sides)
        {
            DrawWheels(side, letter);
            DrawScreen(side);
            if (!Near)
            {
                _wall.Box(Body, side, (_doorFront + _cabRear) / 2, Maths.Lerp(_floor, _roof, 0.74), 0.03, 0.28, (_doorFront - _cabRear) * 0.8, Material.GlassDark, 0.004);
                continue;
            }
            DrawFrontDoor(side, letter);
            DrawWindows(side);
            DrawStep(side);
            DrawLampsAndMirror(side, letter);
        }
        Kit.Box(Body, new(0, _floor - 0.12, _nose - 0.11), Half * 1.84, 0.24, 0.2, Material.Trim, 0.03); // bumper
        if (Near)
        {
            DrawHood();
            DrawBackDoor();
            DrawRoofAndBack();
        }
        DrawTurret();
        double mass = RoundTo(14000 * (D.Width / 2.5) * (D.Length / 6.3), 100);
        return new(new("road", mass) { Gauge = Maths.Fixed(2 * Half - _wheel - 0.04, 3), Wheelbase = D.Wheelbase });
    }

    private void DrawWheels(int side, char letter)
    {
        for (int i = 0; i < 2; i++)
        {
            double z = (i == 0 ? 1 : -1) * D.Wheelbase / 2;
            new MachineTyre(Radius, _wheel, Lugs: 14).Fit(Kit, $"Wheel_{(i == 0 ? 'F' : 'R')}{letter}", Body, new(side * (Half - _wheel / 2 - 0.02), Radius, z), axle: i, steer: i == 0 ? 0.5 : 0);
            Kit.Tube(Body, [new(side * 0.2, Radius, z), new(side * (_between + 0.08), Radius, z)], 0.1, Material.Trim, 8);
        }
        double a = side * (_halfHood - 0.02), b = side * (Half - 0.01);
        Side[] fender = [new(_cabFront - 0.05, _floor), new(_hoodNose - 0.02, _floor), new(_hoodNose - 0.02, _floor + 0.05), new(_hoodNose - 0.3, _floor + 0.16), new(_cabFront - 0.05, _floor + 0.2)];
        Kit.Plate(Body, fender, Math.Min(a, b), Math.Max(a, b), Material.Paint);
    }

    private void DrawScreen(int side)
    {
        double low = (_hood - _floor + 0.1) / (_roof - _floor), middle = Maths.Lerp(low, 0.95, 0.5), high = (0.95 - low) * _screen.Length, x = side * _halfRoof * 0.5;
        _screen.Box(x, middle, _halfRoof * 0.9, high, 0.05, Material.Trim, 0.01);
        _screen.Box(x, middle, _halfRoof * 0.8, high * 0.8, 0.05, Material.GlassDark, 0.022);
    }

    /// <summary>It's hinged at its front edge, over a dark opening.</summary>
    private void DrawFrontDoor(int side, char letter)
    {
        double low = _floor + 0.08, high = _roof - 0.12, y = (low + high) / 2, z = (_doorFront + _doorRear) / 2, h = high - low, l = _doorFront - _doorRear, pane = Maths.Lerp(low, high, 0.74);
        string door = Kit.AddNode(new($"Door_F{letter}", Body, _wall.At(side, _doorFront, y, 0.03)) { Part = "door", Hinge = new(Vec3.Up, -side * 1.15) });
        _wall.Box(Body, side, z, y, 0.012, h, l, Material.Underbody, 0.004);
        _wall.Box(door, side, z, y, 0.05, h - 0.04, l - 0.04, Material.Paint, 0.036);
        _wall.Box(door, side, z, pane, 0.02, h * 0.34, l * 0.68, Material.Trim, 0.066);
        _wall.Box(door, side, z, pane, 0.02, h * 0.26, l * 0.58, Material.GlassDark, 0.074);
        if (Fine) _wall.Box(door, side, _doorRear + 0.16, Maths.Lerp(low, high, 0.44), 0.03, 0.04, 0.16, Material.Trim, 0.075);
    }

    /// <summary>Windows of the troops, each with a port to shoot out of.</summary>
    private void DrawWindows(int side)
    {
        double y = Maths.Lerp(_floor, _roof, 0.74);
        foreach (double z in BodyKit.Spread(_doorRear - 0.4, _cabRear + 0.42, (int)Math.Max(2, Maths.Round((_doorRear - _cabRear) / 0.75))))
        {
            _wall.Box(Body, side, z, y, 0.04, 0.4, 0.5, Material.Trim, 0.012);
            _wall.Box(Body, side, z, y, 0.04, 0.29, 0.39, Material.GlassDark, 0.022);
            if (Fine) Kit.Tube(Body, [_wall.At(side, z, y - 0.3), _wall.At(side, z, y - 0.3, 0.05)], 0.06, Material.Mechanical, 8);
        }
    }

    /// <summary>A locker between the wheels, and a step below the door.</summary>
    private void DrawStep(int side)
    {
        double front = D.Wheelbase / 2 - Radius - 0.12, rear = -D.Wheelbase / 2 + Radius + 0.12, z = _doorFront - 0.45, x = side * (Half - 0.09);
        if (front - rear <= 0.7) return;
        Kit.Box(Body, new(side * (Half - 0.2), _floor - 0.17, (front + rear) / 2), 0.36, 0.34, front - rear - 0.1, Material.Paint, 0.03);
        if (Fine) foreach (double at in BodyKit.Spread(rear + 0.35, front - 0.35, 2)) Kit.Box(Body, new(side * (Half - 0.012), _floor - 0.17, at), 0.02, 0.24, 0.5, Material.Paint2);
        Kit.Box(Body, new(x, _floor - 0.62, z), 0.2, 0.04, 0.6, Material.Trim);
        foreach (double q in new[] { -0.24, 0.24 }) Kit.Box(Body, new(x, _floor - 0.47, z + q), 0.04, 0.3, 0.04, Material.Trim);
    }

    private void DrawLampsAndMirror(int side, char letter)
    {
        Lamp($"Headlight_{letter}", Body, new(side * (_halfHood + Half) * 0.5, _floor + 0.02, _hoodNose), 0.09, 1);
        Lamp($"Taillight_{letter}", Body, new(side * (Half - 0.14), _floor + 0.12, _cabRear), 0.05, -1, Material.LightTail);
        double z = _cabFront - 0.36;
        Kit.Box(Body, new(side * (Half + 0.06), _hood + 0.18, z), 0.05, 0.34, 0.03, Material.Trim);
        Kit.Box(Body, new(side * (Half - 0.02), _hood + 0.08, z), 0.2, 0.03, 0.03, Material.Trim);
        if (Fine) Kit.Box(Body, new(side * (Half + 0.06), _hood + 0.18, _cabFront - 0.378), 0.04, 0.29, 0.01, Material.Chrome);
        Kit.Box(Body, new(side * _halfHood * 0.6, _floor - 0.25, _nose - 0.08), 0.08, 0.16, 0.14, Material.Mechanical); // tow hook
        Kit.Box(Body, new(side * (Half - 0.09), _floor - 0.3, _cabRear + 0.12), 0.18, 0.42, 0.02, Material.Rubber); // mud flap
    }

    private void DrawHood()
    {
        Kit.Box(Body, new(0, Maths.Lerp(_floor, _hoodFront, 0.52), _hoodNose + 0.004), _halfHood * 1.5, (_hoodFront - _floor) * 0.7, 0.012, Material.Underbody);
        if (Fine) foreach (double y in BodyKit.Spread(_floor + 0.1, _hoodFront - 0.09, 5)) Kit.Box(Body, new(0, y, _hoodNose + 0.014), _halfHood * 1.5, 0.03, 0.02, Material.Paint);
        var lid = new Slope(Kit, new(_hoodNose, _hoodFront), new(_cabFront - 0.2, _hood + 0.03));
        if (Fine)
            foreach (int side in CarBuild.BothSides)
                for (int i = 0; i < 4; i++) lid.Box(side * _halfHood * 0.5, 0.25 + i * 0.09, _halfHood * 0.6, 0.05, 0.02, Material.Trim, 0.008);
        lid.Box(0, 0.4, 0.03, lid.Length * 0.7, 0.02, Material.Trim, 0.006);
    }

    private void DrawBackDoor()
    {
        double z = _cabRear, y = Maths.Lerp(_floor, _roof, 0.48), h = (_roof - _floor) * 0.84;
        string door = Kit.AddNode(new("Door_R", Body, new(0.42, Maths.Lerp(_floor, _roof, 0.5), z - 0.03)) { Part = "door", Hinge = new(Vec3.Up, -1.9) });
        Kit.Box(Body, new(0, y, z - 0.004), 0.86, h, 0.012, Material.Underbody);
        Kit.Box(door, new(0, y, z - 0.036), 0.82, h - 0.04, 0.05, Material.Paint);
        Kit.Box(door, new(0, y + h * 0.22, z - 0.066), 0.46, 0.34, 0.02, Material.Trim);
        Kit.Box(door, new(0, y + h * 0.22, z - 0.074), 0.36, 0.24, 0.02, Material.GlassDark);
        if (Fine) Kit.Box(door, new(-0.3, y - 0.05, z - 0.08), 0.05, 0.2, 0.03, Material.Trim);
        foreach (var (step, at) in new[] { (_floor - 0.22, z), (_floor - 0.5, z + 0.02) }) Kit.Box(Body, new(0, step, at), 0.7, 0.04, 0.2, Material.Trim); // ladder
        foreach (int side in CarBuild.BothSides) Kit.Box(Body, new(side * 0.33, _floor - 0.26, z + 0.06), 0.04, 0.54, 0.05, Material.Trim);
    }

    private void DrawRoofAndBack()
    {
        double pipe = -(Half + 0.06), z = _doorFront + 0.24;
        Kit.Tube(Body, [new(pipe, _floor + 0.5, z), new(pipe, _roof + 0.12, z), new(pipe, _roof + 0.2, _doorFront + 0.14)], 0.055, Material.Mechanical, 9);
        Kit.Box(Body, new(-(Half - 0.01), _floor + 0.62, z), 0.16, 0.04, 0.05, Material.Trim);
        foreach (double x in new[] { -0.62, 0.62 }) FuelCan(new(x * _halfRoof / 0.92, _floor + 0.55, _cabRear - 0.07));
        Aerial(Body, _halfRoof - 0.12, _roof, _cabRear + 0.3, 1.4);
        Aerial(Body, -_halfRoof + 0.12, _roof, _cabRear + 0.3, 1.4);
        Kit.Box(Body, new(0, _roof + 0.1, _cabRear + 0.75), _halfRoof, 0.2, 0.6, Material.Paint, 0.04); // air conditioning
        if (Fine) Kit.Box(Body, new(0, _roof + 0.12, _cabRear + 0.44), _halfRoof * 0.8, 0.1, 0.02, Material.Trim);
    }

    /// <summary>A ring in the roof with a wall of plates round it.</summary>
    private void DrawTurret()
    {
        const double r = 0.5;
        double z = Math.Min(_doorFront - 0.85, 0.1), foot = _roof + 0.05;
        AddTurret(new(0, _roof, z), Looking);
        Kit.Tube(Turret, [new(0, _roof - 0.02, z), new(0, _roof + 0.05, z)], r + 0.06, Material.Trim, 18);
        Kit.Tube(Turret, [new(0, _roof + 0.04, z), new(0, _roof + 0.056, z)], r * 0.86, Material.Underbody, 16);
        void Shield(double angle, double width, double away, double height)
        {
            double c = Math.Cos(angle), s = Math.Sin(angle);
            Kit.Box(Turret, new(s * away, foot + height / 2, z + c * away), width, height, 0.035, Material.Paint, frame: new(new(c, 0, -s), Vec3.Up, new(s, 0, c)));
        }
        foreach (int side in CarBuild.BothSides)
        {
            Shield(side * 0.62, 0.4, r + 0.08, 0.5);
            Shield(side * 1.5, 0.62, r + 0.02, 0.44);
        }
        Shield(0, 0.44, r + 0.1, 0.17);
        if (Near) Shield(Math.PI, 0.5, r, 0.34);
        AddGun(new(z + 0.42, foot + 0.3), z + 1.75, 0.022, (-0.6, 0.1), Aiming, Firing, 0.16);
        if (!Near) return;
        Kit.Box(Turret, new(0.16, foot + 0.26, z + 0.5), 0.15, 0.18, 0.24, Material.Paint2);
        foreach (int side in CarBuild.BothSides) Kit.Box(Gun, new(side * 0.05, foot + 0.3, z + 0.12), 0.03, 0.09, 0.05, Material.Trim);
    }
}
