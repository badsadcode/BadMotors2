namespace BadMotors.Core;

/// <summary>An attack helicopter: two seats in line, stub wings, and a gun under the chin that follows the pilot's eyes.</summary>
internal sealed class Gunship : AircraftKit
{
    public Gunship(BodyKit kit) : base(kit, 13.4, 3.9, 1.36) { }

    public Drawn Draw()
    {
        var hull = DrawBody();
        DrawSeats();
        foreach (int side in CarBuild.BothSides) DrawEngine(side);
        DrawGearbox();
        DrawRotorsAndTail();
        foreach (var (side, letter) in Sides) DrawStubWing(side, letter);
        DrawGun(hull);
        DrawSensor();
        double wheelbase = DrawWheels();
        Beacon("Taillight", new(0, Y(3.54), Z(-7.8)), 0.045, "Tail");
        if (Fine) foreach (int side in CarBuild.BothSides) Kit.Strut(Body, new(side * 0.08, Y(1.96), Z(3.9)), new(side * 0.2, Y(2.3), Z(3.55)), 0.013, 0.013, Material.Trim); // wiper
        return Flying(hull, 5200 * Long * Wide * High, wheelbase);
    }

    private RoundHull DrawBody() => new(Kit, new()
    {
        Keys =
        [
            Key("tip", 4.95, 1.2, 1.35, 1.52, 0.2, 2.4, 2.2),
            Key("n1", 4.6, 0.98, 1.36, 1.74, 0.42, 2.6, 2.4),
            Key("base", 3.95, 0.84, 1.4, 1.92, 0.55, 2.8, 2.8, true),
            Key("b1", 3.3, 0.78, 1.45, 2.5, 0.6, 3.4, 3, true),
            Key("b2", 2.1, 0.74, 1.5, 2.6, 0.63, 3.4, 3, true),
            Key("b3", 1.65, 0.73, 1.55, 3.02, 0.65, 3.4, 3, true),
            Key("ce", 0.45, 0.72, 1.6, 3.08, 0.68, 3.4, 3, true),
            Key("m", -0.6, 0.74, 1.65, 2.98, 0.68, 3, 3),
            Key("t0", -2.2, 1.05, 1.8, 2.76, 0.48, 2.6, 2.6),
            Key("t1", -3.6, 1.55, 2.0, 2.52, 0.28, 2.3, 2.3),
            Key("tail", -8.0, 1.95, 2.16, 2.4, 0.13, 2, 2),
        ],
        Cuts = [("a0", Z(3.2)), ("a1", Z(2.25)), ("c0", Z(1.55)), ("c1", Z(0.6))],
        Lines = [("keel", -1), ("low", -0.3), ("belt", 0), ("sill", 0.16), ("top", 0.62), ("ridge", 1)],
        Strips = [[1, 1, 1, 1, 1], [2, 1, 1, 2, 1], [3, 2, 1, 4, 2]],
        Step = [2.6, 0.9, 0.38],
        Frame = 0.035,
        Cabin = ("base", "ce"),
        Paint = (t, _) => t < -0.3 ? Material.Paint2 : Material.Paint,
        Openings =
        [
            new("base", "b1", "sill", "ridge") { Name = "Windshield", Across = true },
            new("a0", "a1", "sill", "top") { Name = "Door_F", Kind = HullLid.Door, Pane = ("sill", "top") },
            new("b2", "b3", "top", "ridge") { Name = "Window_Step", Across = true },
            new("c0", "c1", "sill", "top") { Name = "Door_R", Kind = HullLid.Door, Pane = ("sill", "top") },
        ],
    });

    /// <summary>The gunner in front, the pilot behind and higher up.</summary>
    private void DrawSeats()
    {
        Cockpit(new(0, Y(1.02), Z(2.65)), new(Z(3.5), Y(1.72)), X(0.8), "Seat_Gunner");
        Cockpit(new(0, Y(1.4), Z(1.0)), new(Z(1.8), Y(2.2)), X(0.8));
        if (!Opens) return;
        Kit.Box(Body, new(0, Y(1.0), Z(2.7)), X(0.95), 0.03, Z(1.7), Material.Interior);
        Kit.Box(Body, new(0, Y(1.38), Z(1.05)), X(0.95), 0.03, Z(1.2), Material.Interior);
    }

    private HullKey Ring(double z, double bottom, double belt, double top, double width) => Key(null, z, bottom, belt, top, width, 2.6, 2.6);

    private void DrawEngine(int side)
    {
        double x = side * X(0.78);
        _ = new RoundHull(Kit, new()
        {
            X = x,
            Keys = [Ring(0.85, 2.42, 2.66, 2.9, 0.24), Ring(0.6, 2.36, 2.66, 2.98, 0.31), Ring(-0.6, 2.32, 2.66, 3.02, 0.34), Ring(-1.9, 2.42, 2.66, 2.92, 0.24)],
            Strips = [[1, 1], [2, 2], [4, 4]],
            Step = [2.4, 0.9, 0.45],
            Mouth = Near ? 0.25 : 0,
        });
        Kit.Tube(Body, [new(x, Y(2.68), Z(-1.8)), new(x * 1.12, Y(2.72), Z(-2.2)), new(x * 1.35, Y(2.78), Z(-2.5))], [X(0.2), X(0.19), X(0.18)], Material.Mechanical, 12);
        if (Near) Kit.Tube(Body, [new(x * 1.34, Y(2.778), Z(-2.49)), new(x * 1.358, Y(2.783), Z(-2.512))], X(0.145), Material.Underbody, 12);
    }

    private void DrawGearbox() => _ = new RoundHull(Kit, new()
    {
        Keys = [Ring(1.3, 2.9, 3.0, 3.1, 0.2), Ring(0.9, 2.85, 3.02, 3.28, 0.36), Ring(-0.4, 2.8, 3.0, 3.34, 0.4), Ring(-2.4, 2.6, 2.75, 2.9, 0.2)],
        Strips = [[1, 2], [1, 3], [2, 5]],
        Step = [2.4, 1, 0.5],
    });

    private void DrawRotorsAndTail()
    {
        double small = Math.Min(1.12 * High, Y(3.25) - 1.35);
        var hub = new Vec3(-0.24, Y(3.25), Z(-7.75));
        MainRotor(D.Height, Y(3.2), Math.Min(D.Rotor!.Value / 2, -hub.Z - small - 0.12), 0.42);
        string tail = Kit.AddNode(new("Tail", Body, new(0, Y(2.2), Z(-7.4))) { Part = "tail" });
        TailRotor(hub, small, tail, 4);
        Aerofoil.Draw(Kit, tail, Upright(0, new(Y(2.1), Z(-6.75), 1.25 * Long, 0.13), new(Y(3.4), Z(-7.45), 0.75 * Long, 0.12), new(Y(3.55), Z(-7.6), 0.55 * Long, 0.07)), (0, 1), Material.Paint);
        string stabilizer = Kit.AddNode(new("Stabilizer", Body, new(0, Y(2.15), Z(-7.0))) { Part = "tail", Joint = new(Vec3.Right, -0.2, 0.2), Cycle = Times(Pitch, 0.18) });
        foreach (var (side, _) in Sides)
            Aerofoil.Draw(Kit, stabilizer, Span(side, new(0, Y(2.15), Z(-6.8), 0.6 * Long, 0.11, 0), new(1.35 * High, Y(2.15), Z(-6.9), 0.45 * Long, 0.1, 0)), (0, 1), Material.Paint, Aerofoil.FromAbove);
    }

    /// <summary>A rocket pod and four missiles under each.</summary>
    private void DrawStubWing(int side, char letter)
    {
        double root = X(0.55), tip = D.Width / 2;
        string wing = Kit.AddNode(new($"Wing_{letter}", Body, new(side * X(0.6), Y(1.62), Z(0))) { Part = "wing" });
        Aerofoil.Draw(Kit, wing, Span(side, new(root, Y(1.66), Z(0.45), 1.15 * Long, 0.14, 0), new(tip, Y(1.58), Z(0.25), 0.85 * Long, 0.12, 0)), (0, 1), Material.Paint, Aerofoil.FromAbove);
        NavLight(side, new(side * tip, Y(1.58), Z(0)), wing);

        double pod = side * Maths.Lerp(root, tip, 0.45), missiles = side * Maths.Lerp(root, tip, 0.86), y = Y(1.62) - 0.42;
        Kit.Box(wing, new(pod, y + 0.27, Z(-0.1)), 0.07, 0.24, 0.6, Material.Paint2);
        Kit.Tube(wing, [new(pod, y, Z(0.65)), new(pod, y, Z(0.6)), new(pod, y, Z(-0.85)), new(pod, y, Z(-0.95))], [0.17, 0.2, 0.2, 0.15], Material.Paint2, 14);
        if (Near)
            for (int i = 0; i < 7; i++) // six tubes round one
            {
                double a = i / 6.0 * Math.PI * 2, off = i == 6 ? 0 : 0.11;
                Kit.Tube(wing, [new(pod + Math.Sin(a) * off, y + Math.Cos(a) * off, Z(0.6)), new(pod + Math.Sin(a) * off, y + Math.Cos(a) * off, Z(0.665))], 0.04, Material.Underbody, Fine ? 8 : 5);
            }

        Kit.Box(wing, new(missiles, y + 0.29, Z(-0.1)), 0.06, 0.2, 0.5, Material.Paint2);
        if (!Near)
        {
            Kit.Box(wing, new(missiles, y + 0.08, 0), 0.34, 0.34, Z(1.3), Material.Mechanical);
            return;
        }
        foreach (var (across, up) in new[] { (-1, 1), (1, 1), (-1, -1), (1, -1) })
        {
            double x = missiles + across * 0.105, h = y + 0.08 + up * 0.1;
            Kit.Tube(wing, [new(x, h, Z(0.62)), new(x, h, Z(0.5)), new(x, h, Z(-0.75))], [0.02, 0.075, 0.075], Material.Mechanical, Fine ? 9 : 5);
        }
    }

    private void DrawGun(RoundHull hull)
    {
        double z = Z(3.2), y = hull.PointAt(z, -1).Y;
        string turret = Kit.AddNode(new("Turret", Body, new(0, y, z)) { Part = "turret", Joint = new(Vec3.Up, -1.5, 1.5), Cycle = Times(Roll, 0.8) });
        string gun = Kit.AddNode(new("Gun", turret, new(0, y - 0.17, z)) { Part = "gun", Joint = new(Vec3.Right, -0.15, 0.6), Cycle = [0, 0, 0.3, 0.3, 0.1, 0.35, 0.35, 0] });
        Kit.Tube(turret, [new(0, y + 0.06, z), new(0, y - 0.1, z)], 0.2, Material.Mechanical, 12);
        Kit.Box(gun, new(0, y - 0.17, z), 0.18, 0.17, 0.5, Material.Mechanical, 0.03);
        Kit.Tube(gun, [new(0, y - 0.17, z + 0.2), new(0, y - 0.17, z + 1.25)], 0.03, Material.Trim, 8);
        if (Near) Kit.Tube(gun, [new(0, y - 0.17, z + 1.15), new(0, y - 0.17, z + 1.32)], 0.045, Material.Trim, 8);
    }

    /// <summary>The ball on the nose that looks around.</summary>
    private void DrawSensor()
    {
        double y = Y(1.28), z = Z(5.0);
        string sensor = Kit.AddNode(new("Sensor", Body, new(0, y, z)) { Part = "sensor", Joint = new(Vec3.Up, -1.2, 1.2), Cycle = Times(Roll, 0.8) });
        Kit.Tube(sensor, [new(0, y - 0.2, z), new(0, y - 0.15, z), new(0, y + 0.12, z), new(0, y + 0.17, z)], [0.1, 0.19, 0.19, 0.1], Material.Trim, 14);
        Kit.Box(sensor, new(0, y - 0.02, z + 0.17), 0.2, 0.17, 0.05, Material.GlassDark);
    }

    private double DrawWheels()
    {
        double back = Z(-1.45), r = Radius;
        foreach (var (side, letter) in Sides)
        {
            double x = side * (X(0.6) + 0.42);
            Kit.Tube(Body, [new(side * X(0.4), Y(1.12), back + 0.1), new(x - side * 0.08, r, back)], 0.06, Material.Mechanical, 9);
            Kit.Tube(Body, [new(side * X(0.5), Y(1.6), back + 0.25), new(x - side * 0.08, r + 0.02, back)], 0.042, Material.Chrome, 8);
            Tyre($"Wheel_{letter}", Body, new(x + side * 0.05, r, back), r, 0.22, axle: 1);
        }
        double small = r * 0.7, front = Z(1.9);
        string leg = Kit.AddNode(new("Nose_Leg", Body, new(0, Y(0.8), front)) { Part = "fork", Joint = new(Vec3.Up, -0.6, 0.6), Cycle = Times(Roll, 0.3) });
        Kit.Tube(leg, [new(0, Y(0.85), front), new(0, small, front)], 0.05, Material.Mechanical, 9);
        Kit.Tube(leg, [new(-0.1, small, front), new(0.1, small, front)], 0.03, Material.Mechanical, 7);
        foreach (var (side, letter) in Sides) Tyre($"Wheel_F{letter}", leg, new(side * 0.15, small, front), small, 0.13, steer: 0.6);
        return front - back;
    }
}
