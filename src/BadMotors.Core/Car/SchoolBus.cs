namespace BadMotors.Core;

/// <summary>
/// The nose of a lorry on a tall box. At a stop the sign swings out of the left flank and a gate out of the bumper, so that nobody walks where the driver can't see.
/// </summary>
internal sealed class SchoolBus : BusKit
{
    private const double Door = 0.94;
    /// <summary>Sign and gate over a working day: out at the stop, then back.</summary>
    private static readonly double[] Out = [0, 0, -1.5, -1.5, -1.5, -1.5, -1.5, 0];

    private readonly double _belt, _height, _top, _tip, _front, _frontAxle, _rearAxle;
    /// <summary>Half the width of the bonnet at the screen and at its tip, its height, and the top of the fenders.</summary>
    private readonly double _bonnetBack, _bonnetTip, _bonnetTop, _fender;
    private Bay[] _bays = [];
    private IReadOnlyList<double> _edges = [];

    private double Deck => Low;
    private double Tail => _edges[^1];
    private double Back(double x) => Tail - Bowed(x, 0.02);

    public SchoolBus(BodyKit kit) : base(kit)
    {
        _belt = Deck + 0.62;
        _height = D.Height = Math.Max(D.Height, _belt + 1.05);
        _top = _height - 0.56;
        _tip = Length / 2 - 0.1;
        _frontAxle = _tip - Math.Max(Opening + 0.2, D.FrontOverhang);
        _front = _frontAxle - Opening - 0.12;
        _rearAxle = Math.Max(_frontAxle - Math.Max(D.Wheelbase, Opening + HalfArch + 2.6), -Length / 2 + HalfArch + 0.5);
        (_bonnetBack, _bonnetTip, _bonnetTop, _fender) = (Half * 0.6, Half * 0.5, _belt - 0.07, Radius + Opening + 0.1);
    }

    public Drawn Draw()
    {
        var body = MakeBody();
        TwoAxles(_frontAxle, _rearAxle, 0.06, 1.25, (0.29, 0.27), gearbox: true);
        if (Opens)
        {
            Furnish(Kit, new(_edges, _bays, Deck, _top, _front - 0.3 - Door - 0.45, High: true));
            DriversPlace(_edges[0], Deck);
        }
        Bonnet();
        NoseEnd();
        if (Detail > 0) Outside();
        TailLamps(new(Half * 0.82, Low - 0.12, Back(Half * 0.82) - 0.006), 0.16);
        StopSign();
        Gate();
        Kit.Tube(Body, [new(-Half * 0.5, Skirt + 0.02, Tail + 0.4), new(-Half * 0.5, Skirt + 0.02, Tail - 0.06)], 0.045, Material.Mechanical, 8);
        return Finish(body.OpenEdges);
    }

    private BayBody MakeBody()
    {
        double between = _front - 0.3 - Door - (_rearAxle + HalfArch), behind = _rearAxle - HalfArch + Length / 2, pane = Math.Max(0.6, 7 / D.Windows!.Value), h = _height;
        int n = (int)Math.Max(2, Maths.Round(between / pane)), last = (int)Math.Max(1, Maths.Round((behind - 0.16) / pane));
        _bays =
        [
            new(0.14), .. TwoLeaves(Door), new(0.16), .. Bay.Row(n, between, BayKind.Window), Arch(_rearAxle, Half - 0.78),
            .. Bay.Row(last, behind - 0.16, behind > 0.7 ? BayKind.Window : BayKind.Wall), new(0.16),
        ];
        double[] noseLean = [0, 0, 0, 0.07, 0.08, 0.13, 0.2, 0.22], tailLean = [0, 0, 0, 0.02, 0.03, 0.08, 0.14, 0.16];
        var body = new BayBody(Kit, new()
        {
            Front = _front, Bays = _bays, Windows = (2, 3), DoorWindows = (1, 3), Lined = true, Inside = Material.Lining, Frame = 0.055, Doors = BayDoors.Pair, Paint = (_, _) => Material.Paint,
            Profile = [(Half - 0.01, Skirt), (Half, Low), (Half, _belt), (Half - 0.03, _top), (Half - 0.08, h - 0.3), (Half * 0.78, h - 0.12), (Half * 0.42, h - 0.025), (0, h)],
            Nose = new() { Cuts = [-1, -0.92, -0.5, 0, 0.5, 0.92, 1], Windows = [[1, 2], [3, 4]], Rows = (2, 3), Bow = 0.05, Rake = r => noseLean[r] },
            Tail = new() { Cuts = [-1, -0.86, -0.36, 0.36, 0.86, 1], Windows = [[1], [2], [3]], Bow = 0.02, Rake = r => tailLean[r] },
        });
        _edges = body.Edges;
        return body;
    }

    // ---------------------------------------------------------------- nose

    /// <summary>Top of a fender along its length.</summary>
    private double FenderTop(double z) =>
        Maths.Lerp(_fender + 0.02, _fender - 0.13, Math.Pow(Math.Max(0, (z - _frontAxle) / (_tip - _frontAxle)), 2)) + (z < _frontAxle ? (_frontAxle - z) / (_frontAxle - _front) * 0.06 : 0);

    /// <summary>A bonnet between two fenders, which are as deep as the wheels need.</summary>
    private void Bonnet()
    {
        Section Slice(double z, double w, double y) => new(z, [(0, Skirt + 0.12), (w - 0.04, Skirt + 0.12), (w, Skirt + 0.2), (w, y - 0.16), (w - 0.09, y - 0.04), (w * 0.45, y), (0, y + 0.015)]);
        HalfSkin.Pull(Kit, Body,
        [
            Slice(_front + 0.03, _bonnetBack, _bonnetTop), Slice(Maths.Lerp(_front, _tip, 0.55), Maths.Lerp(_bonnetBack, _bonnetTip, 0.5), _bonnetTop - 0.07),
            Slice(_tip - 0.1, _bonnetTip, _bonnetTop - 0.19), Slice(_tip, _bonnetTip - 0.05, _bonnetTop - 0.27),
        ], (_, row, _) => row < 1 ? Material.Underbody : Material.Paint, 40);

        int n = Detail switch { 0 => 4, 1 => 6, _ => 10 };
        double[] all = [_tip - 0.02, _tip - 0.16, .. Enumerable.Range(0, n + 1).Select(i => _frontAxle + Math.Cos((double)i / n * Math.PI) * Opening), _front + 0.01];
        double Underside(double z) => Math.Max(Skirt + 0.06, Math.Abs(z - _frontAxle) < Opening ? Radius + Math.Sqrt(Opening * Opening - Math.Pow(z - _frontAxle, 2)) : 0);
        double middle = (Half + _bonnetTip - 0.06) / 2, half = (Half - _bonnetTip + 0.06) / 2 - 0.01;
        BeamStation[] fender = [.. all.Where((z, i) => i == 0 || all[i - 1] - z > 0.004).Select((z, i) => new BeamStation(new(z, FenderTop(z) - (i > 0 ? 0 : 0.07)), new(z, Math.Min(Underside(z), FenderTop(z) - 0.03)), half))];
        foreach (int side in Workshop.BothSides) Kit.Beam(Body, fender, Material.Paint, side * middle);
    }

    private double BumperZ => _tip + 0.03;

    private void NoseEnd()
    {
        double y = Maths.Lerp(Skirt + 0.2, _bonnetTop - 0.3, 0.55), height = _bonnetTop - 0.36 - Skirt - 0.2, lamp = _fender - 0.27;
        string grille = Kit.AddNode(new("Grille", Body, new(0, y, _tip)) { Part = "grille" });
        Kit.Box(grille, new(0, y, _tip + 0.004), _bonnetTip * 1.6, height * 0.8, 0.03, Material.Trim);
        if (Fine) foreach (double q in BodyKit.Spread(-height * 0.32, height * 0.32, 5)) Kit.Box(grille, new(0, y + q, _tip + 0.024), _bonnetTip * 1.56, 0.035, 0.02, Material.Chrome);
        foreach (int side in Workshop.BothSides)
        {
            string part = $"Headlight_{Workshop.Letter(side)}";
            RoundLamp.Draw(Kit, part, new(side * Half * 0.76, lamp, _tip), 0.1, 1);
            if (Detail > 0) Kit.Box(part, new(side * Half * 0.76, lamp - 0.17, _tip - 0.005), 0.24, 0.07, 0.05, Material.LightIndicator);
        }
        Bumper(Kit, "Bumper_Front", Skirt + 0.12, _ => BumperZ, 1, BumperProfile(0.13), Material.Trim);
        Bumper(Kit, "Bumper_Rear", Skirt + 0.12, Back, -1, BumperProfile(0.13), Material.Trim);
        if (Fine) Kit.Box("Bumper_Front", new(Half * 0.3, Skirt + 0.12, BumperZ + 0.075), 0.5, 0.12, 0.012, Material.Plate);
    }

    // ---------------------------------------------------------------- outside

    /// <summary>Black rails along the flanks, the lamps on the edge of the roof, the door at the back, hatches and mirrors.</summary>
    private void Outside()
    {
        Strips(_bays, _edges, [Low + 0.04, _belt - 0.05], 0.06, Material.Trim);
        Strips(_bays, _edges, [Maths.Lerp(Skirt, Low, 0.35)], 0.06, Material.Trim, overWheels: false);
        double warning = Maths.Lerp(_top, _height - 0.3, 0.62);
        foreach (var (way, z) in new[] { (1, _front), (-1, Tail) })
            foreach (int side in Workshop.BothSides)
                foreach (var (material, u) in new[] { (Material.LightTail, 0.72), (Material.LightIndicator, 0.5) })
                {
                    Vec3 at = new(side * Half * u, warning, z - way * 0.05);
                    Kit.Box(Body, at with { Z = at.Z - way * 0.02 }, 0.24, 0.23, 0.1, Material.Trim);
                    Kit.Tube(Body, [at, at with { Z = at.Z + way * 0.07 }], [0.085, 0.07], material, 10);
                }

        double w = Half * 0.4, back = Back(0) - 0.006;
        foreach (int side in Workshop.BothSides) Kit.Box(Body, new(side * w, Maths.Lerp(Skirt + 0.3, _top, 0.5), back), 0.022, _top - Skirt - 0.2, 0.02, Material.Trim);
        Kit.Box(Body, new(0, Skirt + 0.31, back), w * 2, 0.022, 0.02, Material.Trim);
        Kit.Box(Body, new(w * 0.72, Deck + 0.38, back - 0.02), 0.2, 0.05, 0.04, Material.Chrome);
        Kit.Box(Body, new(0, Deck + 0.12, back), 0.5, 0.12, 0.014, Material.Plate);
        foreach (double t in new[] { 0.25, 0.75 }) Kit.Box(Body, new(0, _height, Maths.Lerp(_front, Tail, t)), 0.7, 0.1, 0.7, Material.Paint, 0.03);
        foreach (int side in Workshop.BothSides) Mirror(side);
        if (!Fine) return;
        foreach (int side in Workshop.BothSides) // wipers
        {
            double x = side * Half * 0.4;
            Kit.Tube(Body, [new(x - 0.2 * side, _belt + 0.03, _front + 0.05), new(x + 0.14 * side, _belt + 0.4, _front + 0.01)], 0.011, Material.Trim, 4);
        }
    }

    private void Mirror(int side)
    {
        string part = Kit.AddNode(new($"Mirror_{Workshop.Letter(side)}", Body, new(side * Half, _belt, _front)) { Part = "mirror" });
        Vec3 glass = new(side * (Half + 0.24), _belt + 0.3, _front + 0.2);
        Kit.Tube(part, [new(side * Half * 0.97, _belt + 0.02, _front - 0.05), glass with { Y = _belt + 0.04 }, glass with { Y = _belt + 0.56 }, new(side * Half * 0.96, _belt + 0.62, _front - 0.1)], 0.014, Material.Trim, 5);
        Kit.Box(part, glass, 0.2, 0.4, 0.05, Material.Trim, 0.015);
        Kit.Box(part, glass with { Z = glass.Z - 0.027 }, 0.17, 0.36, 0.004, Material.Chrome);
        if (!Fine) return;
        Vec3 round = new(side * Half * 0.82, _fender + 0.36, _tip - 0.12); // one on the fender, to see who's in front of the bumper
        Kit.Tube(part, [new(round.X, FenderTop(_tip - 0.2) - 0.02, _tip - 0.2), round], 0.012, Material.Trim, 5);
        Kit.Tube(part, [round with { Z = round.Z - 0.03 }, round, round with { Z = round.Z + 0.03 }], [0.1, 0.085, 0.03], Material.Chrome, 10);
    }

    // ---------------------------------------------------------------- at the stop

    /// <summary>S, T, O and P as bars on a letter one unit high: middle, width and height.</summary>
    private static readonly (double X, double Y, double Width, double Height)[][] StopLetters =
    [
        [(0, 0.42, 0.5, 0.16), (0, 0, 0.5, 0.16), (0, -0.42, 0.5, 0.16), (-0.17, 0.21, 0.16, 0.3), (0.17, -0.21, 0.16, 0.3)],
        [(0, 0.42, 0.54, 0.16), (0, -0.08, 0.16, 0.84)],
        [(0, 0.42, 0.5, 0.16), (0, -0.42, 0.5, 0.16), (-0.17, 0, 0.16, 0.7), (0.17, 0, 0.16, 0.7)],
        [(-0.17, -0.08, 0.16, 0.84), (0, 0.42, 0.5, 0.16), (0, 0, 0.5, 0.16), (0.17, 0.21, 0.16, 0.3)],
    ];

    private void StopSign()
    {
        const double radius = 0.24;
        double z = _edges[4] - 0.12, y = _belt - 0.36, x = Half + 0.075, middle = z - 0.1 - radius;
        string sign = Kit.AddNode(new("Stop_Sign", Body, new(x, y, z)) { Part = "stop sign", Joint = new(Vec3.Up, -1.5, 0), Cycle = Out });
        Side[] Octagon(double r) => [.. Enumerable.Range(0, 8).Select(i =>
        {
            double a = (i + 0.5) / 8 * Math.PI * 2;
            return new Side(middle + Math.Cos(a) * r, y + Math.Sin(a) * r);
        })];
        Kit.Box(Body, new(Half + 0.03, y, z + 0.02), 0.07, 0.3, 0.07, Material.Trim);
        Kit.Plate(sign, Octagon(radius), x - 0.012, x + 0.012, Material.Plate);
        Kit.Plate(sign, Octagon(radius * 0.92), x - 0.015, x + 0.015, Material.LightTail);
        Kit.Box(sign, new(x, y, z - 0.06), 0.02, 0.2, 0.14, Material.Trim);
        if (!Fine) return;
        const double size = 0.15;
        foreach (int side in Workshop.BothSides)
            foreach (var (i, letter) in StopLetters.Index())
                foreach (var bar in letter)
                    Kit.Box(sign, new(x + side * 0.0165, y + bar.Y * size, middle - side * ((i - 1.5) * 0.098 + bar.X * size)), 0.005, bar.Height * size, bar.Width * size, Material.Plate);
    }

    private void Gate()
    {
        double z = BumperZ + 0.115, x = -Half * 0.9, y = Skirt + 0.2;
        string gate = Kit.AddNode(new("Gate", Body, new(x, y, z)) { Part = "crossing gate", Joint = new(Vec3.Up, -1.5, 0), Cycle = Out });
        Kit.Box(Body, new(x, y, z - 0.035), 0.1, 0.16, 0.07, Material.Trim);
        Kit.Tube(gate, [new(x, y, z + 0.02), new(x + Half * 1.7, y, z + 0.02)], 0.02, Material.LightIndicator, 6);
    }
}
