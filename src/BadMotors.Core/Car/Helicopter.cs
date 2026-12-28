namespace BadMotors.Core;

/// <summary>A helicopter with seats for five. As a rescue helicopter it has a winch and a searchlight.</summary>
internal sealed class Helicopter : AircraftKit
{
    /// <summary>Half the width of the cabin.</summary>
    private double Cabin => Wide;

    public Helicopter(BodyKit kit) : base(kit, 11, 3.7, 2) { }

    public Drawn Draw()
    {
        var hull = DrawBody();
        DrawEngine();
        double tailRotor = Math.Min(0.95 * High, Y(3.12) - 1.2), rotor = Math.Min(D.Rotor!.Value / 2, -Z(-7.02) - tailRotor - 0.12); // never into the tail rotor
        MainRotor(D.Height, Y(2.95), rotor, 0.06 * rotor);
        DrawTail(tailRotor);
        DrawWheels();
        DrawLamps();
        if (Fine) DrawSmallParts(hull);
        if (D.Rescue)
        {
            DrawWinch();
            DrawSearchlight();
        }
        if (Opens) DrawCabin();
        return Flying(hull, 2400 * Long * (Cabin / 1.02) * High, D.Wheelbase);
    }

    private RoundHull DrawBody() => new(Kit, new()
    {
        Keys =
        [
            Key("tip", 3.3, 1.06, 1.2, 1.34, 0.22, 2, 2),
            Key("n1", 3.2, 0.86, 1.21, 1.52, 0.5, 2.1, 2.2),
            Key("n2", 2.9, 0.68, 1.24, 1.84, 0.76, 2.3, 2.4),
            Key("n3", 2.35, 0.56, 1.28, 2.2, 0.94, 2.6, 2.8),
            Key("n4", 1.6, 0.5, 1.32, 2.44, 1, 3, 3.2),
            Key("n5", 0.8, 0.5, 1.34, 2.5, 1, 3.4, 3.6),
            Key("end", -1.35, 0.52, 1.36, 2.5, 1, 3.4, 3.6),
            Key("b1", -2.4, 0.94, 1.56, 2.44, 0.7, 2.8, 2.8),
            Key("b2", -3.4, 1.42, 1.82, 2.3, 0.34, 2.2, 2.2),
            Key("b3", -6.9, 1.86, 2.03, 2.2, 0.14, 2, 2),
        ],
        Cuts = [("w0", Z(3.02)), ("w1", Z(1.72)), ("c0", Z(1.6)), ("c1", Z(0.78)), ("s0", Z(0.62)), ("s1", Z(-0.92))],
        Lines = [("keel", -1), ("step", -0.52), ("chin", -0.2), ("belt", 0), ("top", 0.47), ("brow", 0.62), ("ridge", 1)],
        Strips = [[1, 1, 1, 1, 1, 1], [2, 1, 1, 2, 1, 2], [3, 2, 1, 4, 1, 3]],
        Step = [2.6, 0.75, 0.36],
        Frame = 0.045,
        SlideOut = 0.11,
        Openings =
        [
            new("w0", "w1", "belt", "ridge") { Name = "Windshield" },
            new("n1", "n3", "step", "chin") { Name = "Window_Chin", Frame = 0.05 },
            new("c0", "c1", "step", "top") { Name = "Door", Kind = HullLid.Door, Pane = ("belt", "top") },
            new("s0", "s1", "step", "top") { Name = "Door_Slide", Kind = HullLid.Door, Slides = true, Pane = ("belt", "top") },
        ],
        Cabin = ("n1", "end"),
        Paint = (t, _) => t < -0.2 ? Material.Paint2 : Material.Paint,
        Inside = Material.Lining,
    });

    /// <summary>The engine room on the roof, with two mouths and two pipes.</summary>
    private void DrawEngine()
    {
        string engine = Kit.AddNode(new("Engine", Body, new(0, Y(2.5), Z(0))) { Part = "engine" });
        HullKey Ring(double z, double bottom, double belt, double top, double width, double upper = 2.6) => Key(null, z, bottom, belt, top, width, upper, 3);
        _ = new RoundHull(Kit, new()
        {
            Keys = [Ring(1.5, 2.34, 2.46, 2.6, 0.3), Ring(1.38, 2.3, 2.48, 2.78, 0.5), Ring(0.9, 2.3, 2.5, 3.0, 0.62), Ring(-0.6, 2.3, 2.52, 3.08, 0.64), Ring(-1.9, 2.2, 2.45, 2.86, 0.5), Ring(-3.1, 2.05, 2.2, 2.36, 0.12, 2)],
            Strips = [[1, 3], [2, 4], [2, 7]],
            Step = [2, 0.8, 0.4],
            Part = engine,
        });
        foreach (int side in CarBuild.BothSides)
        {
            double x = side * Cabin * 0.3, y = Y(2.72);
            if (Near)
            {
                Kit.Tube(engine, [new(x, y, Z(1.1)), new(x, y, Z(1.5)), new(x, y, Z(1.53))], [0.17, 0.18, 0.165], Material.Trim, 14);
                Kit.Tube(engine, [new(x, y, Z(1.5)), new(x, y, Z(1.535))], 0.15, Material.Mechanical, 14);
            }
            Kit.Tube(engine, [new(side * Cabin * 0.4, Y(2.72), Z(-1.0)), new(side * Cabin * 0.62, Y(2.76), Z(-1.25)), new(side * Cabin * 0.8, Y(2.8), Z(-1.55))], [0.12, 0.13, 0.14], Material.Mechanical, 10);
            if (Near) Kit.Tube(engine, [new(side * Cabin * 0.795, Y(2.8), Z(-1.542)), new(side * Cabin * 0.803, Y(2.8), Z(-1.556))], 0.115, Material.Underbody, 10);
        }
    }

    private void DrawTail(double rotor)
    {
        string tail = Kit.AddNode(new("Tail", Body, new(0, Y(2.05), Z(-6.6))) { Part = "tail" });
        WingSection Fin(double y, double z, double chord, double thick) => new(new(0, Y(y), Z(z)), new(0, 0, -chord * Long), Vec3.Right, thick, 0);
        Aerofoil.Draw(Kit, tail, [Fin(2.0, -6.0, 1.12, 0.13), Fin(3.3, -6.92, 0.72, 0.13), Fin(3.42, -7.06, 0.52, 0.13)], (0, 1), Material.Paint);
        Aerofoil.Draw(Kit, tail, [Fin(1.98, -6.35, 0.75, 0.1), Fin(1.45, -6.75, 0.42, 0.1)], (0, 1), Material.Paint);
        Kit.Tube(tail, [new(0, Y(1.46), Z(-6.9)), new(0, Y(1.36), Z(-7.12))], 0.022, Material.Mechanical, 6);
        TailRotor(new(-0.24, Y(3.12), Z(-7.02)), rotor, tail);

        double y = Y(2.04), z = Z(-5.45), reach = 1.15 * High;
        string stabilizer = Kit.AddNode(new("Stabilizer", Body, new(0, y, z)) { Part = "tail", Joint = new(Vec3.Right, -0.2, 0.2), Cycle = [0, 0.18, 0.18, -0.18, -0.18] });
        foreach (var (side, _) in Sides)
        {
            WingSection Rib(double q, double chord, double thick = 0.11) => new(new(side * q * reach, y, z + chord * 0.35), new(0, 0, -chord), Vec3.Up, thick, 0);
            Aerofoil.Draw(Kit, stabilizer, [Rib(0, 0.62), Rib(0.94, 0.5), Rib(1, 0.34, 0.05)], (0, 1), Material.Paint, Aerofoil.FromAbove);
            NavLight(side, new(side * Cabin, Y(1.0), Z(0.7)), Body);
        }
    }

    /// <summary>Two wheels that carry it, and a pair in front that steers.</summary>
    private void DrawWheels()
    {
        double z = Z(-0.95), x = Cabin + 0.38, r = Radius;
        foreach (var (side, letter) in Sides)
        {
            Tyre($"Wheel_R{letter}", Body, new(side * x, r, z), r, 0.2, axle: 1);
            Kit.Tube(Body, [new(side * Cabin * 0.8, Y(0.78), z), new(side * (x - 0.1), r, z)], 0.05, Material.Mechanical, 8);
            Kit.Tube(Body, [new(side * Cabin * 0.8, Y(0.78), z + 0.6), new(side * (x - 0.1), r, z + 0.02)], 0.035, Material.Mechanical, 7);
            Kit.Tube(Body, [new(side * (x - 0.13), r, z), new(side * (x - 0.13), r + 0.35, z), new(side * Cabin * 0.97, Y(1.3), z)], 0.045, Material.Mechanical, 9);
        }
        double front = z + D.Wheelbase, small = r * 0.72;
        string leg = Kit.AddNode(new("Nose_Leg", Body, new(0, Y(0.7), front)) { Part = "fork", Joint = new(Vec3.Up, -0.6, 0.6), Cycle = [0, 0, 0.4, -0.4, 0] });
        Kit.Tube(leg, [new(0, Y(0.85), front), new(0, small, front)], 0.05, Material.Mechanical, 9);
        Kit.Tube(leg, [new(-0.1, small, front), new(0.1, small, front)], 0.03, Material.Mechanical, 7);
        foreach (var (side, letter) in Sides) Tyre($"Wheel_F{letter}", leg, new(side * 0.15, small, front), small, 0.13, steer: 0.6);
    }

    private void DrawLamps()
    {
        if (Near)
        {
            Lamp("Headlight_C", Body, new(0, Y(0.72), Z(2.72)), 0.075, 1);
            foreach (int side in CarBuild.BothSides) Kit.Box(Body, new(side * (Cabin + 0.03), Y(0.62), Z(0.2)), 0.18, 0.03, Z(1.9), Material.Mechanical); // a step
        }
        double z = Z(-4.2);
        Kit.Tube(Kit.AddNode(new("Taillight", Body, new(0, Y(2.2), z)) { Light = "tail" }), [new(0, Y(2.2), z), new(0, Y(2.3), z), new(0, Y(2.34), z)], [0.06, 0.055, 0.02], Material.LightTail, 10);
    }

    private void DrawSmallParts(RoundHull hull)
    {
        Kit.Tube(Body, [new(0, Y(1.2), Z(3.28)), new(0, Y(1.2), Z(3.3))], 0.05, Material.Trim, 8);
        foreach (int side in CarBuild.BothSides)
        {
            Kit.Tube(Body, [.. new[] { -1.0, -1.7, -2.4 }.Select(z => // the rail of the sliding door
            {
                var p = hull.PointAt(Z(z), 0.2);
                return new Vec3(side * (p.X + 0.012), Y(1.8), p.Z);
            })], 0.022, Material.Trim, 6);
            Kit.Strut(Body, new(side * 0.12, Y(1.5), Z(3.08)), new(side * 0.36, Y(1.98), Z(2.62)), 0.014, 0.014, Material.Trim); // wiper
        }
    }

    /// <summary>A winch over the left door, with a hook on a rope.</summary>
    private void DrawWinch()
    {
        double w = Cabin, x = w + 0.42, y = Y(2.42), z = Z(-0.1), hook = y - 0.5, rope = x + 0.09;
        string winch = Kit.AddNode(new("Winch", Body, new(w, y, z)) { Part = "winch" });
        Kit.Strut(winch, new(w * 0.8, y + 0.06, z), new(x + 0.1, y + 0.06, z), 0.12, 0.09, Material.Paint2);
        Kit.Strut(winch, new(w * 0.97, y - 0.3, z), new(x - 0.05, y + 0.03, z), 0.05, 0.05, Material.Mechanical);
        Kit.Tube(winch, [new(x, y, z - 0.16), new(x, y, z + 0.16)], 0.1, Material.Mechanical, 12);

        double down = Maths.Fixed(0.35 - hook, 3);
        string end = Kit.AddNode(new("Winch_Hook", Body, new(rope, hook, z)) { Part = "hook", Joint = new(Vec3.Up, Maths.Fixed(0.25 - hook, 3), 0, Slides: true), Cycle = [0, 0, down, down, 0] });
        string line = Kit.AddNode(new("Winch_Rope", Body, new(rope, y, z)) { Part = "rope", Reaches = "Winch_Hook" });
        Kit.Tube(line, [new(rope, y, z), new(rope, hook, z)], 0.012, Material.Trim, 5);
        Kit.Tube(end, [new(rope, hook + 0.03, z), new(rope, hook - 0.06, z)], 0.035, Material.Mechanical, 8);
        Kit.Tube(end, [new(rope, hook - 0.05, z), new(rope, hook - 0.1, z + 0.05), new(rope, hook - 0.16, z), new(rope, hook - 0.12, z - 0.05)], 0.012, Material.Chrome, 5);
    }

    private void DrawSearchlight()
    {
        double x = -Cabin * 0.45, y = Y(0.42);
        string light = Kit.AddNode(new("Searchlight", Body, new(x, y, Z(2.0))) { Light = "head" });
        Kit.Tube(light, [new(x, y, Z(1.9)), new(x, y, Z(2.0)), new(x, y, Z(2.12))], [0.07, 0.14, 0.15], Material.Trim, 12);
        Kit.Tube(light, [new(x, y, Z(2.12)), new(x, y, Z(2.12) + 0.012)], 0.13, Material.LightHead, 12);
        Kit.Tube(Body, [new(x, Y(0.56), Z(2.0)), new(x, Y(0.44), Z(2.0))], 0.03, Material.Mechanical, 6);
    }

    private void DrawCabin()
    {
        double y = Y(0.68), w = Cabin;
        Kit.Box(Body, new(0, y, Z(0.45)), w * 1.5, 0.03, Z(3.4), Material.Interior);
        foreach (int side in CarBuild.BothSides)
        {
            double x = side * w * 0.44, z = Z(1.35);
            Chair(side > 0 ? "Seat_Pilot" : "Seat_Copilot", x, y, z);
            Kit.Tube(Body, [new(x, y, z + 0.42), new(x, y + 0.35, z + 0.5), new(x, y + 0.62, z + 0.38)], 0.016, Material.Trim, 6);
        }
        double back = Z(-0.95);
        string bench = Kit.AddNode(new("Seat_Rear", Body, new(0, y, back)) { Part = "seat" });
        Kit.Box(bench, new(0, y + 0.3, back), w * 1.6, 0.14, 0.46, Material.Seat, 0.05);
        Kit.Box(bench, new(0, y + 0.68, back - 0.25), w * 1.6, 0.6, 0.1, Material.Seat, 0.05);
        Kit.Box(bench, new(0, y + 0.12, back), w * 1.4, 0.22, 0.36, Material.Plastic);
        Kit.Box(Body, new(0, Y(1.16), Z(2.3)), w * 1.0, 0.34, 0.2, Material.Plastic, 0.05);
        Kit.Box(Body, new(0, Y(0.9), Z(2.1)), 0.3, 0.42, 0.7, Material.Plastic, 0.04);
        if (!Fine) return;
        for (int i = 0; i < 5; i++) Kit.Tube(Body, [new((i - 2) * 0.16, Y(1.2), Z(2.3) - 0.1), new((i - 2) * 0.16, Y(1.2), Z(2.3) - 0.108)], 0.058, Material.Chrome, 10);
    }
}
