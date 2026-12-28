namespace BadMotors.Core;

/// <summary>A flying boat with two engines on a high wing. It scoops up water and drops it on fires.</summary>
internal sealed class WaterBomber : AircraftKit
{
    /// <summary>Height and front edge of the wing, and its chord.</summary>
    private readonly double _wing, _front, _chord;

    public WaterBomber(BodyKit kit) : base(kit, 19.8, 8.9, 2.6) => (_wing, _front, _chord) = (Y(4.2), Z(2.0), D.Chord!.Value);

    public Drawn Draw()
    {
        var hull = DrawBody();
        var wings = DrawWings(
            [new(0, _wing, _front, _chord, 0.15, 0.03), new(Half * 0.97, _wing + 0.1, _front, _chord, 0.14, 0.03), new(Half, _wing + 0.1, _front - _chord * 0.12, _chord * 0.72, 0.07, 0.01)],
            side => [Flap(side, X(1.35) / Half, 0.6), Aileron(side, 0.603, 0.95, Material.Paint2)], material: Material.Paint);
        foreach (var (side, letter) in Sides)
        {
            var (part, sections) = wings[side];
            var tip = Aerofoil.Along(sections, 0.985).Edge;
            NavLight(side, tip with { Z = tip.Z - 0.15 }, part);
            DrawEngine(side, letter, part);
            DrawFloat(letter, part, Aerofoil.Along(sections, 0.8).Edge.X);
            Leg($"{letter}", new(side * (X(1.3) + 0.22), Y(1.95), Z(-0.7), Radius, 0.36, Folding.Back) { Thick = 0.08 });
            Kit.Strut(Body, new(side * X(1.05), Y(2.0), Z(-0.7)), new(side * (X(1.3) + 0.24), Y(1.95), Z(-0.7)), 0.22, 0.22, Material.Mechanical);
            DrawWaterDoor(side, letter, hull);
        }
        DrawTail();
        Leg("N", new(0, Y(1.6), Z(6.6), Radius * 0.72, 0.2, Folding.Back) { Wheels = 2, Steer = 0.8, Thick = 0.07 });
        if (Near) DrawNose();
        if (Opens)
        {
            double y = Y(1.75);
            Kit.Box(Body, new(0, y - 0.02, Z(5.4)), X(1.9), 0.03, Z(3.0), Material.Interior);
            TwoPilots(X(0.5), y, Z(5.5), new(Z(6.55), y + 0.82), X(0.85));
        }
        return Flying(hull, 12200 * Long * High * Wide, Z(7.3));
    }

    private RoundHull DrawBody() => new(Kit, new()
    {
        Keys =
        [
            Key("tip", 9.3, 2.2, 2.3, 2.42, 0.1, 2, 2),
            Key("n0", 9.18, 1.84, 2.3, 2.7, 0.4, 2, 1.9),
            Key("n1", 8.9, 1.5, 2.3, 2.95, 0.68, 2.2, 1.7),
            Key("n2", 7.9, 1.05, 2.25, 3.25, 1.1, 2.4, 1.6),
            Key("base", 7.0, 0.88, 2.25, 3.42, 1.24, 2.6, 1.6, true),
            Key("bow", 6.1, 0.8, 2.28, 4.0, 1.29, 2.7, 1.6, true),
            Key("m1", 4, 0.74, 2.3, 4.05, 1.3, 3, 1.7),
            Key("step", -1.2, 0.78, 2.3, 4.05, 1.3, 3, 1.7, true),
            Key("s2", -1.75, 1.12, 2.35, 4.03, 1.27, 3, 1.8, true),
            Key("t1", -5.2, 1.85, 2.75, 3.92, 0.92, 2.6, 2),
            Key("tail", -9.6, 2.95, 3.3, 3.75, 0.2, 2, 2),
        ],
        Cuts = [("s0", Z(5.95)), ("s1", Z(5.1)), ("d0", Z(4.85)), ("d1", Z(4.0)), ("cz", Z(3.8))],
        Lines = [("keel", -1), ("chine", -0.42), ("belt", 0), ("sill", 0.1), ("top", 0.46), ("ridge", 1)],
        Strips = [[1, 1, 1, 1, 2], [2, 1, 1, 1, 2], [3, 2, 1, 3, 4]],
        Step = [3.4, 1.4, 0.62],
        Frame = 0.06,
        Inside = Material.Lining,
        SlideOut = 0.12,
        Cabin = ("base", "cz"),
        Paint = (t, z) => t < -0.42 || (z < Z(-1.5) && z > Z(-4.2) && t < 0.62) || z < Z(-8.2) ? Material.Paint2 : Material.Paint,
        Openings =
        [
            new("base", "bow", "sill", "ridge") { Name = "Windshield" },
            new("s0", "s1", "sill", "top"),
            new("d0", "d1", "chine", "top") { Name = "Door", Kind = HullLid.Door, Pane = ("sill", "top") },
        ],
    });

    private void DrawEngine(int side, char letter, string wing)
    {
        double wanted = 1.95 * High * 0.96, x = Math.Max(X(1.3) + wanted + 0.25, Half * 0.23), radius = Math.Min(wanted, x - X(1.3) - 0.15);
        (double At, double Wide, double High)[] shape = [(0, 0.55, 0.6), (0.06, 0.85, 0.85), (0.3, 1, 1), (0.62, 0.95, 0.85), (1, 0.15, 0.2)];
        string engine = Kit.AddNode(new($"Engine_{letter}", wing, new(side * x, _wing, _front)) { Part = "engine" });
        Kit.Pod(engine, [.. shape.Select(q => new PodRing(_front + 1.75 * Long - q.At * 4.7 * Long, _wing + 0.02, 0.55 * q.Wide, 0.62 * q.High))], Material.Paint2, side * x, 2.4, 16);
        DrawAirscrew($"Propeller_{letter}", new(side * x, _wing + 0.02, _front + 1.85 * Long), new(radius, 4, 0.27, 0.62, 0.3) { Spinner = Material.Paint, Tips = Material.Paint2, Start = 0.4 }, wing);
        if (!Near) return;
        Kit.Box(wing, new(side * x, _wing - 0.42, _front + 1.45 * Long), 0.5, 0.24, 0.5, Material.Underbody, 0.08);
        Kit.Tube(wing, [new(side * (x + 0.42), _wing + 0.1, _front + 0.7 * Long), new(side * (x + 0.62), _wing + 0.12, _front + 0.45 * Long), new(side * (x + 0.65), _wing + 0.13, _front + 0.1 * Long)], [0.12, 0.13, 0.12], Material.Mechanical, 9);
    }

    /// <summary>A float that keeps the wing tip out of the water.</summary>
    private void DrawFloat(char letter, string wing, double x)
    {
        double y = _wing - 1.15 * High;
        string part = Kit.AddNode(new($"Float_{letter}", wing, new(x, _wing, _front - 0.5)) { Part = "float" });
        (double At, double Wide, double High)[] shape = [(0, 0.1, 0.2), (0.12, 0.6, 0.7), (0.4, 1, 1), (0.75, 0.8, 0.7), (1, 0.1, 0.1)];
        Kit.Pod(part, [.. shape.Select(q => new PodRing(_front + 0.7 * Long - q.At * 2.9 * Long, y - q.High * 0.05, 0.3 * q.Wide, 0.33 * q.High))], Material.Paint2, x, 2.2, 12);
        foreach (double z in new[] { 0, -0.95 * Long }) Kit.Strut(part, new(x, y + 0.2, _front - 0.15 + z), new(x, _wing - 0.05, _front - 0.35 + z), 0.1, 0.05, Material.Frame, Vec3.Right);
    }

    /// <summary>The flap in the belly that lets the water out.</summary>
    private void DrawWaterDoor(int side, char letter, RoundHull hull)
    {
        double z = Z(1.2);
        string door = Kit.AddNode(new($"Water_Door_{letter}", Body, new(side * X(0.72), Y(1.02), z))
        {
            Part = "door", Joint = new(Vec3.Ahead, side > 0 ? 0 : -1.2, side > 0 ? 1.2 : 0), Cycle = [0, 0, 0, 1.1 * side, 1.1 * side, 0, 0, 0],
        });
        Vec3 Skin(double line)
        {
            var p = hull.PointAt(z, line);
            return new(side * p.X, p.Y - 0.012, z);
        }
        Kit.Strut(door, Skin(-0.8), Skin(-0.5), Z(1.5), 0.02, Material.Paint2, Vec3.Up);
    }

    private void DrawTail()
    {
        string tail = Kit.AddNode(new("Tail", Body, new(0, Y(3.7), Z(-8))) { Part = "tail" });
        Aerofoil.Draw(Kit, tail, Upright(0, new(Y(3.55), Z(-6.5), 3.6 * Long, 0.1), new(Y(8.5), Z(-8.3), 2.1 * Long, 0.1), new(D.Height, Z(-8.6), 1.6 * Long, 0.06)), 0.62, [Rudder(0.12, 0.9, Material.Paint)], Material.Paint);
        foreach (var (side, _) in Sides)
            Aerofoil.Draw(Kit, tail, Span(side, new(0.02, Y(5.9), Z(-7.6), 2.0 * Long, 0.1, 0), new(Half * 0.36, Y(5.9), Z(-7.7), 1.75 * Long, 0.09, 0)), 0.62, [Elevator(side, 0.12, 0.95, Material.Paint2)], Material.Paint, Aerofoil.FromAbove);
        Beacon("Taillight", new(0, D.Height - 0.01, Z(-9.4)), 0.07, tail);
    }

    private void DrawNose()
    {
        foreach (var (side, letter) in Sides)
        {
            Lamp($"Headlight_{letter}", Body, new(side * 0.32, Y(2.45), Z(9.12)), 0.09, 1);
            if (Fine) Kit.Strut(Body, new(side * 0.2, Y(3.36), Z(7.1)), new(side * 0.6, Y(3.75), Z(6.5)), 0.02, 0.02, Material.Trim); // wiper
        }
    }
}
