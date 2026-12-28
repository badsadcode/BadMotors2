namespace BadMotors.Core;

/// <summary>A self-propelled gun: a tall turret at the back and a barrel longer than the car that tows your caravan.</summary>
internal sealed class SelfPropelledGun : ArmourKit
{
    private readonly CrawlerTracks _tracks;
    /// <summary>Half the width between the tracks and of the hull.</summary>
    private readonly double _between, _halfHull;
    /// <summary>Half the length of the tracks; then the tail, the nose and the top of the sloping front.</summary>
    private readonly double _end, _tail, _nose, _slopeTop;
    /// <summary>Height of the fenders, of the deck and of the turret's roof.</summary>
    private readonly double _fender, _deck, _roof;
    private readonly Slope _front;

    public SelfPropelledGun(BodyKit kit) : base(kit)
    {
        double shoe = Math.Min(D.Shoe!.Value, Half * 0.36);
        _tracks = new(Radius, D.Wheelbase, Half, shoe, Math.Min(D.Clearance, 2 * Radius - 0.3), RoadWheels: 7);
        _between = Half - shoe - 0.03;
        _halfHull = Half - 0.03;
        _end = D.Wheelbase / 2 + Radius;
        (_tail, _nose, _slopeTop) = (-_end - 0.35, _end + 0.3, _end - 1.35);
        _fender = 2 * Radius + 0.07;
        _deck = _fender + 0.5;
        _roof = Math.Max(D.Height, _deck + 1.15);
        _front = new(kit, new(_nose, _fender + 0.08), new(_slopeTop, _deck));
    }

    public Drawn Draw()
    {
        _tracks.Fit(Kit);
        double clear = _tracks.Clear, y = _fender;
        Kit.Plate(Body, [new(_tail, y - 0.1), new(_tail + 0.3, clear), new(_nose - 0.5, clear), new(_nose, y - 0.02), new(_nose, y + 0.02), new(_tail, y + 0.02)], -_between, _between, Material.Paint);
        Kit.Plate(Body, [new(_tail, y), new(_tail, _deck), new(_slopeTop, _deck), new(_nose, y + 0.08), new(_nose, y)], -_halfHull, _halfHull, Material.Paint);
        foreach (var (side, letter) in Sides) DrawFlank(side, letter);
        Kit.Box(Body, new(0, y - 0.02, _tail - 0.1), _between * 1.8, 0.5, 0.06, Material.Mechanical);
        if (Near) DrawFront();
        DrawTurret();
        double mass = RoundTo(28000 * (D.Width / 3.2) * (D.Wheelbase / 4.4), 500);
        return new(new("tracks", mass) { Gauge = _tracks.Gauge });
    }

    private void DrawFlank(int side, char letter)
    {
        double h = _halfHull, y = _fender, shoe = _tracks.Shoe;
        Kit.Box(Body, new(side * (Half - 0.005), y - 0.09, 0), 0.03, 0.3, D.Wheelbase + Radius, Material.Paint);
        if (!Near) return;
        Kit.Box(Body, new(side * (h - shoe / 2), y - 0.13, _end + 0.08), shoe * 0.94, 0.26, 0.02, Material.Rubber);
        var lamp = _front.At(0.14, 0.08);
        Lamp($"Headlight_{letter}", Body, new(side * h * 0.78, lamp.Y + 0.05, lamp.Z), 0.08, 1);
        if (Fine) LampGuard(side * h * 0.78, lamp.Y - 0.06, lamp.Z + 0.09);
        Lamp($"Taillight_{letter}", Body, new(side * (h - 0.12), y + 0.34, _tail), 0.045, -1, Material.LightTail);
        // The spade it digs in with, folded up behind, and the lock that holds the gun on the road.
        Kit.Box(Body, new(side * _between * 0.72, y + 0.06, _tail - 0.06), 0.1, 0.5, 0.12, Material.Mechanical);
        var foot = _front.At(0.72, 0.02);
        Kit.Tube(Body, [new(side * 0.34, foot.Y, foot.Z), new(side * 0.1, foot.Y + 0.12, foot.Z + 0.34)], 0.03, Material.Mechanical, 6);
        Kit.Tube(Body, [new(side * _between * 0.7, y - 0.1, _nose - 0.14), new(side * _between * 0.7, y - 0.02, _nose)], 0.04, Material.Mechanical, 6);
        if (Fine) foreach (double z in new[] { _slopeTop - 0.35, _slopeTop - 0.85 }) Kit.Box(Body, new(side * (h + 0.03), y + 0.3, z), 0.07, 0.22, 0.42, Material.Paint, 0.015);
    }

    private void DrawFront()
    {
        double h = _halfHull;
        _front.Box(-h * 0.45, 0.5, h * 0.7, _front.Length * 0.52, 0.04, Material.Paint, 0.015);
        if (Fine) for (int i = 0; i < 6; i++) _front.Box(-h * 0.45, 0.3 + i * 0.075, h * 0.6, 0.045, 0.03, Material.Trim, 0.036);
        Hatch("Hatch_Driver", Body, new(h * 0.55, _deck - 0.005, _slopeTop - 0.24), 0.24);
        if (Fine) Kit.Box(Body, new(h * 0.55, _deck + 0.03, _slopeTop + 0.02), 0.3, 0.09, 0.07, Material.GlassDark);
    }

    // ---------------------------------------------------------------- turret

    private void DrawTurret()
    {
        double z = Math.Max(_tail + 1.75, -D.Wheelbase * 0.2 - 0.2), w = Math.Min(1.36, _halfHull - 0.06);
        double front = z + 1.35, rear = Math.Max(_tail + 0.12, z - 1.75);
        AddTurret(new(0, _deck, z), [0, 0, 0.5, 0.5, 0.5, 0.5, 0.5, 0, 0]);
        Kit.Tube(Turret, [new(0, _deck - 0.02, z), new(0, _deck + 0.07, z)], Math.Min(1.25, w), Material.Trim, 22);
        // A wedge in front and a box behind, both leaning in by the same amount.
        double cut = 0.55 * w;
        (double X, double Z)[] outline = [(w, rear), (w, z + 0.35), (cut, front), (-cut, front), (-w, z + 0.35), (-w, rear)];
        Loft(Turret, outline, _deck + 0.06, Shrink(outline, 0.8, (rear + z) / 2), _roof);
        DrawGun(front);

        double x = 0.4 * w, hatch = z - 0.35;
        Kit.Tube(Turret, [new(x, _roof - 0.03, hatch), new(x, _roof + 0.13, hatch)], [0.38, 0.34], Material.Paint, 14); // cupola
        Hatch("Hatch_Commander", Turret, new(x, _roof + 0.13, hatch), 0.26);
        if (!Near) return;
        Hatch("Hatch_Loader", Turret, new(-0.38 * w, _roof - 0.005, hatch), 0.25);
        foreach (var (side, letter) in Sides) DrawTurretDoor(side, letter, w, z, rear);
        DrawOnTurret(x, w, z, rear);
    }

    private void DrawGun(double front)
    {
        double y = Maths.Lerp(_deck, _roof, 0.45), muzzle = Math.Max(Math.Max(front + 2.2, _nose + 0.6), D.Length + _tail - 0.13);
        string gun = AddGun(new(front - 0.25, y), muzzle, 0.082, (-0.95, 0.04), [0, 0, 0, -0.55, -0.8, -0.8, -0.55, 0, 0], Shots(5), 0.66);
        Kit.Tube(Barrel, [.. new[] { 0.42, 0.4, 0.06, 0.04 }.Select(back => new Vec3(0, y, muzzle - back))], [0.09, 0.15, 0.15, 0.1], Material.Paint, 12); // muzzle brake
        if (Near)
            foreach (int side in CarBuild.BothSides)
                foreach (double back in new[] { 0.31, 0.16 }) Kit.Box(Barrel, new(side * 0.125, y, muzzle - back), 0.07, 0.13, 0.07, Material.Underbody);
        if (Fine) foreach (int side in CarBuild.BothSides) Kit.Tube(gun, [new(side * 0.17, y + 0.13, front - 0.1), new(side * 0.17, y + 0.13, front + 0.75)], 0.05, Material.Mechanical, 8);
    }

    private void DrawTurretDoor(int side, char letter, double w, double z, double rear)
    {
        var wall = new LeaningWall(Kit, (w, _deck + 0.06), (w * 0.8, _roof));
        double high = _roof - _deck, y = _deck + high * 0.5, at = z - 0.35;
        string door = Kit.AddNode(new($"Door_T{letter}", Turret, wall.At(side, at + 0.35, y, 0.03)) { Part = "door", Hinge = new(Vec3.Up, -side * 1.6) });
        wall.Box(Turret, side, at, y, 0.012, high * 0.66, 0.7, Material.Underbody, 0.004);
        wall.Box(door, side, at, y, 0.045, high * 0.62, 0.66, Material.Paint, 0.034);
        if (Fine) wall.Box(door, side, at - 0.2, y, 0.03, 0.05, 0.16, Material.Trim, 0.07);
        wall.Box(Turret, side, (rear + at - 0.4) / 2 + 0.05, y + 0.05, 0.16, high * 0.4, Math.Max(0.3, at - 0.55 - rear), Material.Paint, 0.07, 0.03);
        for (int i = 0; i < (Fine ? 3 : 1); i++) // smoke
        {
            var from = wall.At(side, z + 0.3 - i * 0.12, y + high * 0.2);
            Kit.Tube(Turret, [from, from + new Vec3(side * 0.14, 0.1, 0.14)], 0.04, Material.Trim, 8);
        }
    }

    private void DrawOnTurret(double x, double w, double z, double rear)
    {
        double high = _roof - _deck, y = _deck + high * 0.4, gun = z - 0.35;
        Kit.Box(Turret, new(0, y, rear), w * 1.1, high * 0.5, 0.14, Material.Paint, 0.03);
        if (Fine) foreach (double q in new[] { -0.25, 0.25 }) Kit.Box(Turret, new(q * w, y, rear - 0.078), 0.4 * w, high * 0.36, 0.02, Material.Paint2);
        Kit.Tube(Turret, [new(x, _roof + 0.12, gun + 0.36), new(x, _roof + 0.32, gun + 0.38)], 0.022, Material.Trim, 6);
        Kit.Box(Turret, new(x, _roof + 0.36, gun + 0.42), 0.08, 0.11, 0.42, Material.Trim);
        Kit.Tube(Turret, [new(x, _roof + 0.37, gun + 0.6), new(x, _roof + 0.38, gun + 1.25)], 0.017, Material.Trim, 6);
        Sight(new(-0.45 * w, _roof + 0.08, z + 0.42), 0.26, 0.18, 0.24, 0.18, 0.1, 0.01, 0.125, 0.03);
        foreach (int side in CarBuild.BothSides) Aerial(Turret, side * 0.6 * w, _roof, rear + 0.45, 1.3);
    }
}
