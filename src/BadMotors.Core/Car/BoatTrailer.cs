namespace BadMotors.Core;

/// <summary>A small motorboat on a trailer.</summary>
internal static class BoatTrailer
{
    private const string Body = "Body";

    /// <summary>One ring of the hull: half its width at the rail and at the chine, and the heights of rail, chine and keel.</summary>
    private readonly record struct Rib(double Z, double RailX, double ChineX, double Rail, double Chine, double Keel)
    {
        public static Rib Mix(Rib a, Rib b, double t) => new(Maths.Lerp(a.Z, b.Z, t), Maths.Lerp(a.RailX, b.RailX, t), Maths.Lerp(a.ChineX, b.ChineX, t), Maths.Lerp(a.Rail, b.Rail, t), Maths.Lerp(a.Chine, b.Chine, t), Maths.Lerp(a.Keel, b.Keel, t));

        /// <summary>The line between the two colours of the flank.</summary>
        public (double X, double Y) Knuckle => (Maths.Lerp(ChineX, RailX, 0.55) + RailX * 0.03, Maths.Lerp(Chine, Rail, 0.55));
    }

    public static Drawn Draw(BodyKit kit)
    {
        const double tyre = 0.17;
        var d = kit.Car.Design;
        double radius = d.WheelRadius, half = d.Width / 2, front = d.Length / 2, back = -front, frame = front - 1.3, y = radius + 0.16, axle = back + d.Length * 0.36;
        var coupling = SmallTrailers.Drawbar(kit, front, frame, 0.42, y - 0.02);
        SmallTrailers.Wheels(kit, [axle], half - tyre / 2, radius, tyre);
        foreach (int side in Workshop.BothSides)
        {
            SmallTrailers.Guard(kit, side, half - tyre / 2, axle, radius, tyre / 2 + 0.03);
            kit.Box(Body, new(side * 0.42, y - 0.02, (frame + back + 0.7) / 2), 0.07, 0.08, frame - back - 0.7, Material.Mechanical);
        }
        double[] beams = [frame - 0.5, back + 0.95];
        foreach (double z in beams) kit.Box(Body, new(0, y - 0.02, z), half * 1.3, 0.07, 0.07, Material.Mechanical);

        double keel = y + 0.06, height = Math.Max(0.55, d.Height - keel - 0.62);
        Boat(kit, keel, height, half - 0.04, back + 0.42, front - 0.55);

        // the winch post, and what the hull rests on
        kit.Box(Body, new(0, (SmallTrailers.BallHeight + keel + height * 0.7) / 2, frame + 0.62), 0.09, keel + height * 0.7 - SmallTrailers.BallHeight, 0.09, Material.Mechanical);
        kit.Box(Body, new(0, keel + height * 0.72, frame + 0.6), 0.2, 0.12, 0.14, Material.Rubber);
        foreach (int side in Workshop.BothSides)
            foreach (double z in beams) kit.Box(Body, new(side * half * 0.42, (y + keel + height * 0.16) / 2 + 0.02, z), 0.12, height * 0.16 + 0.06, 0.2, Material.Rubber);
        kit.Box(Body, new(0, y + 0.03, back + 0.95), 0.14, 0.07, 0.2, Material.Rubber);
        kit.Box(Body, new(0, y + 0.03, frame - 0.5), 0.14, 0.07, 0.2, Material.Rubber);
        kit.Box(Body, new(0, 0.52, back + 0.72), half * 1.7, 0.07, 0.05, Material.Trim);
        SmallTrailers.Lamps(kit, half * 0.86, 0.52, back + 0.68);
        return new(new("road", 780) { Wheelbase = front - axle }, coupling);
    }

    private static void Boat(BodyKit kit, double keel, double height, double half, double stern, double bow)
    {
        // along the hull: rail and chine as shares of the width, then rail, chine and keel as shares of the height
        (double T, double Rail, double Chine, double RailY, double ChineY, double KeelY)[] shape =
        [
            (0, 0.93, 0.84, 1, 0.3, 0), (0.25, 1, 0.9, 1, 0.3, 0), (0.5, 1, 0.88, 1.02, 0.32, 0), (0.7, 0.88, 0.68, 1.06, 0.38, 0.03),
            (0.85, 0.6, 0.36, 1.11, 0.5, 0.14), (0.95, 0.27, 0.12, 1.15, 0.68, 0.36), (1, 0.03, 0.02, 1.17, 1.02, 0.92),
        ];
        Rib[] ribs = [.. shape.Select(s => new Rib(stern + s.T * (bow - stern), s.Rail * half, s.Chine * half, keel + s.RailY * height, keel + s.ChineY * height, keel + s.KeelY * height))];
        var end = Rib.Mix(ribs[3], ribs[4], 0.15); // where the cockpit ends and the deck begins
        double floor = keel + height * 0.36;
        string hull = kit.AddNode(new("Boat", Body, new(0, keel, stern)) { Part = "boat" });

        var made = new List<Face>();
        void Put(Material material, Vec3 outwards, params Vec3[] corners) { if (kit.Car.AddFacing(corners, material, outwards) is { } f) made.Add(f); }
        Outside(ribs, Put);
        Cockpit([.. ribs.Take(4), end], floor, Put);
        Foredeck([end, .. ribs.Skip(4)], Put);
        kit.Car.Mesh.Shade(made, 32);
        kit.Claim(made, hull);

        if (kit.Detail > 0) Fittings(kit, hull, ribs, end, floor, half, stern);
        Outboard(kit, hull, ribs[0].Rail, stern);
    }

    private delegate void PutFace(Material material, Vec3 outwards, params Vec3[] corners);

    /// <summary>Two strakes a side all the way to the bow, the bottom, and both ends.</summary>
    private static void Outside(Rib[] ribs, PutFace put)
    {
        for (int i = 0; i + 1 < ribs.Length; i++)
            foreach (int m in Workshop.BothSides)
            {
                Rib a = ribs[i], b = ribs[i + 1];
                var (p, q) = (a.Knuckle, b.Knuckle);
                put(Material.Paint, new(m, 0, 0.2), new(m * a.RailX, a.Rail, a.Z), new(m * b.RailX, b.Rail, b.Z), new(m * q.X, q.Y, b.Z), new(m * p.X, p.Y, a.Z));
                put(Material.Paint2, new(m, -0.2, 0.2), new(m * p.X, p.Y, a.Z), new(m * q.X, q.Y, b.Z), new(m * b.ChineX, b.Chine, b.Z), new(m * a.ChineX, a.Chine, a.Z));
                put(Material.Paint2, new(m * 0.2, -1, 0), new(m * a.ChineX, a.Chine, a.Z), new(m * b.ChineX, b.Chine, b.Z), new(0, b.Keel, b.Z), new(0, a.Keel, a.Z));
            }
        var (t, n, k) = (ribs[0], ribs[^1], ribs[0].Knuckle);
        put(Material.Paint2, new(0, 0, -1), new(t.RailX, t.Rail, t.Z), new(k.X, k.Y, t.Z), new(t.ChineX, t.Chine, t.Z), new(0, t.Keel, t.Z), new(-t.ChineX, t.Chine, t.Z), new(-k.X, k.Y, t.Z), new(-t.RailX, t.Rail, t.Z));
        put(Material.Paint2, new(0, 0, 1), new(n.RailX, n.Rail, n.Z), new(n.ChineX, n.Chine, n.Z), new(0, n.Keel, n.Z), new(-n.ChineX, n.Chine, n.Z), new(-n.RailX, n.Rail, n.Z));
    }

    /// <summary>A rim all round, walls and a floor.</summary>
    private static void Cockpit(Rib[] ribs, double floor, PutFace put)
    {
        const double rim = 0.07;
        Rib[] inner = [.. ribs.Select((r, i) => r with { RailX = r.RailX - rim, Z = i == 0 ? r.Z + rim : r.Z })];
        static double Foot(Rib r) => Math.Min(r.RailX * 0.94, r.ChineX - 0.045);
        for (int i = 0; i + 1 < ribs.Length; i++)
            foreach (int m in Workshop.BothSides)
            {
                Rib a = ribs[i], b = ribs[i + 1], c = inner[i], e = inner[i + 1];
                put(Material.Paint2, Vec3.Up, new(m * a.RailX, a.Rail, a.Z), new(m * b.RailX, b.Rail, b.Z), new(m * e.RailX, e.Rail, e.Z), new(m * c.RailX, c.Rail, c.Z));
                put(Material.Lining, new(-m, 0, 0), new(m * c.RailX, c.Rail, c.Z), new(m * e.RailX, e.Rail, e.Z), new(m * Foot(e), floor, e.Z), new(m * Foot(c), floor, c.Z));
                if (m > 0) put(Material.Wood, Vec3.Up, new(Foot(c), floor, c.Z), new(Foot(e), floor, e.Z), new(-Foot(e), floor, e.Z), new(-Foot(c), floor, c.Z));
            }
        var (t, s, o) = (ribs[0], inner[0], inner[^1]);
        put(Material.Paint2, Vec3.Up, new(t.RailX, t.Rail, t.Z), new(-t.RailX, t.Rail, t.Z), new(-s.RailX, s.Rail, s.Z), new(s.RailX, s.Rail, s.Z));
        put(Material.Lining, new(0, 0, 1), new(s.RailX, s.Rail, s.Z), new(-s.RailX, s.Rail, s.Z), new(-Foot(s), floor, s.Z), new(Foot(s), floor, s.Z));
        put(Material.Lining, new(0, 0, -1), new(o.RailX, o.Rail, o.Z), new(-o.RailX, o.Rail, o.Z), new(-Foot(o), floor, o.Z), new(Foot(o), floor, o.Z));
    }

    /// <summary>The deck ahead of the cockpit, a little higher in the middle.</summary>
    private static void Foredeck(Rib[] ribs, PutFace put)
    {
        static double Middle(Rib r) => r.Rail + r.RailX * 0.12;
        for (int i = 0; i + 1 < ribs.Length; i++)
            foreach (int m in Workshop.BothSides)
                put(Material.Paint2, Vec3.Up, new(m * ribs[i].RailX, ribs[i].Rail, ribs[i].Z), new(m * ribs[i + 1].RailX, ribs[i + 1].Rail, ribs[i + 1].Z), new(0, Middle(ribs[i + 1]), ribs[i + 1].Z), new(0, Middle(ribs[i]), ribs[i].Z));
        var o = ribs[0];
        foreach (int m in Workshop.BothSides) put(Material.Paint2, new(0, 0, -1), new(m * o.RailX, o.Rail, o.Z), new(0, Middle(o), o.Z), new(0, o.Rail, o.Z));
    }

    /// <summary>Windscreen, seats, handrail and wheel.</summary>
    private static void Fittings(BodyKit kit, string hull, Rib[] ribs, Rib end, double floor, double half, double stern)
    {
        double screen = end.Z + 0.12, foot = end.Rail + 0.03, corner = end.RailX * 0.8;
        foreach (int m in Workshop.BothSides)
        {
            kit.FlatPlate(hull, [(m * 0.02, screen + 0.34), (m * corner, screen + 0.02), (m * corner, screen), (m * 0.02, screen + 0.32)], foot, foot + 0.3, kit.Car.Detail.Opens ? Material.Glass : Material.GlassDark);
            kit.Tube(hull, [new(m * 0.01, foot + 0.31, screen + 0.33), new(m * corner, foot + 0.31, screen + 0.01)], 0.014, Material.Chrome, 5);
            kit.Tube(hull, [new(m * end.RailX * 0.82, foot - 0.02, screen + 0.01), new(m * corner, foot + 0.31, screen + 0.01)], 0.014, Material.Chrome, 5);
        }
        foreach (int m in Workshop.BothSides)
        {
            double x = m * half * 0.45, z = end.Z - 0.62;
            kit.Box(hull, new(x, floor + 0.2, z), 0.42, 0.36, 0.42, Material.Paint2);
            kit.Box(hull, new(x, floor + 0.43, z), 0.46, 0.12, 0.46, Material.Seat, 0.04);
            kit.Box(hull, new(x, floor + 0.68, z - 0.22), 0.46, 0.46, 0.09, Material.Seat, 0.03);
        }
        kit.Box(hull, new(0, floor + 0.24, stern + 0.4), half * 1.5, 0.4, 0.4, Material.Paint2);
        kit.Box(hull, new(0, floor + 0.48, stern + 0.4), half * 1.5, 0.1, 0.42, Material.Seat, 0.03);
        if (!kit.Fine) return;
        foreach (int m in Workshop.BothSides)
            kit.Tube(hull, [new(m * end.RailX * 0.86, end.Rail + 0.05, end.Z + 0.35), new(m * corner, end.Rail + 0.26, end.Z + 0.55), new(m * ribs[4].RailX * 0.9, ribs[4].Rail + 0.28, ribs[4].Z), new(0, ribs[5].Rail + 0.3, ribs[5].Z + 0.1)], 0.014, Material.Chrome, 5);
        kit.Tube(hull, [new(-half * 0.45, floor + 0.72, end.Z - 0.14), new(-half * 0.45, floor + 0.7, end.Z - 0.08)], [0.16, 0.05], Material.Trim, 12);
    }

    /// <summary>The motor on the stern. It tilts up for the road.</summary>
    private static void Outboard(BodyKit kit, string hull, double rail, double stern)
    {
        string motor = kit.AddNode(new("Outboard", hull, new(0, rail, stern - 0.06)) { Part = "engine", Joint = new(Vec3.Right, -0.1, 0.45), Cycle = [0, 0.45, 0.45, 0] });
        double z = stern - 0.2, shaft = Math.Max(0.24, rail - 0.7);
        kit.Box(motor, new(0, rail - 0.08, stern - 0.03), 0.24, 0.26, 0.14, Material.Trim);
        kit.Box(motor, new(0, rail + 0.26, z), 0.3, 0.36, 0.4, Material.Plastic, 0.07);
        if (kit.Detail > 0) kit.Box(motor, new(0, rail + 0.2, z), 0.31, 0.06, 0.41, Material.Rim, 0.04);
        kit.Box(motor, new(0, rail - 0.28, z), 0.1, 0.78, 0.2, Material.Plastic);
        kit.Tube(motor, [new(0, shaft, z + 0.12), new(0, shaft, z - 0.16), new(0, shaft, z - 0.24)], [0.05, 0.06, 0.02], Material.Plastic, 8);
        if (kit.Detail == 0) return;
        for (int i = 0; i < 3; i++) // the propeller
        {
            double a = i / 3.0 * Math.PI * 2, c = Math.Cos(a), s = Math.Sin(a);
            kit.Box(motor, new(s * 0.08, shaft + c * 0.08, z - 0.18), 0.07, 0.12, 0.015, Material.Mechanical, frame: new(new(c, -s, 0), new(s, c, 0), new(0, 0, 1)));
        }
    }
}
