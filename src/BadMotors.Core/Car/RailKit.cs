namespace BadMotors.Core;

/// <summary>
/// What trams, locomotives and wagons have in common. The top of the rail is the ground, and the gauge is the standard one.
/// Bogies turn left and right (`Bogie_F`, `Bogie_R`), wheelsets spin (`Axle_1`...), and `Coupler_F` and `Coupler_R` sit where the next vehicle hooks on.
/// </summary>
internal abstract class RailKit(BodyKit kit)
{
    protected const string Body = "Body";
    private const double Gauge = 1.435;
    protected static readonly (int Way, char Letter)[] Ends = [(1, 'F'), (-1, 'R')];

    protected readonly BodyKit Kit = kit;
    protected readonly CarDesign D = kit.Car.Design;
    protected bool Fine => Kit.Fine;
    protected int Detail => Kit.Detail;
    private int _axles;
    /// <summary>Height at which it's hooked on.</summary>
    protected double Hook;

    protected Drawn Finish(double perMetre, int openEdges = 0) =>
        new(new("rail", Maths.Round(D.Length * perMetre / 10) * 10) { Gauge = Gauge, Axles = _axles, CouplerHeight = Hook, ListsJoints = false }, OpenEdges: openEdges);

    // ---------------------------------------------------------------- running gear

    protected void Wheelset(double z, double radius, string parent = Body, int spokes = 0)
    {
        string part = Kit.AddNode(new($"Axle_{++_axles}", parent, new(0, radius, z)) { Spin = Vec3.Right, Part = "wheelset" });
        double narrow = D.Shape == "minecart" ? 0.42 : 1, flange = Math.Min(0.03, radius * 0.09);
        int segments = radius > 0.55 ? 22 : 18;
        Kit.Tube(part, [new(-0.68 * narrow, radius, z), new(0.68 * narrow, radius, z)], radius * 0.17, Material.Mechanical, 8, caps: false);
        foreach (int side in Workshop.BothSides)
        {
            Vec3 At(double x) => new(side * x * narrow, radius, z);
            (double X, double Radius)[] tread = Detail > 0
                ? [(0.678, 1 + flange / radius - 0.02), (0.692, 1 + flange / radius), (0.712, 1 + flange / radius), (0.722, 1), (0.812, 0.995), (0.812, 0.86)] : [(0.69, 1), (0.812, 1)];
            Kit.Tube(part, [.. tread.Select(t => At(t.X))], [.. tread.Select(t => t.Radius * radius)], Material.Mechanical, segments);
            if (Detail == 0) continue;
            if (spokes == 0)
            {
                Kit.Tube(part, [At(0.8), At(0.8145)], radius * 0.76, Material.Underbody, segments);
                Kit.Tube(part, [At(0.8), At(0.835)], [radius * 0.4, radius * 0.27], Material.Mechanical, 10);
                continue;
            }
            Kit.Tube(part, [At(0.8), At(0.816)], radius * 0.85, Material.Underbody, segments);
            for (int i = 0; i < spokes; i++)
            {
                double a = (double)i / spokes * Math.PI * 2;
                Vec3 Along(double r) => new(side * 0.822, radius + Math.Cos(a) * radius * r, z + Math.Sin(a) * radius * r);
                Kit.Strut(part, Along(0.12), Along(0.87), 0.03, radius * 0.09, Material.Paint2, Vec3.Right);
            }
            Kit.Tube(part, [At(0.8), At(0.85)], radius * 0.2, Material.Paint2, 10);
        }
    }

    /// <summary>Two wheelsets in a frame: side frames outside the wheels, axle boxes, coil springs and a bolster.</summary>
    /// <param name="wheelbase">Between its two axles.</param>
    protected void Bogie(char end, double z, double wheelbase, bool closed = false)
    {
        const double x = 0.93;
        double radius = D.WheelRadius, y = radius + 0.1;
        string part = Kit.AddNode(new($"Bogie_{end}", Body, new(0, radius, z)) { Spin = Vec3.Up, Part = "bogie" });
        foreach (var (way, _) in Ends) Wheelset(z + way * wheelbase / 2, radius, part);
        Kit.Box(part, new(0, y + 0.06, z), 1.9, 0.18, 0.36, Material.Underbody);
        foreach (int side in Workshop.BothSides)
        {
            Kit.Box(part, new(side * x, y + 0.05, z), 0.09, 0.15, wheelbase + 0.36, Material.Trim);
            if (Detail == 0) continue;
            Kit.Slab(part, (side * (x - 0.045), side * (x + 0.045)), (y - 0.24, y), (z - wheelbase * 0.17, z + wheelbase * 0.17), Material.Trim, 0.02);
            foreach (var (way, _) in Ends)
            {
                double axle = z + way * wheelbase / 2;
                Kit.Box(part, new(side * (x + 0.02), radius, axle), 0.15, 0.24, 0.22, Material.Mechanical, 0.05);
                if (!Fine) continue;
                Kit.Tube(part, [new(side * (x + 0.02), radius - 0.06, axle - way * 0.26), new(side * (x + 0.02), y + 0.02, axle - way * 0.26)], 0.065, Material.Mechanical, 8);
                Kit.Strut(part, new(side * x, y - 0.02, z + way * wheelbase * 0.17), new(side * x, radius - 0.02, axle - way * 0.1), 0.07, 0.07, Material.Trim);
            }
            if (!Fine) continue;
            foreach (var (way, _) in Ends) Kit.Tube(part, [new(side * (x + 0.03), y - 0.2, z + way * 0.12), new(side * (x + 0.03), y + 0.14, z + way * 0.12)], 0.085, Material.Mechanical, 8);
            if (closed) Kit.Box(part, new(side * (x + 0.06), y - 0.02, z), 0.03, 0.1, wheelbase * 0.8, Material.Mechanical);
        }
    }

    /// <summary>Two single axles on leaf springs, straight under the body.</summary>
    protected void TwoAxles(double wheelbase)
    {
        double radius = D.WheelRadius;
        foreach (var (way, _) in Ends)
        {
            double z = way * wheelbase / 2;
            Wheelset(z, radius);
            foreach (int side in Workshop.BothSides)
            {
                Kit.Box(Body, new(side * 0.95, radius + 0.02, z), 0.14, 0.28, 0.24, Material.Mechanical, 0.05);
                if (Detail == 0) continue;
                Kit.Box(Body, new(side * 0.95, radius + 0.24, z), 0.09, 0.05, 1.0, Material.Trim);
                Kit.Box(Body, new(side * 0.95, radius + 0.2, z), 0.085, 0.05, 0.62, Material.Trim);
                foreach (var (end, _) in Ends) Kit.Box(Body, new(side * 0.91, radius + 0.16, z + end * 0.19), 0.05, 0.5, 0.05, Material.Trim);
            }
        }
    }

    /// <summary>The frame under a floor: side channels, a spine and headstocks. `y` is its top.</summary>
    protected void Frame(double y, double width, double length, Material material = Material.Trim, double height = 0.24)
    {
        foreach (int side in Workshop.BothSides)
        {
            Kit.Box(Body, new(side * (width / 2 - 0.05), y - height / 2, 0), 0.1, height, length, material);
            if (Detail > 0) Kit.Box(Body, new(side * 0.22, y - height * 0.7, 0), 0.12, height * 1.2, length - 0.1, Material.Underbody);
        }
        foreach (var (way, _) in Ends) Kit.Box(Body, new(0, y - height / 2 - 0.02, way * (length / 2 - 0.06)), width, height + 0.06, 0.12, material);
        Kit.Box(Body, new(0, y - 0.03, 0), width - 0.18, 0.05, length - 0.2, Material.Underbody);
    }

    // ---------------------------------------------------------------- couplings

    /// <summary>Buffers, a screw coupling and hoses at both ends.</summary>
    protected void Buffers(double end, double y = 1.05)
    {
        const double x = 0.875;
        Hook = y;
        foreach (var (way, letter) in Ends)
        {
            double Out(double z) => way * (end + z);
            string part = Kit.AddNode(new($"Coupler_{letter}", Body, new(0, y, Out(0.52))) { Part = "coupler" });
            foreach (int side in Workshop.BothSides)
            {
                Vec3 At(double z) => new(side * x, y, Out(z));
                Kit.Tube(Body, [At(-0.02), At(0.34)], 0.105, Material.Trim, 10);
                Kit.Tube(Body, [At(0.3), At(0.5)], 0.075, Material.Mechanical, 8);
                Kit.Tube(Body, [At(0.49), At(0.52), At(0.545)], [0.225, 0.225, 0.16], Material.Trim, 14);
                if (Fine) Kit.Box(Body, At(0.01), 0.32, 0.32, 0.04, Material.Trim, 0.04);
            }
            Kit.Box(part, new(0, y, Out(0.14)), 0.09, 0.14, 0.34, Material.Mechanical, 0.02);
            if (!Fine) continue;
            Kit.Tube(part, [new(0, y + 0.03, Out(0.3)), new(0, y + 0.12, Out(0.36)), new(0, y + 0.06, Out(0.42))], 0.028, Material.Mechanical, 5);
            foreach (int side in Workshop.BothSides) Kit.Tube(part, [new(side * 0.06, y - 0.02, Out(0.26)), new(side * 0.06, y - 0.3, Out(0.32)), new(0, y - 0.42, Out(0.34))], 0.02, Material.Mechanical, 4);
            foreach (int side in Workshop.BothSides) Kit.Tube(Body, [new(side * 0.36, y - 0.08, Out(0)), new(side * 0.37, y - 0.14, Out(0.16)), new(side * 0.38, y - 0.42, Out(0.2))], 0.025, Material.Rubber, 5);
        }
    }

    /// <summary>The simple bar of a tram.</summary>
    protected void DrawBars(double end, double y)
    {
        Hook = y;
        foreach (var (way, letter) in Ends)
        {
            string part = Kit.AddNode(new($"Coupler_{letter}", Body, new(0, y, way * (end + 0.3))) { Part = "coupler" });
            Kit.Box(part, new(0, y, way * (end + 0.05)), 0.12, 0.1, 0.5, Material.Mechanical, 0.02);
            Kit.Box(part, new(0, y, way * (end + 0.26)), 0.24, 0.16, 0.12, Material.Trim, 0.03);
        }
    }

    // ---------------------------------------------------------------- outside

    /// <summary>What hangs under the floor. It's an option, so cheap ones do without.</summary>
    protected void Underfloor(double y, double width, double room)
    {
        if (D.Under == "none" || Detail == 0 || room < 1) return;
        int n = Math.Max(1, (int)Math.Floor(room / 1.25));
        double height = Math.Min(0.55, y - 0.28), length = room / n * 0.82;
        for (int i = 0; i < n; i++)
            foreach (int side in Workshop.BothSides)
            {
                int kind = (i * 2 + (side > 0 ? 1 : 0)) % 3;
                double z = ((i + 0.5) / n - 0.5) * room, x = side * (width / 2 - 0.36);
                if (D.Under == "tanks" && kind == 0)
                {
                    double radius = Math.Min(0.24, height * 0.5), middle = y - height * 0.5;
                    Kit.Tube(Body, [new(x, middle, z - length / 2), new(x, middle, z - length / 2 + 0.06), new(x, middle, z + length / 2 - 0.06), new(x, middle, z + length / 2)], [0.6 * radius, radius, radius, 0.6 * radius], Material.Mechanical, 12);
                    if (Fine) foreach (double e in new[] { -0.25, 0.25 }) Kit.Box(Body, new(x, middle, z + e * length), Math.Min(0.5, height) + 0.02, 0.04, 0.05, Material.Trim);
                    continue;
                }
                Kit.Box(Body, new(x, y - height / 2 - 0.01, z), 0.56, height * (kind == 1 ? 0.8 : 1), length, Material.Trim, 0.025);
                if (Fine) foreach (double e in new[] { -0.22, 0.22 }) Kit.Box(Body, new(x + side * 0.284, y - height / 2 - 0.01, z + e * length), 0.012, height * 0.55, length * 0.36, Material.Plastic);
            }
    }

    /// <summary>Lamps at both ends: head lamps with a red one beside each.</summary>
    protected void EndLamps(double z, double y, double x, double radius)
    {
        foreach (var (way, end) in Ends)
            foreach (int side in Workshop.BothSides)
            {
                RoundLamp.Draw(Kit, $"Headlight_{end}{Workshop.Letter(side)}", new(side * x, y, way * z), radius, way);
                if (Detail > 0) TailLamp($"{end}{Workshop.Letter(side)}", new(side * (x + radius * 2.3), y, way * z), radius * 0.55, way);
            }
    }

    protected void TailLamp(string end, Vec3 at, double radius, int way) => RoundLamp.Draw(Kit, $"Taillight_{end}", at, radius, way, Material.LightTail, Material.Trim);

    // Rails, ladders and steps vanish from far away. Without their posts they would float.

    protected void Handrail(Vec3 from, Vec3 to, IEnumerable<Vec3> posts, double floor, Material material = Material.Paint2)
    {
        if (Detail == 0) return;
        Kit.Tube(Body, [from, to], 0.02, material, 5);
        foreach (var p in posts) Kit.Tube(Body, [p with { Y = floor }, p], 0.018, material, 5);
    }

    /// <param name="across">True for a ladder on an end wall, whose rungs go from left to right.</param>
    protected void Ladder(double x, double z, double from, double to, double width = 0.36, bool across = false)
    {
        if (Detail == 0) return;
        Vec3 At(double off, double y) => across ? new(x + off, y, z) : new(x, y, z + off);
        foreach (int side in Workshop.BothSides) Kit.Tube(Body, [At(side * width / 2, from), At(side * width / 2, to)], 0.018, Material.Trim, 4);
        if (Fine) for (double y = from + 0.12; y < to; y += 0.32) Kit.Tube(Body, [At(-width / 2, y), At(width / 2, y)], 0.014, Material.Trim, 4);
    }

    protected void Step(double x, double y, double z, double width = 0.5)
    {
        if (Detail == 0) return;
        Kit.Box(Body, new(x, y, z), 0.2, 0.035, width, Material.Mechanical);
        if (Fine) foreach (int side in Workshop.BothSides) Kit.Box(Body, new(x, y + 0.2, z + side * width / 2), 0.05, 0.42, 0.025, Material.Trim);
    }

    /// <summary>What takes the current from above: an arm that folds, or a pole on a spring.</summary>
    /// <param name="way">Which way the knee of the arm points away from.</param>
    protected void Collector(double y, double z, int way = 1, string id = "")
    {
        if (D.Current == "none") return;
        string part = Kit.AddNode(new($"Pantograph{id}", Body, new(0, y, z)) { Part = "pantograph" });
        if (D.Current == "pole")
        {
            Kit.Tube(part, [new(0, y, z), new(0, y + 0.2, z)], [0.2, 0.12], Material.Trim, 10);
            Kit.Tube(part, [new(0, y + 0.18, z), new(0, y + 1.5, z - 3.4)], [0.035, 0.018], Material.Mechanical, 6);
            Kit.Box(part, new(0, y + 1.53, z - 3.44), 0.06, 0.1, 0.16, Material.Chrome);
            return;
        }
        foreach (int side in Workshop.BothSides)
        {
            Kit.Box(part, new(side * 0.42, y + 0.12, z), 0.05, 0.05, 1.15, Material.Trim);
            foreach (var (end, _) in Ends) Kit.Tube(part, [new(side * 0.42, y - 0.02, z + end * 0.45), new(side * 0.42, y + 0.11, z + end * 0.45)], [0.07, 0.045], Material.Paint2, 8); // insulators
        }
        foreach (var (end, _) in Ends) Kit.Box(part, new(0, y + 0.12, z + end * 0.5), 0.86, 0.05, 0.05, Material.Trim);
        Vec3 knee = new(0, y + 0.72, z - way * 0.78), top = new(0, y + 1.42, z + way * 0.12);
        Kit.Tube(part, [new(0, y + 0.16, z + way * 0.42), knee], 0.045, Material.Mechanical, 6);
        foreach (int side in Workshop.BothSides) Kit.Tube(part, [knee with { X = side * 0.06 }, top with { X = side * 0.4 }], 0.026, Material.Mechanical, 5);
        if (Fine) Kit.Tube(part, [new(0.1, y + 0.16, z + way * 0.16), new(0.08, knee.Y - 0.08, knee.Z)], 0.02, Material.Trim, 4);
        foreach (double off in new[] { 0.09, -0.09 }) // the strips that touch the wire
            Kit.Tube(part, [new(-0.82, top.Y - 0.08, top.Z + off), new(-0.58, top.Y + 0.03, top.Z + off), new(0.58, top.Y + 0.03, top.Z + off), new(0.82, top.Y - 0.08, top.Z + off)], 0.022, Material.Chrome, 5);
    }

    // ---------------------------------------------------------------- inside

    /// <summary>Seats down both sides of an aisle, and poles to hold on to if `top` says how high they reach.</summary>
    protected void Seats(double floor, double half, IReadOnlyList<double> rows, double aisle, double top = 0)
    {
        if (!Kit.Car.Detail.Opens) return;
        string part = Kit.AddNode(new("Seats", Body, new(0, floor, 0)) { Part = "interior" });
        foreach (double z in rows)
            foreach (int side in Workshop.BothSides)
            {
                double inner = side * aisle, outer = side * (half - 0.08);
                int n = Math.Abs(outer - inner) > 0.8 ? 2 : 1;
                for (int i = 0; i < n; i++) Kit.AddPlace(new(Body, new(Maths.Lerp(inner, outer, (i + 0.5) / n), floor + 0.44, z)));
                Kit.Slab(part, (inner, outer), (floor + 0.36, floor + 0.44), (z - 0.21, z + 0.21), Material.Plastic);
                Kit.Slab(part, (inner, outer), (floor + 0.44, floor + 0.92), (z - 0.21, z - 0.27), Material.Plastic);
                Kit.Slab(part, (side * (aisle + 0.12), side * (aisle + 0.17)), (floor, floor + 0.36), (z - 0.05, z + 0.05), Material.Mechanical);
            }
        if (top == 0) return;
        foreach (double z in rows.Where((_, i) => i % 2 == 0))
            foreach (int side in Workshop.BothSides) Kit.Tube(part, [new(side * aisle, floor, z - 0.24), new(side * aisle, top, z - 0.24)], 0.017, Material.Chrome, 5, caps: false);
    }

    /// <summary>The driver's desk and seat.</summary>
    protected void Desk(double floor, double half, double z, int way, string id = "")
    {
        if (!Kit.Car.Detail.Opens) return;
        double seat = z - way * 0.62;
        string desk = Kit.AddNode(new($"Desk{id}", Body, new(0, floor, z)) { Part = "interior" });
        Kit.Box(desk, new(0, floor + 0.42, z), half * 1.5, 0.84, 0.34, Material.Plastic, 0.05);
        Kit.Box(desk, new(half * 0.1, floor + 0.88, z - way * 0.03), 0.34, 0.1, 0.2, Material.Trim);
        string part = Kit.AddNode(new($"Seat_Driver{id}", Body, new(0, floor, seat)) { Part = "seat" });
        Kit.Box(part, new(0, floor + 0.5, seat), 0.44, 0.09, 0.42, Material.Plastic);
        Kit.Box(part, new(0, floor + 0.8, z - way * 0.82), 0.42, 0.55, 0.07, Material.Plastic);
        Kit.Tube(part, [new(0, floor, seat), new(0, floor + 0.46, seat)], 0.05, Material.Mechanical, 6);
    }

    /// <summary>The usual cross-section: sill, waist, windows, the edge of the roof, and a round roof. A stripe adds a narrow row under the windows.</summary>
    protected static (double X, double Y)[] Section(double half, double sill, double belt, double top, double edge, double height, double stripe = 0) =>
    [
        (half - 0.03, sill), (half, sill + (belt - sill) * 0.45), (half, belt - stripe), .. stripe != 0 ? [(half, belt - 0.001)] : Array.Empty<(double, double)>(),
        (half - 0.03, top), (half - 0.06, edge), (half * 0.87, Maths.Lerp(edge, height, 0.55)), (half * 0.52, Maths.Lerp(edge, height, 0.88)), (0, height),
    ];

    protected static double[] Spread(double from, double to, int n) => [.. BodyKit.Spread(from, to, n)];
}
