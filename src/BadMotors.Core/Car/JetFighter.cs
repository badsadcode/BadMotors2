namespace BadMotors.Core;

/// <summary>A jet fighter with one seat, one engine and a tank under each wing.</summary>
internal sealed class JetFighter : AircraftKit
{
    public JetFighter(BodyKit kit) : base(kit, 14.6, 4.6, 1.44) { }

    public Drawn Draw()
    {
        var hull = DrawBody();
        DrawNose();
        foreach (int side in CarBuild.BothSides) DrawIntake(side);
        DrawNozzle();
        DrawWings();
        DrawTail();
        double wheelbase = DrawWheels();
        if (Near)
        {
            Lamp("Headlight_C", Body, new(0, Y(1.05), Z(3.3) + 0.1), 0.06, 1);
            Kit.Car.Nodes["Headlight_C"].MoveTo("Gear_N");
            Kit.Tube(Body, [new(X(0.4), Y(2.12), Z(4.2)), new(X(0.43), Y(2.12), Z(4.75))], 0.035, Material.Trim, 7); // the gun
        }
        return Flying(hull, 8200 * Long * Wide * High * (Half / 4.7), wheelbase);
    }

    private RoundHull DrawBody() => new(Kit, new()
    {
        Keys =
        [
            Key("tip", 7.25, 1.86, 1.9, 1.94, 0.05, 2, 2),
            Key("r1", 6.5, 1.71, 1.9, 2.07, 0.19, 2, 2),
            Key("r2", 5.4, 1.54, 1.92, 2.25, 0.37, 2, 2.1),
            Key("base", 4.55, 1.44, 1.95, 2.38, 0.47, 2.2, 2.4, true),
            Key("bow", 3.75, 1.38, 1.98, 2.84, 0.52, 2.1, 2.6, true),
            Key("c1", 2.9, 1.35, 2, 2.96, 0.56, 2.1, 2.8),
            Key("ce", 1.6, 1.32, 2, 2.76, 0.62, 2.2, 3, true),
            Key("m", 0, 1.3, 1.95, 2.64, 0.7, 2.4, 3),
            Key("a", -2.5, 1.34, 1.95, 2.56, 0.72, 2.4, 2.8),
            Key("b", -4.8, 1.42, 1.95, 2.46, 0.6, 2.2, 2.3),
            Key("end", -5.7, 1.5, 1.95, 2.4, 0.46, 2, 2),
        ],
        Cuts = [("fl", Z(-0.4))],
        Lines = [("keel", -1), ("low", -0.35), ("belt", 0), ("sill", 0.3), ("ridge", 1)],
        Strips = [[1, 1, 1, 2], [2, 1, 1, 3], [4, 2, 2, 5]],
        Step = [2.4, 0.95, 0.42],
        Frame = 0.045,
        Cabin = ("base", "ce"),
        Paint = (t, z) => z > Z(6.1) ? Material.Trim : t < -0.3 ? Material.Paint2 : Material.Paint,
        Openings =
        [
            new("base", "bow", "sill", "ridge") { Name = "Windshield", Across = true },
            new("bow", "ce", "sill", "ridge") { Name = "Canopy", Across = true, Kind = HullLid.Canopy, Pane = ("sill", "ridge") },
        ],
    });

    private void DrawNose()
    {
        Kit.Tube(Body, [new(0, Y(1.9), Z(7.2)), new(0, Y(1.9), Z(7.75))], [0.022, 0.006], Material.Mechanical, 6);
        Cockpit(new(0, Y(1.52), Z(2.6)), new(Z(3.75), Y(2.32)), X(0.7));
        if (Opens) Kit.Box(Body, new(0, Y(1.5), Z(3)), X(0.76), 0.03, Z(2.4), Material.Interior);
    }

    /// <summary>A square mouth on the flank, and the duct behind it.</summary>
    private void DrawIntake(int side)
    {
        HullKey Ring(double z, double bottom, double belt, double top, double width, double boxy = 6) => Key(null, z, bottom, belt, top, width, boxy, boxy);
        _ = new RoundHull(Kit, new()
        {
            X = side * X(0.76),
            Keys = [Ring(1.5, 1.42, 1.9, 2.38, 0.3), Ring(1.35, 1.4, 1.9, 2.4, 0.33), Ring(0.5, 1.34, 1.9, 2.42, 0.36), Ring(-1.5, 1.34, 1.9, 2.36, 0.34, 4), Ring(-4.4, 1.6, 1.92, 2.2, 0.1, 3)],
            Strips = [[1, 1], [2, 2], [3, 3]],
            Step = [3, 1.4, 0.7],
            Paint = (t, _) => t < -0.4 ? Material.Paint2 : Material.Paint,
            Mouth = Near ? 0.5 : 0,
        });
    }

    private void DrawNozzle()
    {
        Vec3 At(double t) => new(0, Y(1.95), Z(-5.6 - t));
        string nozzle = Kit.AddNode(new("Nozzle", Body, At(0)) { Part = "engine" });
        Kit.Tube(nozzle, [At(0), At(0.5), At(1.05)], [X(0.5), X(0.5), X(0.4)], Material.Mechanical, 20);
        Kit.Tube(nozzle, [At(1.04), At(1.06)], X(0.34), Material.Underbody, 18);
        if (!Fine) return;
        for (int i = 0; i < 12; i++)
        {
            double a = i / 12.0 * Math.PI * 2;
            Kit.Tube(nozzle, [new(Math.Sin(a) * X(0.5), Y(1.95) + Math.Cos(a) * X(0.5), Z(-6.1)), new(Math.Sin(a) * X(0.405), Y(1.95) + Math.Cos(a) * X(0.405), Z(-6.65))], 0.022, Material.Trim, 4);
        }
    }

    private void DrawWings()
    {
        double root = X(0.62), front = Z(1.3), chord = D.Chord!.Value;
        var wings = DrawWings(
            [new(root, Y(2.02), front, chord, 0.05, 0.005), new(Maths.Lerp(root, Half, 0.5), Y(1.99), front - chord * 0.42, chord * 0.6, 0.05, 0.005), new(Half * 0.985, Y(1.96), front - chord * 0.79, chord * 0.24, 0.045, 0.005)],
            side => [Flap(side, 0.06, 0.5), Aileron(side, 0.505, 0.94)], 0.78, Material.Paint);
        foreach (var (side, letter) in Sides)
        {
            var (part, sections) = wings[side];
            var tip = Aerofoil.Along(sections, 1).Edge;
            DrawRocket(part, new(side * (Half - 0.03), tip.Y, tip.Z + 0.75), 2.7 * Long, 0.065);
            NavLight(side, new(side * (Half - 0.12), tip.Y + 0.02, tip.Z - 0.05), part);
            DrawTank(part, letter, Aerofoil.Along(sections, 0.42).Edge);
        }
    }

    private void DrawRocket(string part, Vec3 nose, double length, double radius)
    {
        Vec3 At(double z) => nose with { Z = nose.Z + z };
        Kit.Tube(part, [At(0), At(-0.18 * Long), At(-length)], [radius * 0.2, radius, radius], Material.Paint2, 9);
        Kit.Tube(part, [At(0.02), At(-0.07)], [radius * 0.1, radius * 0.5], Material.Trim, 7);
        if (!Near) return;
        foreach (var (fin, size, reach) in new[] { (nose.Z - 0.5 * Long, 0.16, 0.13), (nose.Z - length + 0.32, 0.3, 0.19) })
        {
            Kit.Box(part, nose with { Z = fin }, reach * 2.4, 0.012, size, Material.Paint2);
            Kit.Box(part, nose with { Z = fin }, 0.012, reach * 2.4, size, Material.Paint2);
        }
    }

    /// <summary>A tank that can be dropped, on a pylon.</summary>
    private void DrawTank(string wing, char letter, Vec3 edge)
    {
        const double pylon = 1.5;
        var (x, y) = (edge.X, edge.Y);
        double z = edge.Z - 0.55;
        Kit.Box(wing, new(x, y - 0.17, z - pylon * 0.4), 0.07, 0.3, pylon * 0.8, Material.Paint);
        string tank = Kit.AddNode(new($"Tank_{letter}", wing, new(x, y - 0.3, z - 0.5)) { Part = "droptank" });
        (double At, double Size)[] shape = [(0, 0.05), (0.1, 0.55), (0.3, 1), (0.65, 1), (0.9, 0.5), (1, 0.08)];
        Kit.Pod(tank, [.. shape.Select(s => new PodRing(z + 1.15 * Long - s.At * 3.9 * Long, y - 0.52, 0.24 * s.Size, 0.24 * s.Size))], Material.Paint2, x, 2, 14);
    }

    private void DrawTail()
    {
        foreach (var (side, letter) in Sides) // these turn as a whole
        {
            double root = X(0.5);
            string part = Kit.AddNode(new($"Stabilizer_{letter}", Body, new(side * root, Y(1.86), Z(-5))) { Part = "tail", Joint = new(Vec3.Right, -0.35, 0.35), Cycle = Times(Pitch, 0.28) });
            Aerofoil.Draw(Kit, part, Span(side, new(root, Y(1.86), Z(-3.9), 2.0 * Long, 0.05, 0), new(Half * 0.6, Y(1.84), Z(-5.45), 0.8 * Long, 0.045, 0)), (0, 1), Material.Paint, Aerofoil.FromAbove);
        }
        string tail = Kit.AddNode(new("Tail", Body, new(0, Y(2.45), Z(-4))) { Part = "tail" });
        Aerofoil.Draw(Kit, tail, Upright(0, new(Y(2.42), Z(-2.7), 3.1 * Long, 0.055), new(Y(4.35), Z(-4.85), 1.35 * Long, 0.05), new(D.Height, Z(-5.1), 1.0 * Long, 0.04)), 0.72, [Rudder(0.08, 0.8)], Material.Paint);
        Beacon("Taillight", new(0, D.Height - 0.01, Z(-5.6)), 0.035, tail);
        if (!Near) return;
        foreach (int side in CarBuild.BothSides)
            Aerofoil.Draw(Kit, Body, Upright(side * X(0.42), new(Y(1.42), Z(-3.6), 1.4 * Long, 0.05), new(Y(1.0), Z(-4.1), 0.75 * Long, 0.05)), (0, 1), Material.Paint2);
    }

    private double DrawWheels()
    {
        double front = Z(3.3), back = Z(-1.5), r = Radius, nose = Y(1.42) + r * 0.8, main = Y(1.36) + r * 1.02;
        Leg("N", new(0, nose, front, r * 0.75, 0.16, Folding.Front) { Cover = Material.Paint2, Gap = nose - Y(1.36), Steer = 0.6, CoverWidth = 0.36 });
        foreach (var (side, letter) in Sides)
            Leg($"{letter}", new(side * X(0.68), main, back, r, 0.22, Folding.Front) { Cover = Material.Paint2, Gap = main - Y(1.33), Thick = 0.06, CoverWidth = 0.42 });
        return front - back;
    }
}
