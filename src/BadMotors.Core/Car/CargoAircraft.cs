namespace BadMotors.Core;

/// <summary>What aircraft share that carry cars in a hold with a ramp.</summary>
internal abstract class CargoAircraft(BodyKit kit, double length, double height, double width) : AircraftKit(kit, length, height, width)
{
    /// <summary>How far a ramp turns about its front edge until its rear edge lies on the ground.</summary>
    protected static double Lowered(Side front, Side rear)
    {
        double length = Maths.Hypot(front.Z - rear.Z, rear.Y - front.Y);
        return -(Math.Asin(Math.Min(0.95, (front.Y - 0.02) / length)) + Math.Atan2(rear.Y - front.Y, front.Z - rear.Z));
    }

    /// <summary>Floor, walls, and treads on the ramp.</summary>
    /// <param name="size">Clear width and height.</param>
    /// <param name="ramp">Where the ramp ends.</param>
    /// <param name="walls">Where the flat walls begin, if a side door is in front of them.</param>
    protected CarDeck DrawHold(RoundHull hull, double floor, (double Width, double Height) size, double front, double rear, double ramp, double? walls = null)
    {
        var (w, h) = size;
        if (Opens)
        {
            double middle = (front + rear) / 2;
            string deck = Kit.AddNode(new("Hold_Floor", Body, new(0, floor, middle)) { Part = "hold" });
            Kit.Box(deck, new(0, floor - 0.03, middle), w, 0.05, front - rear, Material.Roof);
            foreach (int side in CarBuild.BothSides) Kit.Box(deck, new(side * w * 0.27, floor + 0.004, middle), 0.5, 0.012, front - rear - 0.1, Material.Mechanical);

            Vec3 a = new(0, floor - 0.03, rear - 0.03), b = new(0, hull.PointAt(ramp, -1).Y + (floor - hull.PointAt(rear, -1).Y) * 0.6, ramp + 0.12);
            Kit.Strut("Ramp", a, b, w * 0.94, 0.045, Material.Roof);
            if (Fine)
                for (int i = 1; i < 9; i++) Kit.Box("Ramp", new(0, Maths.Lerp(a.Y, b.Y, i / 9.0) + 0.035, Maths.Lerp(a.Z, b.Z, i / 9.0)), w * 0.86, 0.025, 0.05, Material.Mechanical);
            DrawWalls(floor, w, h, walls ?? front, rear);
        }
        Kit.AddSpace(new(Body, new(0, floor, (rear + front) / 2), w, h, front - rear));
        return new(Maths.Fixed(floor, 3), Maths.Fixed(w, 3), Maths.Fixed(front, 3), Maths.Fixed(rear, 3)) { Height = Maths.Fixed(h, 3) };
    }

    private void DrawWalls(double floor, double w, double h, double front, double rear)
    {
        double z = (front + rear) / 2, length = front - rear;
        string walls = Kit.AddNode(new("Hold_Walls", Body, new(0, floor, z)) { Part = "hold" });
        foreach (int side in CarBuild.BothSides) Kit.Box(walls, new(side * (w / 2 + 0.015), floor + h / 2, z), 0.03, h, length, Material.Lining);
        Kit.Box(walls, new(0, floor + h + 0.015, z), w + 0.06, 0.03, length, Material.Lining);
        if (!Fine) return;
        for (int i = 1; i < 6; i++) Kit.Box(walls, new(0, floor + h - 0.012, Maths.Lerp(front, rear, i / 6.0)), w * 0.5, 0.025, 0.1, Material.Roof);
    }

    protected void RoundWindows(RoundHull hull, IEnumerable<double> places, double line)
    {
        if (!Near) return;
        foreach (double z in places)
            foreach (int side in CarBuild.BothSides)
            {
                var p = hull.PointAt(Z(z), line);
                Kit.Tube(Body, [new(side * (p.X - 0.03), p.Y, p.Z), new(side * (p.X + 0.012), p.Y, p.Z)], 0.2, Material.GlassDark, 14);
            }
    }

    /// <summary>A bulge on the flank, for wheels or fuel.</summary>
    protected void Sponson(char letter, Vec3 pivot, double front, double rear, double y, double halfWidth, double halfHeight, (double At, double Size)[] shape, Material material, double boxy, int sides)
    {
        string part = Kit.AddNode(new($"Sponson_{letter}", Body, pivot) { Part = "fairing" });
        Kit.Pod(part, [.. shape.Select(q => new PodRing(Maths.Lerp(front, rear, q.At), y, halfWidth * Maths.Lerp(0.5, 1, q.Size), halfHeight * q.Size))], material, pivot.X, boxy, sides);
    }
}

/// <summary>A cargo plane with four propellers.</summary>
internal sealed class CargoPlane(BodyKit kit) : CargoAircraft(kit, 31.2, 11.6, 4.3)
{
    /// <summary>The bottom of the ramp: its front edge, the gap between the two flaps, and its rear edge.</summary>
    private static readonly Side RampFront = new(-4.6, 0.8), RampMiddle = new(-8.3, 2.25), RampRear = new(-11.2, 3.35);

    public Drawn Draw()
    {
        var hull = DrawBody();
        var hold = DrawHold(hull, Y(1.14), (X(3.1), Y(2.75)), Z(7.98), Z(RampFront.Z), Z(RampMiddle.Z));
        RoundWindows(hull, [6.4, 3.4, -3.6], 0.12);
        DrawWingAndEngines();
        DrawTail();
        double wheelbase = DrawWheels(hull);
        if (Opens)
        {
            double y = Y(1.95);
            Kit.Box(Body, new(0, y - 0.03, Z(10.7)), X(3.4), 0.05, Z(3.0), Material.Interior);
            TwoPilots(X(0.75), y, Z(11.0), new(Z(12.15), y + 0.85), X(1.1));
        }
        return Flying(hull, 35000 * Long * High * Wide, wheelbase, hold);
    }

    private RoundHull DrawBody()
    {
        Side Stretched(Side p) => new(Z(p.Z), Y(p.Y));
        return new(Kit, new()
        {
            Keys =
            [
                Key("tip", 14.6, 2.22, 2.35, 2.48, 0.14, 2, 2),
                Key("n1", 14.35, 1.68, 2.35, 3.05, 0.72, 2.1, 2.2),
                Key("n2", 13.4, 1.12, 2.42, 3.72, 1.38, 2.2, 2.6),
                Key("base", 12.6, 0.93, 2.5, 4.0, 1.68, 2.3, 3.2, true),
                Key("bow", 11.6, 0.84, 2.68, 4.72, 1.93, 2.3, 4, true),
                Key("n3", 10, 0.8, 2.86, 5.1, 2.12, 2.3, 5),
                Key("h0", 8.8, 0.8, 2.9, 5.15, 2.15, 2.3, 5),
                Key("r0", RampFront.Z, RampFront.Y, 2.9, 5.15, 2.15, 2.3, 5, true),
                Key("r1", RampMiddle.Z, RampMiddle.Y, 3.55, 5.13, 1.95, 2.3, 4.4, true),
                Key("r2", RampRear.Z, RampRear.Y, 4.1, 5.1, 1.5, 2.3, 3.6, true),
                Key("tail", -15.6, 4.35, 4.65, 5.0, 0.32, 2, 2),
            ],
            Cuts = [("s0", Z(11.4)), ("s1", Z(10.5)), ("d0", Z(9.0)), ("d1", Z(8.05)), ("e", Z(-11.4))],
            Lines = [("keel", -1), ("low", -0.5), ("belt", 0), ("sill", 0.14), ("top", 0.44), ("ridge", 1)],
            Strips = [[1, 1, 1, 1, 2], [2, 2, 1, 1, 3], [3, 3, 1, 1, 3]],
            Step = [6, 2.6, 2.2],
            Frame = 0.08,
            SlideOut = 0.12,
            Crease = 40,
            Cabin = ("base", "e"),
            Inside = Material.Lining,
            Openings =
            [
                new("base", "bow", "sill", "ridge") { Name = "Windshield" },
                new("s0", "s1", "sill", "top"),
                new("d0", "d1", "low", "sill") { Name = "Door", Kind = HullLid.Door, Side = 1 },
                new("r0", "r1", "keel", "low") { Name = "Ramp", Kind = HullLid.Canopy, Across = true, HingedAt = "r0", Meets = "r1", Opens = Lowered(Stretched(RampFront), Stretched(RampMiddle)) },
                new("r1", "r2", "keel", "low")
                {
                    Name = "Ramp_Upper", Kind = HullLid.Canopy, Across = true, HingedAt = "r2", Meets = "r1",
                    Opens = -(Math.Atan2(Y(RampRear.Y - RampMiddle.Y), Z(RampMiddle.Z - RampRear.Z)) + 0.04),
                },
            ],
        });
    }

    private void DrawWingAndEngines()
    {
        double y = Y(5.32), z = Z(2.9), chord = D.Chord!.Value;
        var wings = DrawWings(
            [new(0, y, z, chord, 0.16, 0.025), new(Half * 0.3, y + 0.05, z - chord * 0.02, chord * 0.95, 0.15, 0.025), new(Half * 0.975, y + 0.3, z - chord * 0.2, chord * 0.5, 0.12, 0.02), new(Half, y + 0.31, z - chord * 0.27, chord * 0.34, 0.06, 0.01)],
            side => [Flap(side, X(2.0) / Half, 0.6), Aileron(side, 0.603, 0.95)], material: Material.Paint);
        (double At, double Size)[] saddle = [(0, 0.2), (0.15, 0.85), (0.35, 1), (0.7, 0.95), (1, 0.15)];
        Kit.Pod(Body, [.. saddle.Select(q => new PodRing(z + 0.8 - q.At * (chord + 2.2), Y(5.1), X(1.6) * Maths.Lerp(0.6, 1, q.Size), (y - Y(5.1) + chord * 0.1) * q.Size))], Material.Paint, 0, 2.6, 14);

        double inner = Math.Max(Half * 0.25, X(2.15) + 2.35 * High), outer = Math.Max(Half * 0.5, inner + 4.4 * High);
        double radius = Math.Min(Math.Min(2.05 * High, inner - X(2.15) - 0.25), (outer - inner) / 2 - 0.1);
        foreach (var (side, letter) in Sides)
        {
            var (part, sections) = wings[side];
            var tip = Aerofoil.Along(sections, 0.985).Edge;
            NavLight(side, tip with { Z = tip.Z - 0.2 }, part);
            foreach (var (j, x) in new[] { inner, outer }.Index())
            {
                var edge = Aerofoil.Along(sections, Math.Min(0.9, x / Half)).Edge;
                DrawEngine(part, $"{letter}{j + 1}", new(side * x, edge.Y - 0.18, edge.Z), radius, 0.3 + j * 0.5);
            }
        }
    }

    private void DrawEngine(string wing, string id, Vec3 at, double radius, double start)
    {
        string engine = Kit.AddNode(new($"Engine_{id}", wing, at) { Part = "engine" });
        (double At, double Wide, double High)[] shape = [(0, 0.62, 0.62), (0.05, 0.85, 0.85), (0.3, 1, 1), (0.6, 0.9, 0.85), (1, 0.12, 0.15)];
        Kit.Pod(engine, [.. shape.Select(q => new PodRing(at.Z + 2.0 * Long - q.At * 5.4 * Long, at.Y - (1 - q.High) * 0.1, 0.55 * q.Wide, 0.66 * q.High))], Material.Paint, at.X, 2.4, 14);
        DrawAirscrew($"Propeller_{id}", at with { Z = at.Z + 2.1 * Long }, new(radius, 4, 0.34, 0.75, 0.42) { Tips = Material.Paint2, Start = start, Run = 12, Lean = true }, wing);
        if (Near) Kit.Box(wing, new(at.X, at.Y - 0.5, at.Z + 1.6 * Long), 0.6, 0.3, 0.6, Material.Underbody, 0.1);
    }

    private void DrawTail()
    {
        string tail = Kit.AddNode(new("Tail", Body, new(0, Y(4.9), Z(-11))) { Part = "tail" });
        Aerofoil.Draw(Kit, tail, Upright(0, new(Y(4.85), Z(-9.9), 5.7 * Long, 0.1), new(Y(11.1), Z(-13.65), 2.9 * Long, 0.1), new(D.Height, Z(-14.0), 2.2 * Long, 0.05)), 0.66, [Rudder(0.06, 0.9)], Material.Paint);
        foreach (var (side, _) in Sides)
            Aerofoil.Draw(Kit, tail, Span(side, new(0.05, Y(4.85), Z(-11.9), 4.0 * Long, 0.1, 0), new(Half * 0.4, Y(4.9), Z(-13.1), 2.1 * Long, 0.09, 0)), 0.66, [Elevator(side, 0.08, 0.93)], Material.Paint, Aerofoil.FromAbove);
        Beacon("Taillight", new(0, D.Height - 0.02, Z(-15)), 0.09, tail);
    }

    /// <summary>A pair in front, and two in line in each flank.</summary>
    private double DrawWheels(RoundHull hull)
    {
        double front = Z(10.9), small = Radius * 0.72, y = hull.PointAt(front + 1.1, -1).Y + small * 1.05;
        Leg("N", new(0, y, front, small, 0.32, Folding.Front) { Wheels = 2, Cover = Material.Paint2, Gap = y - hull.PointAt(front, -1).Y + 0.02, Steer = 1, Thick = 0.09, CoverWidth = 0.8 });
        double first = Z(0.3), second = Z(0.3) - 2 * Radius - 0.35, x = X(2.4);
        foreach (var (side, letter) in Sides)
        {
            Sponson(letter, new(side * x, Y(1.7), first), first + 2.2, second - 2.4, Y(1.72), X(0.78), Y(0.98),
                [(0, 0.04), (0.04, 0.4), (0.13, 0.75), (0.3, 1), (0.66, 1), (0.86, 0.74), (0.96, 0.36), (1, 0.04)], Material.Paint, 3, 14);
            Bogie(letter, side * (x + 0.2), [first, second], 0.48, Y(0.74) + 0.02, Y(1.7));
        }
        if (Near)
        {
            Lamp("Headlight_C", Body, new(0, Y(0.62), front + 0.2), 0.12, 1);
            Kit.Car.Nodes["Headlight_C"].MoveTo("Gear_N");
        }
        return front - (first + second) / 2;
    }

    /// <summary>Wheels one behind the other that go straight up into the bulge.</summary>
    private void Bogie(char letter, double x, double[] places, double width, double up, double top)
    {
        int side = Math.Sign(x);
        string gear = Kit.AddNode(new($"Gear_{letter}", Body, new(x, top, (places[0] + places[^1]) / 2)) { Part = "gear", Joint = new(Vec3.Up, 0, Maths.Fixed(up, 3), Slides: true), Cycle = Times(GearBeats, up) });
        foreach (var (i, z) in places.Index())
        {
            Kit.Tube(gear, [new(x - side * width * 0.7, top, z), new(x - side * width * 0.7, Radius, z), new(x, Radius, z)], 0.09, Material.Mechanical, 9);
            Tyre($"Wheel_{letter}{i + 1}", gear, new(x, Radius, z), Radius, width, axle: i + 1, plain: true);
        }
    }
}

/// <summary>A helicopter with two large rotors, one at each end.</summary>
internal sealed class HeavyLifter(BodyKit kit) : CargoAircraft(kit, 15.6, 5.75, 3.2)
{
    private static readonly Side RampFront = new(-4.2, 0.55), RampRear = new(-7.2, 2.15);

    public Drawn Draw()
    {
        var hull = DrawBody();
        var hold = DrawHold(hull, Y(0.8), (X(2.4), Y(1.95)), Z(4.4), Z(RampFront.Z), Z(RampRear.Z), Z(3.35));
        RoundWindows(hull, [2.3, 0.6, -1.1, -2.8], 0.2);
        DrawRotors();
        foreach (var (side, letter) in Sides)
        {
            DrawEngine(side, letter);
            NavLight(side, new(side * X(1.6), Y(1.8), Z(1.4)), Body);
            Sponson(letter, new(side * X(1.62), Y(0.95), 0), Z(3.3), Z(-4.15), Y(0.98), X(0.42), Y(0.42), [(0, 0.15), (0.08, 0.7), (0.2, 1), (0.8, 1), (0.94, 0.7), (1, 0.15)], Material.Paint2, 3.2, 12);
            DrawLegs(side, letter);
        }
        if (Near) Lamp("Headlight_C", Body, new(0, Y(0.8), Z(6.98)), 0.1, 1);
        Beacon("Taillight", new(0, Y(3.2), Z(-1)), 0.07);
        if (Fine) foreach (int side in CarBuild.BothSides) Kit.Strut(Body, new(side * 0.25, Y(2.47), Z(6.62)), new(side * 0.62, Y(2.86), Z(6.0)), 0.02, 0.02, Material.Trim); // wiper
        if (Opens)
        {
            double y = Y(1.0);
            Kit.Box(Body, new(0, y - 0.03, Z(5.5)), X(2.5), 0.05, Z(2.0), Material.Interior);
            TwoPilots(X(0.58), y, Z(5.3), new(Z(6.3), y + 0.72), X(0.9));
        }
        return Flying(hull, 11500 * Long * High * Wide, Z(6.4), hold);
    }

    private RoundHull DrawBody() => new(Kit, new()
    {
        Keys =
        [
            Key("tip", 7.6, 1.32, 1.45, 1.58, 0.16, 2, 2),
            Key("n1", 7.42, 0.98, 1.46, 1.98, 0.62, 2.2, 2.2),
            Key("n2", 6.95, 0.76, 1.5, 2.34, 1.06, 2.5, 2.6),
            Key("base", 6.5, 0.66, 1.56, 2.52, 1.27, 2.8, 3.2, true),
            Key("bow", 5.6, 0.58, 1.66, 3.08, 1.5, 3, 4.2, true),
            Key("n3", 4.7, 0.55, 1.72, 3.24, 1.6, 3.4, 5),
            Key("r0", RampFront.Z, RampFront.Y, 1.72, 3.24, 1.6, 3.4, 5, true),
            Key("r1", RampRear.Z, RampRear.Y, 2.55, 3.22, 1.48, 3, 3.6, true),
            Key("end", -8.0, 2.6, 2.8, 3.12, 1.22, 2.6, 2.6),
        ],
        Cuts = [("c0", Z(6.75)), ("c1", Z(6.15)), ("s0", Z(5.45)), ("s1", Z(4.85)), ("d0", Z(4.4)), ("d1", Z(3.45)), ("e", Z(-7.4))],
        Lines = [("keel", -1), ("low", -0.5), ("belt", 0), ("sill", 0.08), ("top", 0.44), ("ridge", 1)],
        Strips = [[1, 1, 1, 1, 1], [2, 2, 1, 2, 2], [3, 4, 1, 3, 3]],
        Step = [4.5, 1.7, 0.85],
        SlideOut = 0.11,
        Crease = 40,
        Cabin = ("base", "e"),
        Inside = Material.Lining,
        Paint = (t, _) => t < -0.5 ? Material.Paint2 : Material.Paint,
        Openings =
        [
            new("base", "bow", "sill", "ridge") { Name = "Windshield" },
            new("s0", "s1", "sill", "top"),
            new("d0", "d1", "low", "top") { Name = "Door", Kind = HullLid.Door, Side = -1, Slides = true },
            new("r0", "r1", "keel", "low") { Name = "Ramp", Kind = HullLid.Canopy, Across = true, HingedAt = "r0", Opens = Lowered(new(Z(RampFront.Z), Y(RampFront.Y)), new(Z(RampRear.Z), Y(RampRear.Y))) },
        ],
    });

    /// <summary>A low pylon in front and a tall one behind. The rotors turn against each other and pass at different heights.</summary>
    private void DrawRotors()
    {
        HullKey Ring(double z, double bottom, double belt, double top, double width) => Key(null, z, bottom, belt, top, width, 2.6, 3);
        void Pylon(params HullKey[] keys) => _ = new RoundHull(Kit, new() { Keys = keys, Strips = [[1, 2], [1, 3], [2, 6]], Step = [3, 1.2, 0.6] });
        Pylon(Ring(6.0, 2.85, 2.95, 3.05, 0.3), Ring(5.6, 2.85, 3.0, 3.42, 0.62), Ring(4.6, 2.9, 3.1, 3.88, 0.75), Ring(3.6, 2.9, 3.1, 3.62, 0.65), Ring(2.2, 2.95, 3.08, 3.24, 0.35));
        Pylon(Ring(-3.7, 2.95, 3.05, 3.15, 0.25), Ring(-4.3, 2.95, 3.3, 3.95, 0.5), Ring(-5.4, 2.95, 3.5, 4.95, 0.6), Ring(-6.7, 2.9, 3.6, 5.2, 0.6), Ring(-7.7, 2.75, 3.5, 4.95, 0.42), Ring(-8.0, 2.8, 3.4, 4.6, 0.26));
        double front = Z(4.5), radius = Math.Min(D.Rotor!.Value / 2, front - Z(-3.9) - 0.2);
        MainRotor(Y(4.35), Y(3.7), radius, 0.62, front, 3, "Rotor_F", 6);
        MainRotor(D.Height, Y(5.0), radius, 0.62, Z(-6.4), 3, "Rotor_R", -6, Math.PI / 3);
    }

    private void DrawEngine(int side, char letter)
    {
        double x = side * X(1.0), y = Y(3.72);
        string engine = Kit.AddNode(new($"Engine_{letter}", Body, new(x, y, Z(-5.5))) { Part = "engine" });
        Vec3 At(double z, double out_ = 1) => new(x * out_, y, Z(z));
        Kit.Tube(engine, [At(-4.5), At(-4.75), At(-5.4), At(-6.6), At(-6.9)], [0.3 * High, 0.38 * High, 0.42 * High, 0.4 * High, 0.33 * High], Material.Paint, 16);
        Kit.Tube(engine, [At(-4.47), At(-4.5)], 0.26 * High, Material.Underbody, 16);
        Kit.Tube(engine, [At(-6.85), At(-7.35, 1.06)], [0.28 * High, 0.25 * High], Material.Mechanical, 12);
        Kit.Tube(engine, [At(-7.34, 1.06), At(-7.36, 1.06)], 0.21 * High, Material.Underbody, 12);
        Kit.Box(engine, new(x * 0.7, y - 0.05, Z(-5.6)), X(0.6), 0.16, 0.9, Material.Paint);
    }

    /// <summary>Two wheels on each front leg, and one that steers on each rear leg.</summary>
    private void DrawLegs(int side, char letter)
    {
        double x = side * (X(1.62) + 0.12), front = Z(2.9), back = Z(-3.5), r = Radius;
        string first = Kit.AddNode(new($"Nose_Leg_{letter}", Body, new(x, Y(0.75), front)) { Part = "fork" });
        Kit.Tube(first, [new(x, Y(0.75), front), new(x, r, front)], 0.07, Material.Mechanical, 8);
        foreach (int q in CarBuild.BothSides) Tyre($"Wheel_F{letter}{(q > 0 ? 1 : 2)}", first, new(x + q * 0.16, r, front), r, 0.2, plain: true);
        string second = Kit.AddNode(new($"Tail_Leg_{letter}", Body, new(x, Y(0.8), back)) { Part = "fork", Joint = new(Vec3.Up, -0.5, 0.5), Cycle = Times(Roll, 0.35) });
        Kit.Tube(second, [new(x, Y(0.75), back), new(x, r, back)], 0.07, Material.Mechanical, 8);
        Tyre($"Wheel_R{letter}", second, new(x + side * 0.16, r, back), r, 0.22, axle: 1, steer: 0.5, plain: true);
    }
}
