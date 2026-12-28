namespace BadMotors.Core;

/// <summary>The measures of a small aeroplane with a low wing, one seat and its tail on the ground.</summary>
internal sealed record LowWingPlan
{
    public required (double Length, double Height, double Width) Size { get; init; }
    public double Mass { get; init; }
    /// <summary>Height of the pilot's floor.</summary>
    public double Floor { get; init; }
    public required (double Radius, int Blades, double Length, double BladeWidth) Propeller { get; init; }
    public required Side MainWheel { get; init; }
    public required Side TailWheel { get; init; }
    public required (string Name, double Z, double Bottom, double Belt, double Top, double HalfWidth, double Upper, double Lower, bool Sharp)[] Keys { get; init; }
    /// <summary>Sweep and taper are shares of the chord.</summary>
    public required (double Y, double Z, double Rise, double Sweep, double Taper) Wing { get; init; }
    public required (double Y, double Z, double Chord)[] Fin { get; init; }
    public required (double Y, double Z, double Chord) StabilizerRoot { get; init; }
    /// <summary>X is a share of half the span.</summary>
    public required (double X, double Z, double Chord) StabilizerTip { get; init; }
}

/// <summary>Everything a propeller fighter and a crop duster share. They're drawn level and then set down on their three wheels.</summary>
internal abstract class LowWing : AircraftKit
{
    protected readonly LowWingPlan Plan;
    protected RoundHull Hull = null!;
    protected Dictionary<int, Wing> Wings = null!;

    protected LowWing(BodyKit kit, LowWingPlan plan) : base(kit, plan.Size.Length, plan.Size.Height, plan.Size.Width) => Plan = plan;

    public Drawn Draw()
    {
        var (p, r) = (Plan, Radius);
        Hull = DrawBody();
        var nose = p.Keys[0];
        double reach = Math.Min(p.Propeller.Radius * High, Y(nose.Belt) - Y(p.MainWheel.Y) + r - 0.22);
        DrawAirscrew("Propeller", new(0, Y(nose.Belt), Z(nose.Z) + 0.08), new(reach, p.Propeller.Blades, X(nose.HalfWidth) * 0.98, p.Propeller.Length, p.Propeller.BladeWidth) { Spinner = Material.Paint, Tips = Material.Paint2 });
        double seat = Z(p.Keys.First(k => k.Name == "bow").Z) - 0.5;
        Cockpit(new(0, Y(p.Floor), seat), new(seat + 0.62, Y(p.Floor) + 0.72), X(p.Size.Width * 0.68));
        if (Opens) Kit.Box(Body, new(0, Y(p.Floor) - 0.02, seat + 0.1), X(p.Size.Width * 0.75), 0.03, 1.3, Material.Interior);
        Wings = DrawWings();
        DrawTail();
        double small = DrawTailWheel();
        DrawRest();
        SitDown((new(Z(p.MainWheel.Z), Y(p.MainWheel.Y)), r), (new(Z(p.TailWheel.Z), Y(p.TailWheel.Y)), small));
        return Flying(Hull, p.Mass * Long * High * Wide, Z(p.MainWheel.Z - p.TailWheel.Z));
    }

    protected abstract Material PaintAt(double line, double z);
    /// <summary>Wheels, and whatever it needs for its work.</summary>
    protected abstract void DrawRest();

    private RoundHull DrawBody() => new(Kit, new()
    {
        Keys = [.. Plan.Keys.Select(k => Key(k.Name, k.Z, k.Bottom, k.Belt, k.Top, k.HalfWidth, k.Upper, k.Lower, k.Sharp))],
        Lines = [("keel", -1), ("low", -0.4), ("belt", 0), ("sill", 0.34), ("ridge", 1)],
        Strips = [[1, 1, 1, 2], [2, 1, 1, 3], [3, 2, 2, 5]],
        Step = [1.8, 0.75, 0.32],
        Frame = 0.035,
        Cabin = ("base", "ce"),
        Paint = PaintAt,
        Openings =
        [
            new("base", "bow", "sill", "ridge") { Name = "Windshield", Across = true },
            new("bow", "ce", "sill", "ridge") { Name = "Canopy", Across = true, Kind = HullLid.Canopy, Slides = true, Pane = ("sill", "ridge") },
        ],
    });

    private Dictionary<int, Wing> DrawWings()
    {
        var (y, z, rise, sweep, taper) = Plan.Wing;
        double chord = D.Chord!.Value;
        var wings = DrawWings(
            [new(0, Y(y), Z(z), chord, 0.14, 0.02), new(Half * 0.965, Y(y + rise), Z(z) - chord * sweep, chord * taper, 0.11, 0.015), new(Half, Y(y + rise + 0.02), Z(z) - chord * (sweep + 0.1), chord * taper * 0.62, 0.06, 0.01)],
            side => [Flap(side, (X(Plan.Size.Width / 2) + 0.06) / Half, 0.52), Aileron(side, 0.523, 0.93, Material.Paint2)], material: Material.Paint);
        foreach (var (side, _) in Sides)
        {
            var tip = Aerofoil.Along(wings[side].Sections, 0.97).Edge;
            NavLight(side, tip with { Z = tip.Z - 0.1 }, wings[side].Part);
        }
        return wings;
    }

    private void DrawTail()
    {
        var (fin, root, tip) = (Plan.Fin, Plan.StabilizerRoot, Plan.StabilizerTip);
        string tail = Kit.AddNode(new("Tail", Body, new(0, Y(fin[0].Y), Z(fin[0].Z))) { Part = "tail" });
        Aerofoil.Draw(Kit, tail, Upright(0, [.. fin.Select((f, i) => new FinRib(Y(f.Y), Z(f.Z), f.Chord * Long, i == 2 ? 0.05 : 0.09))]), 0.56, [Rudder(0.02, 0.9, Material.Paint2)], Material.Paint);
        foreach (var (side, _) in Sides)
            Aerofoil.Draw(Kit, tail, Span(side, new(0.02, Y(root.Y), Z(root.Z), root.Chord * Long, 0.09, 0), new(tip.X * Half, Y(root.Y), Z(tip.Z), tip.Chord * Long, 0.08, 0)),
                0.6, [Elevator(side, 0.09, 0.93, Material.Paint2)], Material.Paint, Aerofoil.FromAbove);
        Beacon("Taillight", new(0, Y(fin[2].Y) - 0.01, Z(fin[2].Z) - 0.3), 0.035, tail);
    }

    /// <returns>Its radius.</returns>
    private double DrawTailWheel()
    {
        double r = Radius * 0.42, z = Z(Plan.TailWheel.Z), y = Y(Plan.TailWheel.Y);
        string leg = Kit.AddNode(new("Tail_Wheel", Body, new(0, Hull.PointAt(z, -1).Y, z)) { Part = "fork" });
        Kit.Tube(leg, [new(0, Hull.PointAt(z + 0.1, -1).Y + 0.05, z + 0.1), new(0, y + r * 1.2, z - 0.03), new(0, y, z)], 0.03, Material.Mechanical, 8);
        Tyre("Wheel_T", leg, new(1e-4, y, z), r, 0.1, steer: 0.5);
        return r;
    }
}

/// <summary>A fighter from the last war, with six guns and legs that fold inwards.</summary>
internal sealed class PropellerFighter(BodyKit kit) : LowWing(kit, Measures)
{
    private static LowWingPlan Measures => new()
    {
        Size = (9.15, 3.4, 0.94), Mass = 3400, Floor = 1.42, Propeller = (1.5, 4, 0.62, 0.24), MainWheel = new(0.62, 0.42), TailWheel = new(-4.05, 1.42),
        Keys =
        [
            ("nose", 3.05, 1.56, 1.88, 2.2, 0.33, 2, 2, false),
            ("n1", 2.4, 1.42, 1.86, 2.31, 0.42, 2.2, 2.3, false),
            ("n2", 1.2, 1.32, 1.85, 2.42, 0.46, 2.3, 2.5, false),
            ("base", 0.62, 1.3, 1.86, 2.46, 0.47, 2.3, 2.6, true),
            ("bow", 0.12, 1.3, 1.87, 2.88, 0.47, 2.1, 2.6, true),
            ("c1", -0.65, 1.3, 1.88, 2.96, 0.46, 2.1, 2.6, false),
            ("ce", -1.75, 1.34, 1.9, 2.52, 0.41, 2.2, 2.5, true),
            ("t1", -3, 1.5, 1.96, 2.42, 0.29, 2.1, 2.2, false),
            ("tail", -5.1, 1.84, 2.04, 2.26, 0.08, 2, 2, false),
        ],
        Wing = (1.46, 1.0, 0.34, 0.2, 0.52), Fin = [(2.2, -3.75, 1.5), (3.2, -4.4, 0.95), (3.4, -4.62, 0.62)], StabilizerRoot = (2.22, -3.7, 1.25), StabilizerTip = (0.37, -4.05, 0.72),
    };

    protected override Material PaintAt(double line, double z) => line < -0.4 ? Material.Paint2 : Material.Paint;

    protected override void DrawRest()
    {
        foreach (var (side, letter) in Sides)
        {
            double x = side * Math.Max(X(0.6) + 1.0, Half * 0.29), y = Aerofoil.Along(Wings[side].Sections, Math.Abs(x) / Half).Edge.Y;
            Leg($"{letter}", new(x, y - 0.02, Z(0.62), Radius, 0.2, Folding.In) { Cover = Material.Paint2, CoverWidth = 0.42 });
            StretchLeg(letter, y);
            if (Near) DrawExhaustsAndGuns(side);
        }
        DrawRadiator();
        if (Fine) Kit.Tube(Body, [new(0, Y(2.48), Z(-2.2)), new(0, Y(2.48) + 0.42, Z(-2.32))], 0.012, Material.Trim, 5);
    }

    /// <summary>Makes a leg end where <see cref="AircraftKit.SitDown"/> expects the wheel: the higher up, the less it moves.</summary>
    private void StretchLeg(char letter, double top)
    {
        var (gear, wheel) = ($"Gear_{letter}", $"Wheel_{letter}");
        double down = Y(0.42) - Radius;
        var mesh = Kit.Car.Mesh;
        foreach (int v in mesh.Faces.Where(f => f.Part == gear || f.Part == wheel).SelectMany(f => f.Corners).ToHashSet())
        {
            var p = mesh.Points[v];
            mesh.Points[v] = p with { Y = p.Y + down * Math.Min(1, Math.Max(0, (top - p.Y) / Math.Max(0.1, top - 2 * Radius))) };
        }
        var node = Kit.Car.Nodes[wheel];
        node.Pivot = node.Pivot with { Y = node.Pivot.Y + down };
    }

    private void DrawExhaustsAndGuns(int side)
    {
        for (int i = 0; i < (Fine ? 6 : 3); i++)
        {
            double z = Z(2.5) - i * (Fine ? 0.2 : 0.4) * Long;
            var p = Hull.PointAt(z, 0.3);
            Kit.Tube(Body, [new(side * (p.X - 0.03), p.Y, z), new(side * (p.X + 0.07), p.Y, z - 0.05), new(side * (p.X + 0.09), p.Y, z - 0.15)], 0.032, Material.Mechanical, 6);
        }
        foreach (double at in new[] { 0.4, 0.445, 0.49 })
        {
            var e = Aerofoil.Along(Wings[side].Sections, at).Edge;
            Kit.Tube(Wings[side].Part, [e with { Z = e.Z - 0.15 }, e with { Z = e.Z + 0.2 }], 0.024, Material.Trim, 7);
        }
    }

    private void DrawRadiator()
    {
        (double At, double Size)[] shape = [(0, 0.75), (0.1, 0.95), (0.4, 1), (0.8, 0.7), (1, 0.1)];
        Kit.Pod(Body, [.. shape.Select(q => new PodRing(Z(-0.7) - q.At * Z(2.3), Y(1.34), X(0.27) * q.Size, Y(0.3) * q.Size))], Material.Paint2, 0, 3, 12);
        if (Near) Kit.Box(Body, new(0, Y(1.24), Z(-0.68)), X(0.38), Y(0.26), 0.03, Material.Underbody, 0.05);
    }
}

/// <summary>A crop duster: a hopper in front of the pilot and a spray bar under each wing.</summary>
internal sealed class CropDuster(BodyKit kit) : LowWing(kit, Measures)
{
    private static LowWingPlan Measures => new()
    {
        Size = (9.3, 3.1, 1.06), Mass = 1900, Floor = 1.62, Propeller = (1.35, 3, 0.5, 0.22), MainWheel = new(0.85, 0.42), TailWheel = new(-4.2, 1.12),
        Keys =
        [
            ("nose", 3.75, 1.36, 1.62, 1.88, 0.27, 2, 2, false),
            ("n1", 3.3, 1.2, 1.6, 2.02, 0.42, 2.4, 2.4, false),
            ("n2", 2.1, 1.05, 1.58, 2.2, 0.5, 2.6, 2.6, false),
            ("base", 0.1, 1.0, 1.62, 2.42, 0.53, 2.6, 2.8, true),
            ("bow", -0.42, 1.0, 1.65, 3.02, 0.53, 2.6, 2.8, true),
            ("c1", -0.95, 1.0, 1.66, 3.1, 0.52, 2.6, 2.8, false),
            ("ce", -1.6, 1.04, 1.67, 2.82, 0.47, 2.5, 2.6, true),
            ("t1", -2.8, 1.18, 1.68, 2.24, 0.32, 2.2, 2.3, false),
            ("tail", -4.7, 1.46, 1.68, 1.94, 0.09, 2, 2, false),
        ],
        Wing = (1.12, 1.25, 0.5, 0, 0.88), Fin = [(1.85, -3.4, 1.45), (2.85, -3.98, 1.0), (3.0, -4.15, 0.72)], StabilizerRoot = (1.86, -3.55, 1.2), StabilizerTip = (0.32, -3.7, 0.95),
    };

    protected override Material PaintAt(double line, double z) => line < -0.4 || z > Z(3.3) ? Material.Paint2 : Material.Paint;

    protected override void DrawRest()
    {
        double x = X(0.53) + 0.72, y = Y(0.42), z = Z(0.85), chord = D.Chord!.Value;
        foreach (var (side, letter) in Sides)
        {
            Kit.Strut(Body, new(side * X(0.36), Y(1.08), z), new(side * x, y, z), 0.16, 0.045, Material.Frame);
            Tyre($"Wheel_{letter}", Body, new(side * (x + 0.09), y, z), Radius, 0.22, axle: 1);
            var edge = Aerofoil.Along(Wings[side].Sections, 0.52).Edge;
            foreach (var (back, along) in new[] { (0.0, 0.22), (0.35, 0.62) })
                Kit.Strut(Body, new(side * X(0.5), Y(2.2), Z(0.9) - back), new(edge.X, edge.Y + chord * 0.06, edge.Z - chord * along), 0.09, 0.03, Material.Frame);
            DrawSprayBar(letter, Wings[side]);
        }
        if (!Near) return;
        Kit.Box(Kit.AddNode(new("Hopper_Lid", Body, new(0, Y(2.24), Z(1.0))) { Part = "lid" }), new(0, Y(2.24), Z(1.3)), X(0.52), 0.07, Z(0.7), Material.Trim, 0.02);
        foreach (int side in CarBuild.BothSides)
            Kit.Tube(Body, [new(side * X(0.44), Y(1.72), Z(2.9)), new(side * X(0.58), Y(1.72), Z(2.72)), new(side * X(0.6), Y(1.7), Z(2.4))], [0.08, 0.085, 0.08], Material.Mechanical, 9);
        Kit.Box(Body, new(0, Y(1.06), Z(-0.05)), X(0.4), 0.3, 0.5, Material.Mechanical, 0.08);
        Kit.Strut(Body, new(0, Y(3.05), Z(-0.62)), new(0, Y(2.86), Z(-4.05)), 0.012, 0.012, Material.Trim); // a wire that keeps power lines off the fin
    }

    private void DrawSprayBar(char letter, Wing wing)
    {
        Vec3 Bar(double at, double up = 0)
        {
            var s = Aerofoil.Along(wing.Sections, at);
            return new(s.Edge.X, s.Edge.Y - 0.24 + up, s.Edge.Z - s.Chord.Length * 0.86);
        }
        string bar = Kit.AddNode(new($"Spray_{letter}", wing.Part, Bar(0.5)) { Part = "spraybar" });
        Kit.Tube(bar, [Bar(0.14), Bar(0.9)], 0.022, Material.Chrome, 6);
        if (!Near) return;
        foreach (double at in new[] { 0.2, 0.42, 0.65, 0.85 }) Kit.Tube(bar, [Bar(at), Bar(at, 0.24)], 0.014, Material.Mechanical, 5);
        int n = Fine ? 16 : 6;
        for (int i = 0; i < n; i++)
        {
            var p = Bar(Maths.Lerp(0.17, 0.88, (double)i / (n - 1)));
            Kit.Box(bar, p with { Y = p.Y - 0.045 }, 0.035, 0.09, 0.035, Material.Trim);
        }
    }
}
