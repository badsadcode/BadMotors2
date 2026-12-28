namespace BadMotors.Core;

/// <summary>The measures of a jet for passengers. Heights, lengths and widths are metres on one of the usual size.</summary>
internal sealed record JetlinerPlan
{
    public required (double Length, double Height, double Width) Size { get; init; }
    /// <summary>Wheels in pairs, doors on both sides, engines under the wing. The small one has them at the tail.</summary>
    public bool Big { get; init; }
    public required (string Name, double Z, double Bottom, double Belt, double Top, double HalfWidth, double Upper, double Lower, bool Sharp)[] Keys { get; init; }
    /// <summary>Where the pilots' side window and the door begin and end.</summary>
    public required (double Front, double Back) SideWindow { get; init; }
    public required (double Front, double Back) Door { get; init; }
    /// <summary>The row of small windows: from where to where, how far apart, and how large.</summary>
    public required (double Front, double Back, double Apart, double Width, double Height) Portholes { get; init; }
    public required double[] Step { get; init; }

    // ---- the wing: height and front of its root, then the place where it bends, and its tip. Chords are shares of the root's.
    public required (double Y, double Z, double Thick) Wing { get; init; }
    public required (double Reach, double Back, double Chord, double Rise) Kink { get; init; }
    public required (double Back, double Chord, double Rise) Tip { get; init; }
    public double Winglet { get; init; }
    /// <summary>The bulge where the wing meets the body.</summary>
    public required (double Front, double Back, double Bottom, double HalfWidth) Fairing { get; init; }
    public required (double Y, double Z, double Chord)[] Fin { get; init; }
    public required (double Y, double X, double Z, double Chord) StabilizerRoot { get; init; }
    public required (double X, double Z, double Chord) StabilizerTip { get; init; }
    /// <summary>For engines under the wing X is a share of the span and Z counts from the wing's edge.</summary>
    public required (double X, double Y, double Z, double Radius, double Length) Engine { get; init; }

    public required Side NoseWheel { get; init; }
    public required (double X, double Z, double Y) MainWheel { get; init; }
    /// <summary>The tail is painted in the first colour from here on.</summary>
    public double Tint { get; init; }
    public double Mass { get; init; }

    public static JetlinerPlan Airliner => new()
    {
        Size = (31.7, 9.6, 3.4), Big = true,
        Keys =
        [
            ("tip", 14.6, 2.6, 2.75, 2.9, 0.12, 2.3, 2.3, false),
            ("n1", 14.2, 2.1, 2.76, 3.3, 0.66, 2.3, 2.3, false),
            ("base", 13.35, 1.78, 2.86, 3.74, 1.12, 2.2, 2.2, true),
            ("brow", 12.45, 1.6, 3.0, 4.5, 1.42, 2.2, 2.2, true),
            ("n2", 11.3, 1.5, 3.14, 4.85, 1.62, 2.3, 2.3, false),
            ("v0", 10, 1.5, 3.2, 4.9, 1.7, 2.3, 2.3, false),
            ("t0", -7, 1.5, 3.2, 4.9, 1.7, 2.3, 2.3, false),
            ("t1", -11.5, 2.15, 3.55, 4.87, 1.28, 2.3, 2.3, false),
            ("t2", -14.6, 3.2, 4.0, 4.7, 0.7, 2.3, 2.3, false),
            ("tail", -16.9, 4.05, 4.25, 4.5, 0.2, 2, 2, false),
        ],
        SideWindow = (12.3, 11.55), Door = (10.9, 10.05), Portholes = (9.2, -9.6, 0.79, 0.26, 0.4), Step = [5, 2.3, 1.05],
        Wing = (2.15, 3.6, 0.12), Kink = (0.34, -3.4, 0.58, 0.28), Tip = (-8.6, 0.23, 1.0), Winglet = 1.5, Fairing = (4.6, -5, 1.3, 1.45),
        Fin = [(4.7, -10.6, 5.2), (9.2, -14.6, 2.2), (9.6, -15.1, 1.6)], StabilizerRoot = (4.35, 0.5, -13.2, 3.0), StabilizerTip = (5.9, -15.4, 1.3),
        Engine = (0.33, 1.85, 4.6, 0.86, 3.7), NoseWheel = new(11.7, 1.75), MainWheel = (2.6, -1.1, 2.15), Tint = -11.4, Mass = 41000,
    };

    public static JetlinerPlan BusinessJet => new()
    {
        Size = (14.8, 4.7, 1.9),
        Keys =
        [
            ("tip", 6.9, 1.28, 1.36, 1.44, 0.07, 2.3, 2.3, false),
            ("n1", 6.6, 1.06, 1.38, 1.65, 0.34, 2.3, 2.3, false),
            ("n0", 5.8, 0.88, 1.44, 1.93, 0.62, 2.3, 2.3, false),
            ("base", 5.0, 0.8, 1.5, 2.12, 0.79, 2.2, 2.3, true),
            ("brow", 4.2, 0.76, 1.56, 2.56, 0.89, 2.2, 2.3, true),
            ("v0", 3.4, 0.75, 1.6, 2.68, 0.95, 2.3, 2.3, false),
            ("t0", -2.6, 0.75, 1.6, 2.68, 0.95, 2.3, 2.3, false),
            ("t1", -4.8, 1.1, 1.75, 2.62, 0.68, 2.3, 2.3, false),
            ("tail", -7.1, 1.75, 1.95, 2.2, 0.14, 2, 2, false),
        ],
        SideWindow = (4.1, 3.55), Door = (3.2, 2.42), Portholes = (1.9, -2.0, 0.78, 0.36, 0.42), Step = [2.6, 1.1, 0.5],
        Wing = (0.95, 1.0, 0.11), Kink = (0.34, -0.7, 0.62, 0.99), Tip = (-2.9, 0.33, 1.38), Winglet = 0.75, Fairing = (1.6, -2.7, 0.66, 0.85),
        Fin = [(2.4, -3.6, 2.8), (4.45, -5.95, 1.65), (4.7, -6.1, 1.6)], StabilizerRoot = (4.6, 0.02, -6.1, 1.5), StabilizerTip = (2.5, -6.95, 0.75),
        Engine = (1.42, 2.25, -2.6, 0.42, 2.3), NoseWheel = new(4.7, 0.95), MainWheel = (1.32, -1.0, 1.0), Tint = -4.4, Mass = 6200,
    };
}

/// <summary>An airliner, and its little brother for the boss.</summary>
internal sealed class Jetliner : AircraftKit
{
    private readonly JetlinerPlan _plan;
    private readonly bool _big;

    public Jetliner(BodyKit kit, JetlinerPlan plan) : base(kit, plan.Size.Length, plan.Size.Height, plan.Size.Width) => (_plan, _big) = (plan, plan.Big);

    public Drawn Draw()
    {
        var hull = DrawBody();
        DrawPortholes(hull);
        var wings = DrawWings();
        DrawFairing();
        DrawTail();
        foreach (var (side, letter) in Sides)
            if (_big) EngineUnderWing(side, letter, wings[side].Sections);
            else EngineAtTail(side, letter);
        DrawWheels(hull);
        if (Opens) DrawFlightDeck();
        return Flying(hull, _plan.Mass * Long * Wide * High, Z(_plan.NoseWheel.Z - _plan.MainWheel.Z));
    }

    private RoundHull DrawBody()
    {
        var p = _plan;
        return new(Kit, new()
        {
            Keys = [.. p.Keys.Select(k => Key(k.Name, k.Z, k.Bottom, k.Belt, k.Top, k.HalfWidth, k.Upper, k.Lower, k.Sharp))],
            Cuts = [("s0", Z(p.SideWindow.Front)), ("s1", Z(p.SideWindow.Back)), ("d0", Z(p.Door.Front)), ("d1", Z(p.Door.Back)), ("d2", Z(p.Door.Back) - 0.2), ("tint", Z(p.Tint))],
            Lines = [("keel", -1), ("low", -0.36), ("belt", 0), ("sill", 0.1), ("top", 0.45), ("ridge", 1)],
            Strips = [[1, 1, 1, 1, 2], [2, 1, 1, 1, 2], [4, 2, 1, 2, 3]],
            Step = p.Step,
            Frame = _big ? 0.07 : 0.05,
            SlideOut = 0.12,
            Openings =
            [
                new("base", "brow", "sill", "ridge") { Name = "Windshield" },
                new("s0", "s1", "sill", "top"),
                new("d0", "d1", "low", "top") { Name = "Door", Kind = HullLid.Door, Side = _big ? null : 1, Slides = _big },
            ],
            Cabin = ("base", "d2"),
            Paint = (t, z) => z < Z(p.Tint) || t < -0.36 ? Material.Paint : Material.Paint2,
            Inside = Material.Lining,
        });
    }

    private void DrawPortholes(RoundHull hull)
    {
        var (front, back, apart, width, height) = _plan.Portholes;
        int n = (int)Math.Max(1, Maths.Round((front - back) / apart)), count = Near ? n + 1 : (n + 1) / 2 + 1;
        Portholes(hull, Enumerable.Range(0, count).Select(i => Z(Maths.Lerp(front, back, (double)i / (count - 1)))), _big ? 0.2 : 0.22, width * (Near ? 1 : 1.5), height);
    }

    /// <summary>A swept wing with a bend in its rear edge, turned up at the tip.</summary>
    private Dictionary<int, Wing> DrawWings()
    {
        var (wing, kink, tip) = (_plan.Wing, _plan.Kink, _plan.Tip);
        double chord = D.Chord!.Value, front = Z(wing.Z), back = front + Z(tip.Back), end = Half * 0.965, lift = _plan.Winglet, small = chord * tip.Chord;
        double root = Math.Max(0.12, (X(_plan.Size.Width / 2) + 0.05) / end);
        var wings = DrawWings(
            [new(0, Y(wing.Y), front, chord, wing.Thick), new(Half * kink.Reach, Y(wing.Y + kink.Rise * 0.35), front + Z(kink.Back), chord * kink.Chord, wing.Thick), new(end, Y(wing.Y + tip.Rise * 0.8), back, small, wing.Thick * 0.85)],
            side => [Flap(side, root, 0.66), Aileron(side, 0.665, 0.95)], 0.76);
        foreach (var (side, _) in Sides)
        {
            var (part, sections) = wings[side];
            var last = sections[^1];
            var (_, y, z) = last.Edge;
            WingSection[] winglet =
            [
                last,
                last with { Edge = new(side * (end + (Half - end) * 0.6), y + 0.1 * High * lift, z - small * 0.12), Chord = new(0, 0, -small * 0.86), Up = new(-side * 0.7, 0.7, 0) },
                last with { Edge = new(side * Half, y + lift * High, z - small * 0.75), Chord = new(0, 0, -small * 0.42), Up = new(-side, 0.1, 0), Thick = 0.08 },
            ];
            Aerofoil.Draw(Kit, part, [.. winglet.Select(s => s with { Camber = 0.01 })], (0, 1), Material.Paint);
            NavLight(side, new(side * (end + 0.02), y, z - 0.1), part);
            if (!Near || !_big) continue;
            foreach (double at in new[] { 0.3, 0.5 }) // covers of the rails that the flaps run on
            {
                var s = Aerofoil.Along(sections, at);
                double c = s.Chord.Length;
                (double At, double Size)[] shape = [(0, 0.1), (0.2, 0.9), (0.6, 1), (1, 0.1)];
                Kit.Pod(part, [.. shape.Select(q => new PodRing(s.Edge.Z - c * (0.45 + q.At * 0.66), s.Edge.Y - c * 0.055 - 0.08, 0.13 * q.Size, 0.17 * q.Size))], Material.Paint2, s.Edge.X, 2, 8);
            }
        }
        return wings;
    }

    private void DrawFairing()
    {
        var (front, back, bottom, width) = _plan.Fairing;
        double y = Y(_plan.Keys[5].Bottom + 0.28), height = Y(_plan.Keys[5].Bottom + 0.28 - bottom);
        (double At, double Size)[] shape = [(0, 0.3), (0.12, 0.8), (0.35, 1), (0.7, 1), (0.9, 0.75), (1, 0.25)];
        Kit.Pod(Body, [.. shape.Select(q => new PodRing(Z(Maths.Lerp(front, back, q.At)), y, X(width * Maths.Lerp(0.5, 1, q.Size)), height * q.Size))], Material.Paint, 0, 2.8, 14);
    }

    private void DrawTail()
    {
        var p = _plan;
        string tail = Kit.AddNode(new("Tail", Body, new(0, Y(p.Fin[0].Y), Z(p.Fin[0].Z))) { Part = "tail" });
        Aerofoil.Draw(Kit, tail, Upright(0, [.. p.Fin.Select(f => new FinRib(f.Y == p.Size.Height ? D.Height : Y(f.Y), Z(f.Z), f.Chord * Long, 0.1))]), 0.7, [Rudder(0.12, 0.9, Material.Paint2)], Material.Paint);

        var (root, tip) = (p.StabilizerRoot, p.StabilizerTip);
        double reach = tip.X * (Half / (_big ? 14.6 : 7.25));
        foreach (var (side, _) in Sides)
            Aerofoil.Draw(Kit, tail, Span(side, new(X(root.X), Y(root.Y), Z(root.Z), root.Chord * Long, 0.09, 0), new(reach, Y(root.Y + (_big ? 0.5 : 0)), Z(tip.Z), tip.Chord * Long, 0.09, 0)),
                0.7, [Elevator(side, 0.12, 0.92)], _big ? Material.Paint2 : Material.Paint, Aerofoil.FromAbove);
        if (!_big) // the joint on top of the fin
        {
            (double At, double Size)[] shape = [(0, 0.1), (0.25, 1), (0.6, 0.8), (1, 0.1)];
            Kit.Pod(tail, [.. shape.Select(q => new PodRing(Z(root.Z + 0.25 - q.At * 2.1), Y(root.Y), 0.13 * q.Size, 0.12 * q.Size))], Material.Paint, 0, 2, 10);
        }
        Beacon("Taillight", new(0, Y(_big ? 4.5 : 2.2) - 0.02, Z(p.Keys[^1].Z) + 0.1), _big ? 0.09 : 0.05);
        Beacon("Beacon", new(0, Y(_big ? 4.9 : 2.68) - 0.01, Z(_big ? 1 : 0)), _big ? 0.1 : 0.05);
    }

    private double EngineRadius => _plan.Engine.Radius * Math.Min(High, (Long + High) / 2);

    private void EngineAtTail(int side, char letter)
    {
        var p = _plan.Engine;
        double r = EngineRadius, x = side * (X(0.74) + r + 0.16), y = Y(p.Y);
        Turbofan(letter, new(x, y, Z(p.Z)), r, p.Length * Long);
        Aerofoil.Draw(Kit, Body, Span(side, new(X(0.5), y - 0.02, Z(p.Z) - 0.35 * Long, 1.5 * Long, 0.14, 0), new(Math.Abs(x) - r * 0.7, y - 0.02, Z(p.Z) - 0.4 * Long, 1.35 * Long, 0.14, 0)), (0, 1), Material.Paint2, Aerofoil.FromAbove);
    }

    private void EngineUnderWing(int side, char letter, WingSection[] wing)
    {
        var p = _plan.Engine;
        var edge = Aerofoil.Along(wing, p.X).Edge;
        double r = EngineRadius, length = p.Length * Long, y = Math.Max(r + 0.35, edge.Y - r * 1.02), z = edge.Z + p.Length * Long * 0.72;
        Turbofan(letter, new(edge.X, y, z), r, length);
        Aerofoil.Draw(Kit, Body, Upright(edge.X, new(y + r * 0.9, z - length * 0.22, length * 0.8), new(edge.Y + 0.12, z - length * 0.5, length * 0.75)), (0, 1), Material.Paint2);
    }

    private void DrawWheels(RoundHull hull)
    {
        var (nose, main) = (_plan.NoseWheel, _plan.MainWheel);
        double r = Radius, small = r * 0.76, y = hull.PointAt(Z(nose.Z) + Y(nose.Y) - small, -1).Y + small * 1.06;
        Leg("N", new(0, y, Z(nose.Z), r * 0.76, r * 0.4, Folding.Front) { Wheels = 2, Cover = Material.Paint, Gap = y - hull.PointAt(Z(nose.Z), -1).Y + 0.02, Steer = 1, Thick = r * 0.13, CoverWidth = r * 0.95 });
        foreach (var (side, letter) in Sides)
            Leg($"{letter}", new(side * X(main.X), Y(main.Y), Z(main.Z), r, r * 0.56, Folding.In) { Wheels = _big ? 2 : 1, Cover = Material.Paint2, Gap = 0.17, Thick = r * 0.18, CoverWidth = r * 0.9 });
        if (!Near) return;
        Lamp("Headlight_C", Body, new(0, Y(nose.Y) * 0.72, Z(nose.Z) + 0.13), _big ? 0.12 : 0.07, 1);
        Kit.Car.Nodes["Headlight_C"].MoveTo("Gear_N");
    }

    private void DrawFlightDeck()
    {
        double y = Y(_big ? 2.2 : 1.0), z = Z(_plan.SideWindow.Back) + (_big ? 0.1 : -0.05), wide = _plan.Size.Width, front = _plan.Keys[2].Z;
        // The windscreen of the small one begins a section further back, but the floor counts from the same one.
        Kit.Box(Body, new(0, y - 0.02, Z((front + _plan.Door.Back) / 2)), X(wide * 0.62), 0.03, Z(front - _plan.Door.Back), Material.Interior);
        TwoPilots(X(wide * 0.18), y, z, new(Z(_plan.Keys[3].Z) + 0.15, y + 0.75), X(wide * 0.32));
    }
}
