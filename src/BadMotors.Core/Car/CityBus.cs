namespace BadMotors.Core;

/// <summary>
/// The square town bus of the seventies and eighties: doors with two leaves, a high floor, and the engine under it.
/// The long one goes on behind a joint, and the trolleybus runs on wires.
/// </summary>
internal sealed class CityBus : BusKit
{
    private const int Folds = 7;
    /// <summary>How far the joint bends, in radians.</summary>
    private const double Bending = 0.7, Nose = 0.2, Gate = 0.35;

    /// <summary>What the tail hangs on: the body, or the rear half of a long bus.</summary>
    private readonly BodyKit _rear;
    private readonly double _height, _belt, _top, _cant, _deck, _front;
    /// <summary>Half the gap at the joint, enough for the corners at full bend.</summary>
    private readonly double _gap;
    /// <summary>The front axle, the one behind it, the last one, and the joint, all as Z.</summary>
    private readonly double _frontAxle, _middleAxle, _lastAxle, _joint;
    private double _tail;

    private bool Bendy => D.Bendy;
    private double BehindJoint => _joint - _gap + Length / 2;

    public CityBus(BodyKit kit) : base(kit)
    {
        _height = D.Height;
        _gap = Half * 0.42;
        _belt = Math.Max(1.4, Low + 0.22);
        _top = Math.Max(_belt + 0.6, _height - 0.5);
        _cant = Maths.Lerp(_top, _height, 0.42);
        _deck = Math.Min(Low - 0.12, Skirt + 0.5);
        _front = Length / 2 - 0.06;
        _frontAxle = Length / 2 - Math.Max(Nose + 1.05 + HalfArch, D.FrontOverhang);
        _middleAxle = Math.Max(_frontAxle - Math.Max(D.Wheelbase, HalfArch * 2 + 2), -Length / 2 + HalfArch + (Bendy ? 4.8 + 2 * _gap + Gate : 0.5));
        _joint = _middleAxle - HalfArch - Gate - _gap;
        _lastAxle = Bendy ? -Length / 2 + Math.Min(2.6, BehindJoint * 0.4) : _middleAxle;
        _rear = Bendy ? kit.Onto("Trailer") : kit;
    }

    private double Face(double x) => _front + 0.1 * (1 - Math.Pow(x / Half, 2));
    private double Back(double x) => _tail - 0.05 * (1 - Math.Pow(x / Half, 2));

    public Drawn Draw()
    {
        if (Bendy) Kit.AddNode(new("Trailer", Body, new(0, Radius, _joint)) { Part = "trailer", Bend = new(Vec3.Up, 1, Bending) });
        Bay[] bays = [.. FrontBays()], behind = Bendy ? [.. RearBays()] : [];
        var plan = Plan(bays);
        var front = new BayBody(Kit, Bendy ? plan with { Tail = JointWall } : plan);
        BayBody? rear = null;
        if (Bendy)
        {
            var old = Kit.Car.Mesh.Faces.ToHashSet();
            rear = new BayBody(_rear, Plan(behind) with { Front = _joint - _gap, Nose = JointWall, Name = "_T" });
            foreach (var f in Kit.Car.Mesh.Faces.Where(f => !old.Contains(f) && f.Part is null or Body)) if (!old.Contains(f)) f.Part = "Trailer";
        }
        _tail = (rear ?? front).Edges[^1];

        Axles();
        if (Bendy)
        {
            _rear.Box(Body, new(0, Radius, _lastAxle), D.Width - 1.3, 0.16, 0.2, Material.Mechanical);
            Bellows();
        }
        if (Opens)
        {
            Furnish(Kit, new(front.Edges, bays, _deck, _top, _frontAxle - 0.35));
            DriversPlace(front.Edges[0], _deck);
            if (rear is not null) Furnish(_rear, new(rear.Edges, behind, _deck, _top, _joint - _gap - 0.45, "_T"));
        }
        BlindsAndLamps();
        TailEnd();
        Trimmings(Kit, front, bays, nose: true, stern: !Bendy);
        if (rear is not null) Trimmings(_rear, rear, behind, nose: false, stern: true);

        var drawn = Finish(front.OpenEdges + (rear?.OpenEdges ?? 0), D.Trolley ? 900 : 850);
        return drawn with
        {
            Data = drawn.Data! with
            {
                Drive = Bendy ? "middle" : "rear", Joint = Bendy ? (new(0, Radius, Maths.Fixed(_joint, 3)), Bending) : null,
                Power = D.Trolley ? "wires" : null, ListsJoints = D.Trolley,
            },
        };
    }

    // ---------------------------------------------------------------- body

    private BayPlan Plan(Bay[] bays)
    {
        double[] noseLean = [0.02, 0, 0.03, 0.1, 0.13, 0.22, 0.36, 0.42], tailLean = [0.02, 0, 0.01, 0.04, 0.06, 0.13, 0.22, 0.26];
        double h = _height;
        return new()
        {
            Front = _front, Bays = bays, Windows = (2, 3), DoorWindows = (1, 3), Lined = true, Inside = Material.Lining, Frame = 0.05, Doors = BayDoors.Pair,
            Profile = [(Half - 0.03, Skirt), (Half, Low), (Half, _belt), (Half - 0.035, _top), (Half - 0.07, _cant), (Half * 0.86, Maths.Lerp(_cant, h, 0.6)), (Half * 0.5, Maths.Lerp(_cant, h, 0.92)), (0, h)],
            Paint = (row, _) => row < 2 ? Material.Paint : Material.Paint2,
            Nose = new() { Cuts = [-1, -0.93, -0.5, 0, 0.5, 0.93, 1], Windows = [[1, 2], [3, 4]], Rows = (1, 3), Bow = 0.1, Rake = r => noseLean[r] },
            Tail = new() { Scale = 0.96, Cuts = [-1, -0.72, 0, 0.72, 1], Windows = [[1, 2]], Bow = 0.05, Rake = r => tailLean[r] },
        };
    }

    /// <summary>Where the two halves of a long bus meet: a wall with a hole to walk through.</summary>
    private static EndWall JointWall => new() { Cuts = [-1, -0.74, 0.74, 1], Windows = [[1]], Rows = (0, 3), Open = true, Material = Material.Plastic };

    private static double DoorIn(double room) => Math.Min(1.24, room);

    /// <summary>From the front: corner, door, wheel, windows, door, windows, wheel, and the stern or the joint.</summary>
    private IEnumerable<Bay> FrontBays()
    {
        double ahead = Length / 2 - Nose - _frontAxle - HalfArch, between = _frontAxle - _middleAxle - HalfArch * 2;
        double post = Math.Max(0.05, (ahead - DoorIn(ahead - 0.1)) / 2), glass = between - DoorIn(between * 0.5);
        int n = (int)Math.Max(2, Math.Min(Bendy ? Math.Ceiling(D.Windows!.Value / 2) : Maths.Round(D.Windows!.Value) - 4, Math.Floor(glass / 0.42))), first = (n + 1) / 2;
        return
        [
            new(Nose - 0.06) { Scale = 0.95 }, new(post), .. TwoLeaves(ahead - 2 * post), new(post), Arch(_frontAxle, Half - 0.66),
            .. Bay.Row(first, glass * first / n, BayKind.Window), .. TwoLeaves(between - glass), .. Bay.Row(n - first, glass * (n - first) / n, BayKind.Window),
            Arch(_middleAxle, Half - 0.78), .. Bendy ? [new Bay(Gate)] : Stern(),
        ];
    }

    /// <summary>Behind the joint: windows, door, windows, wheel, and the same stern.</summary>
    private IEnumerable<Bay> RearBays()
    {
        double room = _joint - _gap - _lastAxle - HalfArch - 0.16, door = DoorIn(room * 0.45);
        int n = (int)Math.Max(2, Math.Min(Math.Floor(D.Windows!.Value / 2), Math.Floor((room - door) / 0.42))), first = (n + 1) / 2;
        double pane = (room - door) / n;
        return [new(0.16), .. Bay.Row(first, first * pane, BayKind.Window), .. TwoLeaves(door), .. Bay.Row(n - first, (n - first) * pane, BayKind.Window), Arch(_lastAxle, Half - 0.78), .. Stern()];
    }

    /// <summary>Behind the last wheel there's one more door, if there's room for it.</summary>
    private Bay[] Stern()
    {
        double room = _lastAxle - HalfArch + Length / 2 - 0.12;
        return room > 1.75 ? [new(0.08), .. TwoLeaves(1.24), new(room - 1.46, BayKind.Window), new(0.14)] : [new(Math.Max(0.05, room - 0.14), BayKind.Window), new(0.14)];
    }

    private void Axles()
    {
        void Pair(BodyKit kit, double z, char end, double width, bool twin, int axle)
        {
            foreach (int side in Workshop.BothSides) Wheel(kit, $"Wheel_{end}{Workshop.Letter(side)}", new(side * (Half - 0.07 - width / 2), Radius, z), width, twin, axle);
        }
        Pair(Kit, _frontAxle, 'F', 0.29, false, 0);
        Pair(Kit, _middleAxle, Bendy ? 'M' : 'R', 0.27, true, 1);
        if (Bendy) Pair(_rear, _lastAxle, 'R', 0.27, true, 2);
        Kit.Box(Body, new(0, Radius, _frontAxle), D.Width - 1.2, 0.12, 0.14, Material.Mechanical);
        Kit.Box(Body, new(0, Radius, _middleAxle), D.Width - 1.3, 0.16, 0.2, Material.Mechanical);
        if (Detail > 0) Kit.Box(Body, new(0, Radius + 0.02, _middleAxle), 0.42, 0.4, 0.44, Material.Mechanical, 0.1);
    }

    /// <summary>
    /// A turntable to walk over, and a bellows. Every fold is a part of its own on the same pivot as the rear half and turns by its share of the angle,
    /// so a game bends all of it with one number.
    /// </summary>
    private void Bellows()
    {
        var mesh = Kit.Car.Mesh;
        double middle = (Skirt + _height) / 2, pitch = 2 * _gap / (Folds + 1), half = pitch * 0.92;
        (double X, double Y)[] left = [(Half * 0.95, Skirt + 0.02), (Half * 0.97, _belt), (Half * 0.945, _top), (Half * 0.82, _height - 0.15), (Half * 0.45, _height - 0.06)];
        (double X, double Y)[] loop = [.. left, .. left.Reverse().Select(p => (-p.X, p.Y))];
        Vec3[] Ring(double z, double scale) => [.. loop.Select(p => new Vec3(p.X * scale, middle + (p.Y - middle) * scale, z))];

        void Band(Vec3[] a, Vec3[] b, string part, bool inside)
        {
            var made = new List<Face>();
            for (int i = 0; i < loop.Length; i++)
            {
                int j = (i + 1) % loop.Length;
                var outwards = new Vec3(loop[i].X + loop[j].X, loop[i].Y + loop[j].Y - 2 * middle, 0);
                if (Kit.Car.AddFacing([a[i], a[j], b[j], b[i]], Material.Rubber, inside ? -outwards : outwards) is { } f) made.Add(f);
            }
            Kit.Claim(made, part);
        }
        void Fold(double z, string part, params int[] ways)
        {
            foreach (int way in ways)
            {
                Band(Ring(z, 1), Ring(z + way * half, 0.94), part, false);
                if (Opens) Band(Ring(z, 0.985), Ring(z + way * half, 0.94), part, true);
            }
        }

        Fold(_joint + _gap, Body, -1);
        Fold(_joint - _gap, "Trailer", 1);
        for (int i = 1; i <= Folds; i++)
            Fold(_joint + _gap - i * pitch, Kit.AddNode(new($"Bellows_{i}", Body, new(0, Radius, _joint)) { Part = "bellows", Bend = new(Vec3.Up, (double)i / (Folds + 1), Bending) }), 1, -1);
        if (Opens) Kit.Tube(Body, [new(0, _deck - 0.05, _joint), new(0, _deck + 0.012, _joint)], Math.Min(0.9, Half * 0.72), Material.Mechanical, 16);
        Kit.Box(Body, new(0, Radius, _joint), 0.5, 0.18, 2 * _gap + 0.3, Material.Mechanical);
    }

    // ---------------------------------------------------------------- nose and tail

    /// <summary>Figures on the blind have seven strokes, like the real ones in the dark.</summary>
    private static readonly string[] Strokes = ["abcdef", "bc", "abged", "abgcd", "fgbc", "afgcd", "afgedc", "abc", "abcdefg", "abcdfg"];

    private void Figures(string text, Vec3 at, double height, int way, string part)
    {
        double w = height * 0.5, thick = height * 0.15, step = w + height * 0.24;
        for (int i = 0; i < text.Length; i++)
        {
            double middle = at.X + way * (i - (text.Length - 1) / 2.0) * step, aside = text[i] == '1' ? 0 : w / 2 - thick / 2;
            foreach (char stroke in Strokes[text[i] - '0'])
            {
                var (u, v) = stroke switch
                {
                    'a' => (0, height / 2 - thick / 2), 'g' => (0, 0.0), 'd' => (0, -height / 2 + thick / 2),
                    'b' => (1, height / 4), 'c' => (1, -height / 4), 'f' => (-1, height / 4), _ => (-1, -height / 4),
                };
                bool flat = u == 0;
                Kit.Box(part, new(middle + way * u * aside, at.Y + v, at.Z), flat ? w : thick, flat ? thick : height / 2, 0.006, Material.Plate);
            }
        }
    }

    private void BlindsAndLamps()
    {
        bool own = D.LineNumber is { Length: > 0 and < 5 } wanted && wanted.All(char.IsAsciiDigit);
        string line = own ? D.LineNumber! : (117 + (int)(Length * 100 % 7)).ToString();
        double sign = Maths.Lerp(_top, _cant, 0.5) + 0.02;
        foreach (var (kit, way, end, z, width) in new[] { (Kit, 1, 'F', Face(0) - 0.12, 1.05), (_rear, -1, 'R', _tail, 0.6) })
        {
            string part = kit.AddNode(new($"Sign_{end}", Body, new(0, sign, z)) { Part = "sign" });
            Kit.Box(part, new(0, sign, z), width, 0.24, 0.1, Material.Trim, 0.015);
            if (Fine) Figures(line, new(0, sign, z + way * 0.053), 0.16, way, part);
        }

        double y = Maths.Lerp(Skirt, Low, 0.56);
        foreach (int side in Workshop.BothSides)
        {
            string part = $"Headlight_{Workshop.Letter(side)}";
            RoundLamp.Draw(Kit, part, new(side * Half * 0.76, y, Face(Half * 0.76) + 0.01), 0.095, 1);
            if (Detail == 0) continue;
            Kit.Box(part, new(side * Half * 0.76, y - 0.18, Face(Half * 0.76)), 0.2, 0.06, 0.04, Material.LightIndicator, 0.01);
            RoundLamp.Draw(Kit, part, new(side * Half * 0.57, y, Face(Half * 0.57) + 0.01), 0.095, 1);
        }
        Kit.Box(Body, new(0, y, Face(0) - 0.012), Half * 0.82, 0.24, 0.06, Material.Trim, 0.02);
        if (Fine) foreach (double q in new[] { -0.07, 0, 0.07 }) Kit.Box(Body, new(0, y + q, Face(0) + 0.02), Half * 0.76, 0.022, 0.012, Material.Chrome);

        (double, double)[] profile = [(-0.02, -0.11), (0.05, -0.11), (0.065, -0.07), (0.065, 0.07), (0.05, 0.1), (-0.02, 0.1)];
        Bumper(Kit, "Bumper_Front", Skirt + 0.1, Face, 1, profile, Material.Trim, 0.985);
        Bumper(_rear, "Bumper_Rear", Skirt + 0.1, Back, -1, profile, Material.Trim);
    }

    private void TailEnd()
    {
        double y = Maths.Lerp(Skirt, Low, 0.56), grille = Maths.Lerp(Skirt, Low, 0.62);
        foreach (int side in Workshop.BothSides)
        {
            string part = _rear.AddNode(new($"Taillight_{Workshop.Letter(side)}", Body, new(side * Half * 0.84, 1, _tail)) { Light = "tail" });
            double x = side * Half * 0.83;
            foreach (var (material, up) in new[] { (Material.LightTail, 0.0), (Material.LightIndicator, 0.15), (Material.LightTail, 0.3) })
                if (Detail > 0 || up == 0) Kit.Box(part, new(x, y - 0.12 + up, Back(x) - 0.006), 0.17, Detail > 0 ? 0.13 : 0.4, 0.05, material, 0.012);
        }
        if (D.Trolley) new TrolleyPoles(Kit, _tail, Low).Draw();
        if (Detail > 0)
        {
            if (!D.Trolley)
            {
                _rear.Box(Body, new(0, grille, Back(0) - 0.004), Half, 0.34, 0.03, Material.Trim);
                if (Fine) foreach (double q in BodyKit.Spread(-0.15, 0.15, 5)) _rear.Box(Body, new(0, grille + q, Back(0) - 0.024), Half * 0.96, 0.03, 0.02, Material.Paint);
            }
            _rear.Box(Body, new(0, Low + 0.1, Back(0) - 0.004), 0.5, 0.12, 0.014, Material.Plate);
        }
        if (Fine) Kit.Box("Bumper_Front", new(0, Skirt + 0.1, Face(0) + 0.07), 0.5, 0.12, 0.012, Material.Plate);
    }

    // ---------------------------------------------------------------- outside

    /// <summary>Mirrors on arms, wipers, hatches, sliding vents in the windows, a strip along the flank, and the grille of the engine.</summary>
    private void Trimmings(BodyKit kit, BayBody body, Bay[] bays, bool nose, bool stern)
    {
        if (Detail == 0) return;
        var edges = body.Edges;
        foreach (int side in Workshop.BothSides)
        {
            if (nose) Mirror(side);
            Strip(kit, side, bays, edges);
            if (Fine)
                foreach (var glass in body.WindowsOn(side))
                {
                    double[] z = [.. glass.SelectMany(f => f.Corners).Select(v => Kit.Car.Mesh.Points[v].Z)];
                    double back = z.Min(), front = z.Max();
                    if (front - back > (nose && stern ? 0.45 : 0.6)) kit.Box(Body, new(side * (Half - 0.05), _top - 0.05 - (_top - _belt) * 0.24, (back + front) / 2), 0.05, 0.028, front - back + 0.02, Material.Trim);
                }
            if (!nose || !Fine) continue;
            double wiper = side * Half * 0.42;
            kit.Tube(Body, [new(wiper - 0.32 * side, Low + 0.02, Face(wiper) + 0.012), new(wiper + 0.1 * side, Low + 0.42, Face(wiper) - 0.004)], 0.012, Material.Trim, 4);
        }
        if (D.Trolley) return; // no engine, no exhaust, and the roof is taken

        if (stern)
        {
            double wheel = _lastAxle - HalfArch - _tail, z = Math.Max(_tail + 0.75, _lastAxle - HalfArch - 0.7), width = Math.Min(1.0, wheel * 0.6), y = Maths.Lerp(Skirt, Low, 0.5);
            if (width > 0.4)
            {
                kit.Box(Body, new(Half, y, z), 0.03, 0.34, width, Material.Trim);
                if (Fine) foreach (double q in BodyKit.Spread(-0.15, 0.15, 5)) kit.Box(Body, new(Half + 0.016, y + q, z), 0.022, 0.03, width - 0.05, Material.Paint);
            }
        }
        bool whole = nose && stern;
        foreach (double z in BodyKit.Spread(edges[0] - 0.8, edges[^1] + 0.8, whole ? 3 : 2)) kit.Box(Body, new(0, _height + 0.01, z), 0.72, 0.09, 0.72, Material.Paint2, whole ? 0.03 : 0);
        if (stern) kit.Tube(Body, [new(-Half * 0.5, Skirt + 0.03, _tail + 0.4), new(-Half * 0.5, Skirt + 0.03, _tail - 0.04)], 0.05, Material.Mechanical, 8);
    }

    private void Mirror(int side)
    {
        string part = Kit.AddNode(new($"Mirror_{Workshop.Letter(side)}", Body, new(side * Half * 0.93, _top, Face(Half))) { Part = "mirror" });
        Vec3 foot = new(side * Half * 0.93, _top + 0.02, Face(Half * 0.93) - 0.1), knee = new(side * (Half + 0.17), _top - 0.02, foot.Z + 0.24);
        Kit.Tube(part, [foot, knee, knee with { Y = _top - 0.12 }], 0.014, Material.Trim, 5);
        Kit.Box(part, knee with { Y = _top - 0.32 }, 0.2, 0.4, 0.07, Material.Trim, 0.025);
        Kit.Box(part, new(knee.X, _top - 0.32, knee.Z - 0.037), 0.17, 0.35, 0.004, Material.Chrome);
    }

    private void Strip(BodyKit kit, int side, Bay[] bays, IReadOnlyList<double> edges)
    {
        var runs = new List<(double Front, double Back)>();
        bool IsSolid(int i) => side > 0 || bays[i].Right != BayKind.Door;
        for (int i = 1; i < bays.Length - 1; i++)
        {
            if (!IsSolid(i)) continue;
            if (i > 1 && IsSolid(i - 1)) runs[^1] = (runs[^1].Front, edges[i + 1]);
            else runs.Add((edges[i], edges[i + 1]));
        }
        foreach (var (front, back) in runs)
            if (front - back > 0.3) kit.Box(Body, new(side * (Half + 0.004), Low + 0.06, (front + back) / 2), 0.022, 0.05, front - back - 0.04, Material.Trim);
    }
}
