namespace BadMotors.Core;

/// <summary>The high one for long roads. Between the axles every bay has a hold, dug into the skin, behind a flap that swings up.</summary>
internal sealed class TouringCoach : BusKit
{
    private const double Nose = 0.2, Bow = 0.12;
    private readonly double _deck, _belt, _height, _top, _front, _frontAxle, _rearAxle, _lamps;
    private Bay[] _bays = [];
    private IReadOnlyList<double> _edges = [];

    private double Tail => _edges[^1];
    private double Face(double x) => _front + Bowed(x, Bow);
    private double Back(double x) => Tail - Bowed(x, 0.05);
    /// <summary>Room behind the rear wheels.</summary>
    private double Behind => _rearAxle - HalfArch + Length / 2;

    public TouringCoach(BodyKit kit) : base(kit)
    {
        _deck = Low + 0.1;
        _belt = _deck + 0.56;
        _height = D.Height = Math.Max(D.Height, _belt + 1.2);
        _top = _height - 0.56;
        _front = Length / 2 - 0.12;
        _frontAxle = Length / 2 - Math.Max(Nose + 1.4 + HalfArch, D.FrontOverhang);
        _rearAxle = Math.Max(_frontAxle - Math.Max(D.Wheelbase, HalfArch * 2 + 2), -Length / 2 + HalfArch + 0.9);
        _lamps = Maths.Lerp(Skirt, Low, 0.6);
    }

    public Drawn Draw()
    {
        var body = MakeBody();
        TwoAxles(_frontAxle, _rearAxle, 0.06, 1.25, (0.29, 0.27), gearbox: true);
        if (Detail > 0) Flaps();
        if (Opens)
        {
            Luggage();
            Furnish(Kit, new(_edges, _bays, _deck, _top, _frontAxle + HalfArch - 0.35, High: true));
            DriversPlace(_edges[0], _deck);
        }
        NoseEnd();
        if (Detail > 0) foreach (int side in Workshop.BothSides) Mirror(side);
        TailAndRoof();
        return Finish(body.OpenEdges);
    }

    private BayBody MakeBody()
    {
        double ahead = Length / 2 - Nose - _frontAxle - HalfArch, between = _frontAxle - _rearAxle - HalfArch * 2, door = Math.Min(0.95, ahead - 0.42), rest = ahead - 0.3 - door, h = _height;
        int n = (int)Math.Max(2, Math.Min(Maths.Round(D.Windows!.Value) - 1, Math.Floor(between / 0.7)));
        _bays =
        [
            new(Nose - 0.12) { Scale = 0.96 }, new(0.3), new(door, BayKind.Window, BayKind.Door), new(rest, rest > 0.4 ? BayKind.Window : BayKind.Wall), Arch(_frontAxle, Half - 0.66),
            .. Bay.Row(n, between, BayKind.Window).Select(b => b with { Hold = Half * 0.72 }), Arch(_rearAxle, Half - 0.78), new(Behind - 0.16, BayKind.Window), new(0.16),
        ];
        double[] noseLean = [0.04, 0, 0.07, 0.36, 0.5, 0.68, 0.86, 0.92], tailLean = [0.03, 0, 0.02, 0.1, 0.16, 0.26, 0.36, 0.38];
        var body = new BayBody(Kit, new()
        {
            Front = _front, Bays = _bays, Windows = (2, 3), DoorWindows = (1, 3), Lined = true, Inside = Material.Lining, Frame = 0.04, Doors = BayDoors.Hinged,
            Profile = [(Half - 0.02, Skirt), (Half, Low), (Half, _belt), (Half - 0.05, _top), (Half - 0.1, h - 0.27), (Half * 0.8, h - 0.09), (Half * 0.42, h - 0.015), (0, h)],
            Paint = (row, _) => row < 1 ? Material.Paint2 : Material.Paint,
            Nose = new() { Cuts = [-1, -0.93, 0, 0.93, 1], Windows = [[1, 2]], Rows = (1, 3), Bow = Bow, Rake = r => noseLean[r] },
            Tail = new() { Scale = 0.97, Cuts = [-1, -0.76, 0.76, 1], Windows = [[1]], Bow = 0.05, Rake = r => tailLean[r] },
        });
        _edges = body.Edges;
        return body;
    }

    /// <summary>The bays with a hold: number, middle and length.</summary>
    private IEnumerable<(int Bay, double Z, double Length)> Holds() =>
        _bays.Index().Where(b => b.Item.Hold != 0).Select(b => (b.Index, (_edges[b.Index] + _edges[b.Index + 1]) / 2, _edges[b.Index] - _edges[b.Index + 1]));

    private void Flaps()
    {
        double bottom = Skirt + 0.03, top = Low - 0.03;
        foreach (var (bay, z, length) in Holds())
            foreach (int side in Workshop.BothSides)
            {
                double width = length - 0.05;
                string part = Kit.AddNode(new($"Flap_{bay - 4}{Workshop.Letter(side)}", Body, new(side * Half, top, z)) { Part = "luggage flap", Hinge = new(new(0, 0, 1), side * 1.45) });
                if (Opens) Kit.AddSpace(new(Body, new(side * Half * 0.64, Skirt, z), Half * 0.72, Low - Skirt, width) { Kind = "trunk", Doors = [part] });
                Kit.Box(part, new(side * (Half + 0.004), (bottom + top) / 2, z), 0.032, top - bottom, width, Material.Paint2);
                if (Fine) Kit.Box(part, new(side * (Half + 0.024), bottom + 0.1, z), 0.012, 0.035, 0.16, Material.Trim);
            }
    }

    /// <summary>Somebody's bags, in every other hold.</summary>
    private void Luggage()
    {
        string bags = Kit.AddNode(new("Luggage", Body, new(0, Skirt, 0)) { Part = "cargo" });
        foreach (var (bay, z, _) in Holds())
        {
            if (bay % 2 == 0) continue;
            foreach (int side in Workshop.BothSides)
                foreach (var (material, height, length, off) in new[] { (Material.Seat, 0.42, 0.5, 0.17), (Material.Cargo, 0.3, 0.36, -0.27) })
                    Kit.Box(bags, new(side * (Half - 0.36), Skirt + 0.07 + height / 2, z + off), 0.3, height, length * Math.Min(1, _bays[bay].Length), material, Fine ? 0.03 : 0);
        }
    }

    private void NoseEnd()
    {
        Bumper(Kit, "Bumper_Front", Skirt + 0.14, Face, 1, BumperProfile(0.13), Material.Paint2);
        Bumper(Kit, "Bumper_Rear", Skirt + 0.14, Back, -1, BumperProfile(0.13), Material.Paint2);
        foreach (int side in Workshop.BothSides)
        {
            string part = $"Headlight_{Workshop.Letter(side)}";
            RoundLamp.Draw(Kit, part, new(side * Half * 0.78, _lamps, Face(Half * 0.78) + 0.01), 0.1, 1);
            if (Detail == 0) continue;
            RoundLamp.Draw(Kit, part, new(side * Half * 0.58, _lamps, Face(Half * 0.58) + 0.01), 0.085, 1);
            Kit.Box(part, new(side * Half * 0.68, _lamps - 0.17, Face(Half * 0.68)), 0.4, 0.05, 0.05, Material.LightIndicator);
        }
        Kit.Box(Body, new(0, _lamps, Face(0) - 0.02), Half * 0.8, 0.2, 0.06, Material.Trim, 0.02);
        if (!Fine) return;
        foreach (double q in new[] { -0.05, 0.05 }) Kit.Box(Body, new(0, _lamps + q, Face(0) + 0.012), Half * 0.74, 0.022, 0.014, Material.Chrome);
        Kit.Box("Bumper_Front", new(0, Skirt + 0.14, Face(0) + 0.075), 0.5, 0.12, 0.012, Material.Plate);
    }

    /// <summary>It hangs down like an ear. There's a wiper beside it.</summary>
    private void Mirror(int side)
    {
        string part = Kit.AddNode(new($"Mirror_{Workshop.Letter(side)}", Body, new(side * Half * 0.86, _top, _front - 0.36)) { Part = "mirror" });
        Vec3 glass = new(side * (Half + 0.1), _top - 0.42, _front + 0.26);
        Kit.Tube(part, [new(side * Half * 0.86, _top + 0.04, _front - 0.36), new(side * (Half + 0.02), _top + 0.06, _front + 0.1), glass with { Y = _top - 0.06 }, glass with { Y = _top - 0.2 }], 0.028, Material.Trim, 6);
        Kit.Box(part, glass, 0.22, 0.46, 0.09, Material.Trim, 0.03);
        Kit.Box(part, glass with { Z = glass.Z - 0.047 }, 0.18, 0.4, 0.004, Material.Chrome);
        if (!Fine) return;
        double wiper = side * Half * 0.44;
        Kit.Tube(Body, [new(wiper - 0.34 * side, Low + 0.02, Face(wiper) + 0.012), new(wiper + 0.16 * side, Low + 0.5, Face(wiper) - 0.02)], 0.012, Material.Trim, 4);
    }

    private void TailAndRoof()
    {
        TailLamps(new(Half * 0.86, Low - 0.02, Back(Half * 0.86) - 0.006), 0.17);
        if (Detail > 0)
        {
            Kit.Box(Body, new(0, _lamps, Back(0) - 0.004), Half * 1.1, 0.46, 0.03, Material.Trim);
            if (Fine) foreach (double q in BodyKit.Spread(-0.17, 0.17, 6)) Kit.Box(Body, new(0, _lamps + q, Back(0) - 0.024), Half * 1.05, 0.03, 0.02, Material.Paint2);
            Kit.Box(Body, new(0, Low + 0.14, Back(0) - 0.002), 0.5, 0.12, 0.014, Material.Plate);
            double grille = _rearAxle - HalfArch - 0.1 - (Behind - 0.3) / 2;
            if (Behind > 0.9) foreach (int side in Workshop.BothSides) Kit.Box(Body, new(side * (Half - 0.004), _lamps, grille), 0.03, 0.36, Behind - 0.5, Material.Trim);
            Strips(_bays, _edges, [Low + 0.03], 0.035, Material.Chrome);
        }
        Kit.Box(Body, new(0, _height + 0.05, Maths.Lerp(_front, Tail, 0.55)), Half * 1.15, 0.2, Math.Min(2.4, Length * 0.2), Material.Paint, 0.07);
        if (Detail > 0) foreach (double t in new[] { 0.2, 0.82 }) Kit.Box(Body, new(0, _height, Maths.Lerp(_front, Tail, t)), 0.72, 0.08, 0.72, Material.Paint, 0.025);
        Kit.Tube(Body, [new(-Half * 0.5, Skirt + 0.02, Tail + 0.4), new(-Half * 0.5, Skirt + 0.02, Tail - 0.04)], 0.05, Material.Mechanical, 8);
    }
}
