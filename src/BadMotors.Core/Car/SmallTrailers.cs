namespace BadMotors.Core;

/// <summary>
/// What an ordinary car pulls: a small box, a caravan, a trailer for another car. The one with a boat is in <see cref="BoatTrailer"/>.
/// All hang on a ball at the same height. The coupling is the foremost point, and stands on its jockey wheel.
/// </summary>
internal static class SmallTrailers
{
    private const string Body = "Body";
    /// <summary>Height of a tow ball above the road.</summary>
    public const double BallHeight = 0.43;

    // ---------------------------------------------------------------- what they share

    /// <summary>Two bars that meet at the coupling, and the jockey wheel. Returns where it hangs.</summary>
    /// <param name="front">The ball, as Z.</param>
    /// <param name="frame">Where the bars meet the frame, as Z.</param>
    /// <param name="half">How far they are from the middle there.</param>
    /// <param name="y">Height of the frame.</param>
    public static Coupling Drawbar(BodyKit kit, double front, double frame, double half, double y, bool brake = false)
    {
        double head = front - 0.16;
        const double ball = BallHeight;
        foreach (int side in Workshop.BothSides) kit.Tube(Body, [new(side * half, y, frame - 0.1), new(side * half, y, frame), new(side * 0.035, ball, head - 0.14)], 0.036, Material.Mechanical, 6);
        string coupling = kit.AddNode(new("Coupling", Body, new(0, ball, front - 0.05)) { Part = "coupling", Couples = "ball" });
        kit.Tube(coupling, [new(0, ball + 0.02, head - 0.25), new(0, ball + 0.03, head), new(0, ball + 0.04, front - 0.05), new(0, ball + 0.03, front)], [0.05, 0.05, 0.058, 0.035], Material.Trim, 8);
        kit.Box(coupling, new(0, ball + 0.12, head + 0.02), 0.04, 0.05, 0.2, Material.Mechanical);

        const double x = 0.13, radius = 0.09;
        double z = head - 0.42;
        string jockey = kit.AddNode(new("Jockey", Body, new(x, radius, z)) { Part = "jockey wheel" });
        kit.Tube(jockey, [new(x, ball + 0.38, z), new(x, radius + 0.06, z)], 0.026, Material.Rim, 7);
        kit.Tube(jockey, [new(x - 0.03, radius, z), new(x + 0.03, radius, z)], radius, Material.Rubber, 12);
        kit.Box(jockey, new(x, radius + 0.05, z), 0.1, 0.03, 0.06, Material.Mechanical);
        kit.Box(Body, new(x / 2, ball + 0.03, z), 0.2, 0.06, 0.07, Material.Mechanical);
        if (kit.Fine)
        {
            kit.Tube(jockey, [new(x, ball + 0.4, z), new(x + 0.13, ball + 0.4, z)], 0.011, Material.Mechanical, 5);
            if (brake) kit.Tube(Body, [new(-0.07, ball + 0.06, head - 0.3), new(-0.07, ball + 0.3, head - 0.22)], [0.016, 0.02], Material.Trim, 6);
            kit.Tube(Body, [new(-0.05, ball - 0.03, head - 0.2), new(-0.16, ball - 0.12, head - 0.05), new(-0.1, ball - 0.02, front - 0.12)], 0.01, Material.Trim, 4); // the cable for the lights
        }
        return new("ball", new(0, ball, Maths.Fixed(front - 0.05, 3)));
    }

    public static void Lamps(BodyKit kit, double half, double y, double z)
    {
        foreach (int side in Workshop.BothSides)
        {
            string lamp = kit.AddNode(new($"Taillight_{Workshop.Letter(side)}", Body, Vec3.Zero) { Light = "tail" });
            double x = side * (half - 0.13);
            kit.Box(lamp, new(x, y, z + 0.02), 0.24, 0.11, 0.05, Material.Trim);
            kit.Box(lamp, new(x + side * 0.05, y, z - 0.008), 0.11, 0.08, 0.02, Material.LightTail);
            kit.Box(lamp, new(x - side * 0.06, y, z - 0.008), 0.08, 0.08, 0.02, Material.LightIndicator);
        }
        kit.Box(Body, new(0, y, z + 0.035), half * 2 - 0.05, 0.05, 0.03, Material.Trim);
        if (kit.Fine) kit.Box(Body, new(0, y, z + 0.012), 0.46, 0.11, 0.014, Material.Plate);
    }

    /// <summary>A round mudguard over one wheel.</summary>
    public static void Guard(BodyKit kit, int side, double x, double z, double radius, double halfWidth)
    {
        int n = kit.Fine ? 7 : 4;
        string part = kit.AddNode(new($"Fender_{Workshop.Letter(side)}", Body, Vec3.Zero) { Part = "fender" });
        kit.Mudguard(part, new(z, radius), radius + 0.06, 0.02, Enumerable.Range(0, n + 1).Select(i => Maths.Lerp(0.05, Math.PI - 0.05, (double)i / n)), halfWidth, Material.Trim, side * x);
    }

    public static void Wheels(BodyKit kit, double[] axles, double x, double radius, double width)
    {
        bool several = axles.Length > 1;
        var tyre = new MachineTyre(radius, width, Rim: 0.62, Plain: several);
        foreach (var (i, z) in axles.Index())
        {
            foreach (int side in Workshop.BothSides) tyre.Fit(kit, $"Wheel_{(several ? i + 1 : "R")}{Workshop.Letter(side)}", Body, new(side * x, radius, z), i);
            kit.Tube(Body, [new(-x, radius, z), new(x, radius, z)], 0.035, Material.Mechanical, 6);
        }
    }

    // ---------------------------------------------------------------- a box on two wheels

    public static Drawn Utility(BodyKit kit)
    {
        const double tyre = 0.16, wall = 0.03;
        var d = kit.Car.Design;
        double radius = d.WheelRadius, half = d.Width / 2 - tyre - 0.06, front = d.Length / 2, back = -front, frame = front - Math.Min(1.1, d.Length * 0.34);
        double y = Math.Max(0.46, radius + 0.12), top = Math.Max(d.Height, y + 0.25), axle = Maths.Lerp(back, frame, 0.46), middle = (back + frame) / 2, length = frame - back;
        var coupling = Drawbar(kit, front, frame, half * 0.72, y - 0.05);
        Wheels(kit, [axle], half + 0.045 + tyre / 2, radius, tyre);
        foreach (int side in Workshop.BothSides) Guard(kit, side, half + 0.03 + tyre / 2, axle, radius, tyre / 2 + 0.03);
        foreach (int side in Workshop.BothSides) kit.Box(Body, new(side * half * 0.72, y - 0.05, middle), 0.06, 0.08, length - 0.05, Material.Mechanical);

        kit.Box(Body, new(0, y, middle), half * 2, 0.03, length, Material.Wood);
        foreach (int side in Workshop.BothSides) kit.Slab(Body, (side * (half - wall), side * half), (y - 0.02, top), (back + wall, frame), Material.Paint);
        kit.Slab(Body, (-half + wall, half - wall), (y - 0.02, top), (frame - wall, frame), Material.Paint);
        string gate = kit.AddNode(new("Tailgate", Body, new(0, y + 0.02, back + wall / 2)) { Part = "trunk", Hinge = new(Vec3.Right, -2.4) });
        kit.Slab(gate, (-half, half), (y + 0.02, top), (back, back + wall), Material.Paint);
        if (kit.Detail > 0)
        {
            foreach (int side in Workshop.BothSides)
            {
                kit.Box(Body, new(side * (half - 0.01), top, middle), 0.05, 0.035, length, Material.Rim);
                foreach (double z in BodyKit.Spread(frame - 0.06, back + 0.1, 4)) kit.Box(Body, new(side * (half + 0.008), (y + top) / 2, z), 0.025, top - y, 0.05, Material.Rim);
                if (kit.Fine) kit.Box(gate, new(side * (half - 0.02), top - 0.08, back - 0.012), 0.06, 0.05, 0.03, Material.Chrome);
            }
            kit.Box(Body, new(0, top, frame - wall / 2), half * 2, 0.035, 0.05, Material.Rim);
            kit.Box(gate, new(0, top, back + wall / 2), half * 2, 0.03, 0.045, Material.Rim);
        }
        Lamps(kit, half + 0.12, y - 0.08, back);
        Cargo.Load(kit.Car, d.Cargo, new(half * 2 - 0.1, length - 0.12, y + 0.018, middle, top - y - 0.02), Body);
        return new(new("road", 190) { Wheelbase = front - axle }, coupling);
    }

    // ---------------------------------------------------------------- caravan

    public static Drawn Caravan(BodyKit kit)
    {
        var d = kit.Car.Design;
        double radius = d.WheelRadius, half = d.Width / 2, height = d.Height, front = d.Length / 2, back = -front + 0.06, nose = front - 0.98, y = radius + 0.06, length = nose - back;
        double belt = Maths.Lerp(y, height, 0.47), top = Maths.Lerp(y, height, 0.83), low = Maths.Lerp(y, belt, 0.6), axle = Maths.Lerp(back, nose, 0.47), arch = radius + 0.05, well = arch + 0.07;
        var coupling = Drawbar(kit, front, nose, half * 0.7, y - 0.02, brake: true);

        double[] lean = [0.1, 0, 0.02, 0.2, 0.36, 0.5, 0.56];
        double ahead = nose - axle - well - 0.14, behind = axle - well - back - 0.14, door = Math.Min(0.62, ahead - 0.2);
        var body = new BayBody(kit, new()
        {
            Front = nose, Windows = (2, 3), DoorWindows = (2, 3), Lined = true, Inside = Material.Lining, Frame = 0.06, Doors = BayDoors.Hinged,
            Paint = (row, _) => row == 1 ? Material.Paint : Material.Paint2,
            Profile = [(half - 0.04, y), (half, low), (half, belt), (half - 0.02, top), (half - 0.09, height - 0.1), (half * 0.62, height - 0.02), (0, height)],
            Bays =
            [
                new(0.14) { Scale = 0.97 }, new(0.05), new(door, BayKind.Wall, BayKind.Door), new(ahead - door - 0.05),
                new(well * 2, BayKind.Window) { Arch = new(axle, radius, arch, half - 0.26) }, new(0.1), new(behind - 0.2, BayKind.Window), new(0.1), new(0.14),
            ],
            Nose = new() { Cuts = [-1, -0.78, 0.78, 1], Windows = [[1]], Rows = (2, 3), Bow = 0.06, Rake = r => lean[r] },
            Tail = new() { Scale = 0.97, Cuts = [-1, -0.78, 0.78, 1], Windows = [[1]], Rows = (2, 3), Bow = 0.05, Rake = r => lean[r] * 0.8 },
        });
        Wheels(kit, [axle], half - 0.13, radius, 0.17);
        Lamps(kit, half - 0.1, y + 0.16, back + 0.03);
        if (kit.Car.Detail.Opens) Furnish(kit, half, y + 0.06, nose, axle, back);
        if (kit.Detail > 0) RoofAndLegs(kit, half, height, y, top, nose, axle, back);
        return new(new("road", Maths.Round(d.Length * 17) * 10) { Wheelbase = front - axle }, coupling, body.OpenEdges);
    }

    /// <summary>A bed across the back, a table between benches in front, a galley beside the door.</summary>
    private static void Furnish(BodyKit kit, double half, double floor, double nose, double axle, double back)
    {
        double bed = back + 0.62;
        kit.AddPlace(new(Body, new(0, floor + 0.56, bed), Pose: "lie", Turn: Math.PI / 2));
        kit.AddPlace(new(Body, new(half - 0.35, floor + 0.75, nose - 0.5), Turn: -Math.PI / 2));
        kit.Box(Body, new(0, floor + 0.22, bed), half * 1.8, 0.4, 0.86, Material.WoodPale);
        kit.Box(Body, new(0, floor + 0.49, bed), half * 1.78, 0.14, 0.84, Material.Seat, 0.04);
        kit.Box(Body, new(half - 0.33, floor + 0.42, axle + 0.6), 0.44, 0.82, 0.8, Material.WoodPale);
        kit.Box(Body, new(half - 0.33, floor + 0.845, axle + 0.6), 0.46, 0.03, 0.82, Material.Rim);
        foreach (double q in new[] { 0.18, -0.18 }) kit.Tube(Body, [new(half - 0.33, floor + 0.86, axle + 0.6 + q), new(half - 0.33, floor + 0.875, axle + 0.6 + q)], 0.09, Material.Trim, 10);
        kit.Box(Body, new(half - 0.35, floor + 0.35, nose - 0.5), 0.46, 0.6, 0.6, Material.WoodPale);
        kit.Box(Body, new(half - 0.35, floor + 0.7, nose - 0.5), 0.48, 0.1, 0.62, Material.Seat, 0.03);
        kit.Box(Body, new(-half + 0.3, floor + 0.72, axle), 0.36, 0.03, 0.62, Material.WoodPale);
        kit.Tube(Body, [new(-half + 0.3, floor, axle), new(-half + 0.3, floor + 0.71, axle)], 0.03, Material.Rim, 6);
    }

    private static void RoofAndLegs(BodyKit kit, double half, double height, double y, double top, double nose, double axle, double back)
    {
        kit.Box(Body, new(0, height + 0.03, axle + 0.1), 0.62, 0.09, 0.62, Material.Paint2, 0.03);
        kit.Box(Body, new(0, y + 0.2, nose + 0.2), 0.62, 0.36, 0.34, Material.Paint2, 0.03);
        foreach (int side in Workshop.BothSides)
        {
            var hip = new Vec3(side * half * 0.55, y + 0.02, back + 0.4);
            string leg = kit.AddNode(new($"Leg_{Workshop.Letter(side)}", Body, hip) { Part = "steady" });
            kit.Tube(leg, [hip, new(side * half * 0.62, 0.02, back + 0.22)], 0.022, Material.Mechanical, 5);
        }
        if (!kit.Fine) return;
        foreach (int side in Workshop.BothSides) kit.Box(Body, new(side * (half - 0.12), top + 0.13, nose - 0.33), 0.05, 0.05, 0.06, Material.LightIndicator);
        kit.Tube(Body, [new(0.18, y + 0.36, nose + 0.2), new(0.18, y + 0.8, nose + 0.2), new(0.18, y + 0.86, nose + 0.2)], [0.13, 0.13, 0.05], Material.Cargo, 12); // the gas bottle
    }

    // ---------------------------------------------------------------- a trailer for a car

    public static Drawn Hauler(BodyKit kit)
    {
        const double tyre = 0.19;
        var d = kit.Car.Design;
        double radius = d.WheelRadius, half = d.Width / 2 - tyre - 0.07, front = d.Length / 2, back = -front + 0.05, frame = front - 1.35, y = radius + 0.16;
        double gap = radius + 0.055, axle = Maths.Lerp(back, frame, 0.44), middle = (back + frame) / 2, track = half * 0.62, length = frame - back;
        var coupling = Drawbar(kit, front, frame, half * 0.75, y - 0.04, brake: true);
        Wheels(kit, [axle + gap, axle - gap], half + 0.05 + tyre / 2, radius, tyre);
        foreach (int side in Workshop.BothSides)
        {
            double x = side * (half - track / 2);
            kit.Box(Body, new(x, y, middle), track, 0.05, length, Material.Rim);
            kit.Box(Body, new(side * half, y - 0.02, middle), 0.07, 0.13, length, Material.Paint);
            kit.Box(Body, new(side * (half - track), y - 0.02, middle), 0.05, 0.1, length, Material.Paint);
            if (kit.Fine) foreach (double z in BodyKit.Spread(frame - 0.15, back + 0.15, 14)) kit.Box(Body, new(x, y + 0.028, z), track - 0.12, 0.012, 0.035, Material.Mechanical);

            // one long fender over both wheels
            double top = 2 * radius + 0.07, reach = gap + radius;
            Side[] line = [new(axle + reach + 0.12, top - 0.24), new(axle + reach - 0.1, top), new(axle - reach + 0.1, top), new(axle - reach - 0.12, top - 0.24)];
            string fender = kit.AddNode(new($"Fender_{Workshop.Letter(side)}", Body, Vec3.Zero) { Part = "fender" });
            kit.Beam(fender, [.. line.Select(p => new BeamStation(p, new(p.Z, p.Y - 0.025), tyre / 2 + 0.035))], Material.Paint, side * (half + 0.035 + tyre / 2));

            string ramp = kit.AddNode(new($"Ramp_{Workshop.Letter(side)}", Body, new(x, y, back)) { Part = "ramp", Hinge = new(Vec3.Right, -(Math.PI / 2 + Math.Asin((y - 0.01) / 1.55))) });
            kit.Box(ramp, new(x, y + 0.77, back - 0.03), track - 0.04, 1.54, 0.05, Material.Rim);
            if (kit.Fine) foreach (double h in BodyKit.Spread(0.12, 1.45, 9)) kit.Box(ramp, new(x, y + h, back), track - 0.12, 0.035, 0.02, Material.Mechanical);
        }
        foreach (double z in BodyKit.Spread(frame - 0.04, back + 0.04, kit.Detail > 0 ? 6 : 3)) kit.Box(Body, new(0, y - 0.05, z), half * 2, 0.07, 0.07, Material.Paint);
        kit.Box(Body, new(0, y + 0.13, frame - 0.02), half * 1.9, 0.22, 0.04, Material.Paint);

        double winch = frame - 0.12;
        kit.Box(Body, new(0, y + 0.18, winch), 0.12, 0.36, 0.12, Material.Mechanical);
        kit.Tube(Body, [new(-0.13, y + 0.36, winch), new(0.13, y + 0.36, winch)], 0.075, Material.Trim, 10);
        if (kit.Fine) kit.Tube(Body, [new(0.13, y + 0.36, winch), new(0.17, y + 0.36, winch), new(0.17, y + 0.56, winch + 0.08)], 0.012, Material.Rim, 5);
        Lamps(kit, half, y - 0.12, back + 0.02);
        double floor = y + 0.03, width = half * 2 - 0.04, end = winch - 0.1;
        kit.AddSpace(new(Body, new(0, floor, (back + end) / 2), width, 2, end - back) { Kind = "deck" });
        return new(new("road", 640) { Wheelbase = front - axle, Hold = new(Maths.Fixed(floor, 3), Maths.Fixed(width, 3), Maths.Fixed(end, 3), Maths.Fixed(back, 3)) }, coupling);
    }
}
