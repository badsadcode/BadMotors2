namespace BadMotors.Core;

/// <summary>A tank: six road wheels a side, a slanted hull, a turret that turns all the way round. The length slider stretches the gun.</summary>
internal sealed class BattleTank : ArmourKit
{
    private readonly CrawlerTracks _tracks;
    /// <summary>Half the width between the tracks.</summary>
    private readonly double _between;
    /// <summary>Half the length of the tracks; then the back, the foot of the turret's deck and the nose, as Z.</summary>
    private readonly double _end, _rear, _glacis, _nose;
    /// <summary>Height of the fenders, of the deck and of the turret's roof with its cupola.</summary>
    private readonly double _fender, _deck, _top;
    /// <summary>How steeply the front falls.</summary>
    private readonly double _fall;

    public BattleTank(BodyKit kit) : base(kit)
    {
        double shoe = Math.Min(D.Shoe!.Value, Half * 0.42);
        _tracks = new(Radius, D.Wheelbase, Half, shoe, Math.Min(D.Clearance, 2 * Radius - 0.3), RoadWheels: 6);
        _between = Half - shoe - 0.03;
        _end = D.Wheelbase / 2 + Radius;
        _fender = 2 * Radius + 0.07;
        _deck = Math.Max(_fender + 0.34, D.Height * 0.57);
        (_rear, _glacis, _nose) = (-_end - 0.42, _end - 1.1, _end + 0.35);
        _top = Math.Max(D.Height, _deck + 0.8);
        _fall = (_deck - _fender) / (_end + 0.08 - _glacis);
    }

    /// <summary>A height above the sloping front.</summary>
    private double OnFront(double z, double up = 0.02) => _deck - _fall * (z - _glacis) + up;

    public Drawn Draw()
    {
        _tracks.Fit(Kit);
        DrawHull();
        foreach (var (side, letter) in Sides) DrawFlank(side, letter);
        if (Near) DrawDeck();
        DrawTurret();
        double mass = RoundTo(38000 * (D.Width / 3.3) * (D.Wheelbase / 4.2), 500);
        return new(new("tracks", mass) { Gauge = _tracks.Gauge });
    }

    private void DrawHull()
    {
        double clear = _tracks.Clear, nose = _deck - _fall * (_nose - _glacis);
        Kit.Plate(Body, [new(_rear, _fender - 0.18), new(_rear + 0.3, clear), new(_nose - 0.5, clear), new(_nose, _fender - 0.13), new(_glacis, _fender + 0.02), new(_rear, _fender + 0.02)], -_between, _between, Material.Paint);
        Kit.Plate(Body, [new(_rear, _fender), new(_rear + 0.06, _deck), new(_glacis, _deck), new(_end + 0.08, _fender)], -Half + 0.03, Half - 0.03, Material.Paint);
        double low = Math.Min(_fender, nose) - 0.14;
        Kit.Plate(Body, [new(_glacis, _deck - 0.002), new(_nose, nose - 0.002), new(_nose, low), new(_glacis, low)], -_between, _between, Material.Paint);
    }

    /// <summary>Skirts, boxes, lamps and a fuel drum on one side.</summary>
    private void DrawFlank(int side, char letter)
    {
        double rear = -D.Wheelbase / 2 - 0.1, front = D.Wheelbase / 2 + 0.1, length = (front - rear) / 5, shoe = _tracks.Shoe;
        double x = side * (Half - 0.005), y = _fender - 0.12;
        if (!Near)
        {
            Kit.Box(Body, new(x, y, 0), 0.03, 0.36, front - rear, Material.Paint);
            return;
        }
        for (int i = 0; i < 5; i++) Kit.Box(Body, new(x, y, rear + (i + 0.5) * length), 0.03, 0.36, length - 0.025, Material.Paint);
        Kit.Box(Body, new(side * (Half - shoe / 2), _fender - 0.12, _end + 0.09), shoe * 0.96, 0.24, 0.02, Material.Rubber);
        Kit.Box(Body, new(side * (Half - shoe / 2), _fender - 0.14, _rear + 0.02), shoe * 0.96, 0.28, 0.02, Material.Rubber);
        foreach (var (z, l) in new[] { (-0.9, 1.0), (0.25, 0.85) }) Kit.Box(Body, new(side * (Half - 0.2), _deck + 0.09, z), 0.32, 0.18, l, Material.Paint, 0.03);

        double lamp = _nose - 0.42;
        Lamp($"Headlight_{letter}", Body, new(side * (_between - 0.12), OnFront(lamp, 0.1), lamp), 0.07, 1);
        if (Fine)
        {
            double low = OnFront(_nose - 0.5, 0), high = OnFront(_nose - 0.3, 0.2), z0 = _nose - 0.5, z1 = _nose - 0.34;
            Kit.Tube(Body, [new(side * (_between - 0.24), low, z0), new(side * (_between - 0.24), high, z1), new(side * _between, high, z1), new(side * _between, low, z0)], 0.012, Material.Trim, 5);
        }
        Lamp($"Taillight_{letter}", Body, new(side * (Half - 0.2), _fender + 0.16, _rear + 0.01), 0.045, -1, Material.LightTail);
        Kit.Tube(Body, [new(side * 0.42, _fender + 0.08, _rear - 0.2), new(side * (Half - 0.12), _fender + 0.08, _rear - 0.2)], 0.17, Material.Paint, 12); // a drum of fuel
        if (Fine) foreach (double at in new[] { 0.6, Half - 0.3 }) Kit.Box(Body, new(side * at, _fender + 0.08, _rear - 0.19), 0.05, 0.37, 0.37, Material.Trim);
        double hook = side * (_between - 0.2);
        Kit.Tube(Body, [new(hook, OnFront(_nose - 0.12, -0.02), _nose - 0.12), new(hook, OnFront(_nose - 0.12, 0.08), _nose - 0.04)], 0.045, Material.Mechanical, 6);
    }

    private void DrawDeck()
    {
        foreach (double x in new[] { -0.5, 0.5 }) Louvres(x, _deck, (_rear + 0.3, _rear + 1.2), 0.8, 0.78, BodyKit.Spread(_rear + 0.34, _rear + 1.16, 7), 0.05);
        Hatch("Hatch_Driver", Body, new(0, _deck - 0.005, _glacis - 0.26), 0.24);
        if (!Fine) return;
        double a = Math.Atan(_fall), c = Math.Cos(a), s = Math.Sin(a);
        for (int i = 0; i < 5; i++) // spare links on the nose
            Kit.Box(Body, new(Maths.Lerp(-0.6, 0.6, i / 4.0), OnFront(_glacis + 0.55), _glacis + 0.55), 0.26, 0.09, 0.24, Material.Mechanical, frame: new(Vec3.Right, new(0, c, s), new(0, -s, c)));
    }

    // ---------------------------------------------------------------- turret

    /// <summary>Where it turns, as Z.</summary>
    private const double Middle = -0.1;

    private void DrawTurret()
    {
        AddTurret(new(0, _deck, Middle), [0, 0, 0.9, 0.9, 0.9, -0.6, -0.6, -0.6, 0]);
        double w = Math.Min(1.22, Half - 0.28) / 1.22, roof = _top - 0.28, centre = Middle - 0.2;
        double Up(double t) => Maths.Lerp(_deck, roof, t);
        (double X, double Z)[] shape = [(0.5, 1.2), (1.12, 0.45), (1.18, -0.6), (0.78, -1.35), (-0.78, -1.35), (-1.18, -0.6), (-1.12, 0.45), (-0.5, 1.2)];
        (double X, double Z)[] outline = [.. shape.Select(p => (p.X * w, Middle + p.Z))];
        Kit.Tube(Turret, [new(0, _deck - 0.03, Middle), new(0, _deck + 0.05, Middle)], 0.98 * w, Material.Trim, 20);
        Loft(Turret, Shrink(outline, 0.9, centre), _deck + 0.04, outline, Up(0.32));
        Loft(Turret, outline, Up(0.32), Shrink(outline, 0.72, centre), roof);
        AddGun(new(Middle + 1.02, Up(0.5)), Math.Max(_nose + 0.5, D.Length + _rear - 0.36), 0.075, (-0.35, 0.1), [0, 0, -0.1, -0.24, -0.24, -0.06, -0.06, -0.06, 0], Shots(4, 7), 0.62);

        double x = -0.42 * w, z = Middle - 0.35;
        Kit.Tube(Turret, [new(x, roof - 0.02, z), new(x, roof + 0.16, z)], [0.4, 0.36], Material.Paint, 14); // cupola
        Hatch("Hatch_Commander", Turret, new(x, roof + 0.16, z), 0.27);
        Hatch("Hatch_Loader", Turret, new(0.42 * w, roof, z), 0.25);
        if (!Near) return;

        if (Fine)
            for (int i = 0; i < 6; i++)
            {
                double a = -1.2 + i * 0.48;
                Kit.Box(Turret, new(x + Math.Sin(a) * 0.36, roof + 0.08, z + Math.Cos(a) * 0.36), 0.1, 0.07, 0.07, Material.GlassDark);
            }
        Sight(new(0.4 * w, roof + 0.09, Middle + 0.32), 0.26, 0.2, 0.26, 0.18, 0.11, 0.01, 0.135, 0.03);
        RoofGun(0.42 * w, roof, z, 0.018, 0.75);
        Kit.Box(Turret, new(0.42 * w - 0.12, roof + 0.22, z + 0.42), 0.14, 0.16, 0.2, Material.Paint2);
        foreach (int side in CarBuild.BothSides)
        {
            for (int i = 0; i < (Fine ? 4 : 2); i++) // smoke
                Kit.Tube(Turret, [new(side * (0.98 - i * 0.1) * w, Up(0.52), Middle + 0.72 + i * 0.1), new(side * (1.02 - i * 0.09) * w, Up(0.52) + 0.09, Middle + 0.92 + i * 0.1)], 0.04, Material.Trim, 8);
            Kit.Box(Turret, new(side * 1.13 * w, Up(0.34), Middle - 0.25), 0.16, 0.24, 0.8, Material.Paint, 0.03);
            Kit.Tube(Turret, [new(side * 0.55 * w, roof - 0.05, Middle - 1.0), new(side * 0.56 * w, roof + 0.12, Middle - 1.0), new(side * 0.6 * w, roof + 1.15, Middle - 1.2)], [0.02, 0.012, 0.005], Material.Trim, 4);
        }
        DrawBasket(w, Up(0.32));
    }

    /// <summary>A basket behind the turret, with a rolled canvas in it.</summary>
    private void DrawBasket(double w, double y)
    {
        double back = Middle - 1.62, front = Middle - 1.3, x = 0.72 * w;
        foreach (double h in new[] { y - 0.1, y + 0.22 }) Kit.Tube(Turret, [new(-x, h, front), new(-x, h, back), new(x, h, back), new(x, h, front)], 0.016, Material.Trim, 5);
        Kit.Box(Turret, new(0, y - 0.09, Middle - 1.46), 1.42 * w, 0.02, 0.32, Material.Trim);
        Kit.Tube(Turret, [new(-0.6 * w, y + 0.05, Middle - 1.47), new(0.6 * w, y + 0.05, Middle - 1.47)], 0.12, Material.Canvas, 10);
        if (Fine) foreach (double at in BodyKit.Spread(-x, x, 6)) Kit.Box(Turret, new(at, y + 0.06, back), 0.02, 0.32, 0.02, Material.Trim);
    }
}
