namespace BadMotors.Core;

/// <summary>The big American motorhome, as long as a bus. One of its rooms slides out of the left flank.</summary>
internal sealed class AmericanMotorhome : BusKit
{
    private readonly double _height, _stripe, _belt, _top, _deck, _front, _frontAxle, _rearAxle, _lamps;
    /// <summary>The bays between the axles are drawn for a room of 4.9 metres; this stretches them to fit.</summary>
    private readonly double _stretch;
    private IReadOnlyList<double> _edges = [];

    private double Tail => _edges[^1];
    private double Face(double x) => _front + Bowed(x, 0.12);
    private double Back(double x) => Tail - Bowed(x, 0.04);

    public AmericanMotorhome(BodyKit kit) : base(kit)
    {
        _height = D.Height;
        _stripe = Low + 0.24;
        _belt = _stripe + 0.19;
        _top = Math.Min(_belt + 0.95, _height - 0.42);
        _deck = Radius + Opening + 0.05;
        _front = Length / 2 - 0.08;
        _frontAxle = Length / 2 - Math.Max(0.45 + HalfArch, D.FrontOverhang);
        _rearAxle = Math.Max(_frontAxle - Math.Max(D.Wheelbase, HalfArch * 2 + 2.4), -Length / 2 + HalfArch + 0.5);
        _stretch = (_frontAxle - _rearAxle - HalfArch * 2) / 4.9;
        _lamps = Maths.Lerp(Skirt, Low, 0.68);
    }

    public Drawn Draw()
    {
        var body = MakeBody();
        TwoAxles(_frontAxle, _rearAxle, 0.07, 1.25, (0.28, 0.26), gearbox: false);
        SlidingRoom();
        if (Opens)
        {
            Kit.Slab(Body, (-Half + 0.09, Half - 0.09), (_deck - 0.04, _deck), (Tail + 0.12, _front - 0.3), Material.WoodPale);
            FrontSeats();
            Furniture();
        }
        NoseEnd();
        if (Detail > 0) foreach (int side in Workshop.BothSides) Mirror(side);
        TailLampsUpRight();
        if (Detail > 0) RoofAndLockers();
        Kit.Tube(Body, [new(-Half * 0.5, Skirt, Tail + 0.4), new(-Half * 0.5, Skirt, Tail - 0.08)], 0.05, Material.Mechanical, 8);
        Campers.Awning(Kit, new(-Half, _height - 0.24, 0), _edges[3], _edges[9]);
        return Finish(body.OpenEdges);
    }

    private BayBody MakeBody()
    {
        double ahead = _front - _frontAxle - HalfArch, behind = _rearAxle - HalfArch + Length / 2, q = _stretch, h = _height;
        double[] noseLean = [0.06, 0, 0.0, 0.02, 0.2, 0.34, 0.5, 0.58], tailLean = [0.05, 0, 0, 0, 0.02, 0.08, 0.18, 0.22];
        var body = new BayBody(Kit, new()
        {
            Front = _front, Windows = (3, 4), DoorWindows = (3, 4), Lined = true, Inside = Material.Lining, Frame = 0.045, Doors = BayDoors.Hinged,
            Profile = [(Half - 0.05, Skirt), (Half, Low), (Half, _stripe), (Half, _belt), (Half, _top), (Half - 0.03, h - 0.2), (Half - 0.16, h - 0.05), (0, h)],
            Bays =
            [
                new(0.12) { Scale = 0.96 }, new(ahead - 0.12, BayKind.Window), Arch(_frontAxle, Half - 0.66), new(0.3 * q), new(0.8 * q, BayKind.Wall, BayKind.Door), new(0.2 * q),
                new(1.4 * q, BayKind.Wall, BayKind.Window), new(0.6 * q), new(1.2 * q, BayKind.Window), new(0.4 * q), Arch(_rearAxle, Half - 0.78, BayKind.Window, BayKind.Wall),
                new(0.2), new(behind - 0.45, behind > 1.1 ? BayKind.Window : BayKind.Wall), new(0.25),
            ],
            Paint = (row, _) => row is 0 or 2 ? Material.Paint2 : Material.Paint,
            Nose = new() { Cuts = [-1, -0.92, 0, 0.92, 1], Windows = [[1, 2]], Rows = (3, 5), Bow = 0.12, Rake = r => noseLean[r] },
            Tail = new() { Scale = 0.98, Cuts = [-1, -0.5, 0.5, 1], Windows = [[1]], Bow = 0.04, Rake = r => tailLean[r] },
        });
        _edges = body.Edges;
        return body;
    }

    /// <summary>A wall that stands proud of the flank, with a box behind it.</summary>
    private void SlidingRoom()
    {
        double front = _edges[4], back = _edges[7], z = (front + back) / 2, length = front - back, bottom = _deck + 0.04, top = _height - 0.32, y = (bottom + top) / 2;
        string room = Kit.AddNode(new("Slideout", Body, new(Half, _deck, z)) { Part = "slide-out room", Slide = new(Vec3.Right, 0.72) });
        Kit.Box(room, new(Half + 0.022, y, z), 0.05, top - bottom + 0.08, length + 0.08, Material.Paint, 0.012);
        Kit.Box(room, new(Half - 0.4, y, z), 0.8, top - bottom, length, Material.Plate);
        if (Detail == 0) return;
        Campers.SidePane(Kit, room, new(Half + 0.042, Maths.Lerp(_belt, _top, 0.5), z), length * 0.62, (_top - _belt) * 0.74);
        Kit.Box(room, new(Half + 0.046, (_stripe + _belt) / 2, z), 0.008, _belt - _stripe, length + 0.076, Material.Paint2);
    }

    // ---------------------------------------------------------------- inside

    private void FrontSeats()
    {
        double z = _edges[1] - 0.24, x = Half * 0.46, deck = _deck;
        string desk = Kit.AddNode(new("Desk", Body, new(0, deck, z)) { Part = "interior" });
        Kit.Box(desk, new(0, deck + 0.34, z + 0.1), Half * 1.7, 0.66, 0.4, Material.Plastic, 0.06);
        foreach (var (side, name) in new[] { (1, "Seat_Driver"), (-1, "Seat_Guest") })
        {
            string seat = Kit.AddNode(new(name, Body, new(side * x, deck, z - 0.7)) { Part = "seat" });
            Kit.Box(seat, new(side * x, deck + 0.22, z - 0.7), 0.26, 0.44, 0.26, Material.Mechanical);
            Kit.Box(seat, new(side * x, deck + 0.5, z - 0.7), 0.56, 0.16, 0.54, Material.Seat, 0.04);
            Kit.Box(seat, new(side * x, deck + 0.88, z - 0.96), 0.54, 0.7, 0.14, Material.Seat, 0.05);
        }
        SteeringWheel(new(x, deck + 0.82, z - 0.26), (0.22, 0.1, 0.19), 0.4, new(x, deck + 0.62, z - 0.08), 0.03);
    }

    private void Furniture()
    {
        double sofa = Half - 0.42;
        Campers.Galley(Kit, new(-Half + 0.4, _deck, (_edges[6] + _edges[7]) / 2), 1.3 * _stretch, 0.56, Math.Min(0.88, _belt - _deck));
        Campers.Bench(Kit, new(sofa, _deck, _edges[8] - 0.24), 0.62, 0.44, 1);
        Campers.Table(Kit, new(sofa, _deck, (_edges[8] + _edges[9]) / 2), 0.6, 0.42);
        Campers.Bench(Kit, new(sofa, _deck, _edges[9] + 0.24), 0.62, 0.44, -1);
        foreach (int side in Workshop.BothSides) Kit.Box(Body, new(side * (Half * 0.66), Maths.Lerp(_deck, _height, 0.45), _edges[10] - 0.1), Half * 0.5, (_height - _deck) * 0.86, 0.05, Material.WoodPale);
        Campers.Bed(Kit, new(0, _deck, Tail + 1.15), 1.55, 1.95);
    }

    // ---------------------------------------------------------------- outside

    private void NoseEnd()
    {
        foreach (int side in Workshop.BothSides)
        {
            string part = $"Headlight_{Workshop.Letter(side)}";
            RoundLamp.Draw(Kit, part, new(side * Half * 0.78, _lamps, Face(Half * 0.78) - 0.01), 0.1, 1);
            if (Detail == 0) continue;
            RoundLamp.Draw(Kit, part, new(side * Half * 0.58, _lamps, Face(Half * 0.58) - 0.01), 0.1, 1);
            Kit.Box(part, new(side * Half * 0.68, _lamps - 0.18, Face(Half * 0.68) - 0.02), 0.4, 0.06, 0.05, Material.LightIndicator);
        }
        Kit.Box(Body, new(0, _lamps, Face(0) - 0.045), Half * 0.78, 0.26, 0.08, Material.Trim, 0.03);
        if (Fine) foreach (double q in new[] { -0.08, 0, 0.08 }) Kit.Box(Body, new(0, _lamps + q, Face(0) - 0.002), Half * 0.74, 0.026, 0.014, Material.Chrome);
        (double, double)[] profile = [(-0.06, -0.12), (0.05, -0.12), (0.07, -0.08), (0.07, 0.08), (0.05, 0.12), (-0.06, 0.12)];
        Bumper(Kit, "Bumper_Front", Skirt + 0.08, Face, 1, profile, Material.Chrome, 0.985, 0.22, 0.03);
        Bumper(Kit, "Bumper_Rear", Skirt + 0.08, Back, -1, profile, Material.Chrome, 0.985, 0.22, 0.03);
    }

    /// <summary>With a wiper beside it.</summary>
    private void Mirror(int side)
    {
        string part = Kit.AddNode(new($"Mirror_{Workshop.Letter(side)}", Body, new(side * Half * 0.95, _belt, _front - 0.1)) { Part = "mirror" });
        Vec3 glass = new(side * (Half + 0.2), _belt + 0.34, _front + 0.12);
        Kit.Tube(part, [new(side * Half * 0.93, _belt - 0.06, _front - 0.1), glass with { Y = _belt }, glass with { Y = _belt + 0.12 }], 0.018, Material.Trim, 5);
        Kit.Box(part, glass, 0.22, 0.44, 0.1, Material.Paint2, 0.035);
        Kit.Box(part, glass with { Z = glass.Z - 0.052 }, 0.18, 0.38, 0.004, Material.Chrome);
        if (!Fine) return;
        double wiper = side * Half * 0.4;
        Kit.Tube(Body, [new(wiper - 0.3 * side, _belt - 0.03, Face(wiper)), new(wiper + 0.12 * side, _belt + 0.42, Face(wiper) - 0.1)], 0.012, Material.Trim, 4);
    }

    private void TailLampsUpRight()
    {
        foreach (int side in Workshop.BothSides)
        {
            double x = side * Half * 0.84;
            string part = Kit.AddNode(new($"Taillight_{Workshop.Letter(side)}", Body, new(x, 1, Tail)) { Light = "tail" });
            foreach (var (material, up) in new[] { (Material.LightTail, 0.0), (Material.LightIndicator, 0.17), (Material.LightTail, 0.34) })
                if (Detail > 0 || up == 0) Kit.Box(part, new(x, Low - 0.32 + up, Back(x) - 0.004), 0.16, Detail > 0 ? 0.15 : 0.5, 0.05, material);
        }
    }

    private void RoofAndLockers()
    {
        foreach (double t in new[] { 0.3, 0.74 }) Kit.Box(Body, new(0, _height + 0.1, Maths.Lerp(_front, Tail, t)), 0.78, 0.26, 1.0, Material.Plate, 0.09); // cooling
        foreach (double t in new[] { 0.14, 0.5, 0.9 }) Campers.Vent(Kit, Body, _height - 0.005, Maths.Lerp(_front, Tail, t));
        if (Fine) Ladder();
        Kit.Box(Body, new(0, Maths.Lerp(Skirt, Low, 0.7), Back(0) - 0.004), Half * 0.8, 0.3, 0.03, Material.Trim);
        Kit.Box(Body, new(0, Low + 0.09, Back(0) - 0.004), 0.5, 0.13, 0.014, Material.Plate);
        if (!Fine) return;

        const int lockers = 4;
        double length = (_edges[3] - _edges[10]) / lockers;
        foreach (int side in Workshop.BothSides)
            for (int i = 0; i < lockers; i++)
            {
                double z = _edges[3] - length * (i + 0.5);
                if (side < 0 && z < _edges[4] + 0.1 && z > _edges[5] - 0.1) continue; // the door is there
                Kit.Box(Body, new(side * (Half - 0.03), Maths.Lerp(Skirt, Low, 0.52), z), 0.03, (Low - Skirt) * 0.62, length - 0.09, Material.Paint);
                Kit.Box(Body, new(side * (Half - 0.012), Maths.Lerp(Skirt, Low, 0.72), z), 0.02, 0.025, 0.1, Material.Chrome);
            }
        foreach (double x in new[] { -0.7, -0.35, 0, 0.35, 0.7 }) Kit.Box(Body, new(x * Half, _height - 0.1, _front - 0.38), 0.1, 0.04, 0.07, Material.LightIndicator);
        Kit.Box("Bumper_Front", new(0, Skirt + 0.08, Face(0) + 0.075), 0.5, 0.12, 0.012, Material.Plate);
    }

    private void Ladder()
    {
        double x = -Half * 0.62, z = Tail - 0.12;
        foreach (double off in new[] { -0.17, 0.17 }) Kit.Tube(Body, [new(x + off, Low, z), new(x + off, _height + 0.02, z), new(x + off, _height + 0.08, z + 0.22), new(x + off, _height - 0.03, z + 0.42)], 0.016, Material.Rim, 5);
        foreach (double y in BodyKit.Spread(Low + 0.12, _height - 0.12, 6)) Kit.Tube(Body, [new(x - 0.17, y, z), new(x + 0.17, y, z)], 0.013, Material.Rim, 5);
    }
}
