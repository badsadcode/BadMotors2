namespace BadMotors.Core;

/// <summary>
/// What buses and the big motorhome have in common. The road is y = 0, the nose points to +Z and the doors are on the right.
/// Passengers stand on a deck above the axles; the skirt hangs down to the clearance, with steps behind the doors.
/// </summary>
internal abstract class BusKit
{
    protected const string Body = "Body";

    protected readonly BodyKit Kit;
    protected readonly CarDesign D;
    /// <summary>Half the width, length, radius of a wheel, and the lower edge of the skirt.</summary>
    protected readonly double Half, Length, Radius, Skirt;
    /// <summary>Radius of the opening for a wheel, half the bay it sits in, and the top of the lowest panels.</summary>
    protected readonly double Opening, HalfArch, Low;
    protected bool Fine => Kit.Fine;
    protected int Detail => Kit.Detail;
    protected bool Opens => Kit.Car.Detail.Opens;

    protected BusKit(BodyKit kit)
    {
        (Kit, D) = (kit, kit.Car.Design);
        (Half, Length, Radius, Skirt) = (D.Width / 2, D.Length, D.WheelRadius, D.Clearance);
        Opening = Radius + 0.085;
        HalfArch = Opening + 0.07;
        Low = Radius + Opening + 0.06;
    }

    protected Drawn Finish(int openEdges, double perMetre = 850) =>
        new(new("road", Maths.Round(D.Length * perMetre / 10) * 10) { Drive = "rear", Wheelbase = Maths.Fixed(D.Wheelbase, 3), ListsJoints = false }, OpenEdges: openEdges);

    /// <summary>How far something at `x` stands back when the wall is bowed by `bow` in the middle.</summary>
    protected double Bowed(double x, double bow) => bow * (1 - Math.Pow(x / Half, 2));

    // ---------------------------------------------------------------- bays

    protected Bay Arch(double z, double inner, BayKind left = BayKind.Window, BayKind right = BayKind.Window) => new(HalfArch * 2, left, right) { Arch = new(z, Radius, Opening, inner) };

    /// <summary>A door of two leaves on the right, and one window on the left.</summary>
    protected static IEnumerable<Bay> TwoLeaves(double width) => Bay.Row(2, width, BayKind.Window, BayKind.Door).Select((b, i) => b with { Joined = i == 1 });

    // ---------------------------------------------------------------- wheels

    /// <summary>A lorry wheel: a deep dish in front, a bulging hub behind. A long bus has six, so they do without what nobody sees.</summary>
    /// <param name="twin">Two tyres side by side.</param>
    protected void Wheel(BodyKit kit, string name, Vec3 hub, double width, bool twin, int axle)
    {
        int side = Math.Sign(hub.X), segments = Detail switch { 0 => 9, 1 => 13, _ => D.Bendy ? 16 : 20 };
        double radius = Radius, w = width / 2, r = radius * 0.57;
        bool lean = D.Bendy;
        string part = kit.AddNode(new(name, Body, hub) { Part = "wheel", Wheel = new(radius, twin ? width * 2 + 0.03 : width, side, axle, twin ? 0 : 0.6) });

        void Turn((double X, double Radius)[] profile, Func<int, Material> material, double smooth, bool outside)
        {
            var faces = kit.Car.Mesh.Lathe(hub, [.. profile.Select(p => (p.X * side, p.Radius))], segments, material, smooth);
            if (side < 0 != outside) faces.ForEach(f => f.Flip());
            kit.Claim(faces, part);
        }

        void Tyre(double off, bool hidden)
        {
            (double X, double Radius)[] profile = Detail == 0 || hidden ? [(w, r), (w - 0.02, radius), (-w + 0.02, radius), (-w, r)]
                : lean ? [(w - 0.012, r), (w, radius * 0.8), (w - 0.03, radius), (-w + 0.03, radius), (-w + 0.012, r)]
                : [(w - 0.012, r), (w, radius * 0.8), (w - 0.03, radius), (-w + 0.03, radius), (-w, radius * 0.8), (-w + 0.012, r)];
            Turn([.. profile.Select(p => (p.X + off, p.Radius))], _ => Material.Rubber, 40, true);
        }

        Tyre(0, false);
        if (twin) Tyre(-width - 0.03, lean);
        Turn(Detail == 0 ? [(w - 0.012, r), (w - 0.02, 0)]
            : twin ? [(w - 0.012, r), (w - 0.03, r * 0.93), (w - 0.15, r * 0.84), (w - 0.15, r * 0.42), (w - 0.03, r * 0.36), (w - 0.02, 0)]
            : [(w - 0.012, r), (w - 0.03, r * 0.93), (w - 0.055, r * 0.86), (w - 0.015, r * 0.55), (w + 0.015, r * 0.42), (w + 0.05, r * 0.32), (w + 0.055, 0)],
            ring => ring > (twin ? 2 : 3) ? Material.Mechanical : Material.Rim, 32, false);

        double back = twin ? -width * 1.5 - 0.03 : -w;
        Vec3 At(double x) => hub with { X = hub.X + side * x };
        kit.Tube(part, [At(back + 0.02), At(back + 0.03)], r * 1.02, Material.Underbody, lean ? 8 : segments);
        if (!Fine || (lean && twin)) return;
        for (int i = 0; i < 8; i++) // nuts
        {
            double a = i / 8.0 * Math.PI * 2, away = r * (twin ? 0.62 : 0.7), x = twin ? w - 0.15 : w - 0.035;
            kit.Box(part, new(hub.X + side * (x + 0.01), hub.Y + Math.Cos(a) * away, hub.Z + Math.Sin(a) * away), 0.03, 0.03, 0.03, Material.Mechanical);
        }
    }

    /// <summary>Two axles with their wheels.</summary>
    /// <param name="gap">Between a wheel and the flank.</param>
    protected void TwoAxles(double front, double rear, double gap, double narrower, (double Front, double Rear) widths, bool gearbox)
    {
        foreach (var (z, end, width, twin) in new[] { (front, 'F', widths.Front, false), (rear, 'R', widths.Rear, true) })
        {
            foreach (int side in Workshop.BothSides) Wheel(Kit, $"Wheel_{end}{Workshop.Letter(side)}", new(side * (Half - gap - width / 2), Radius, z), width, twin, twin ? 1 : 0);
            Kit.Box(Body, new(0, Radius, z), D.Width - narrower, 0.14, 0.16, Material.Mechanical);
        }
        if (gearbox && Detail > 0) Kit.Box(Body, new(0, Radius + 0.02, rear), 0.42, 0.4, 0.44, Material.Mechanical, 0.1);
    }

    // ---------------------------------------------------------------- outside

    /// <summary>A bumper that follows the nose or the tail and turns the corners.</summary>
    /// <param name="wall">Z of the wall behind it, from a distance to the middle.</param>
    /// <param name="corner">How far it reaches round, and how far it has turned at the corner itself.</param>
    protected void Bumper(BodyKit kit, string name, double y, Func<double, double> wall, int way, (double, double)[] profile, Material material, double share = 0.99, double corner = 0.2, double shoulder = 0.02)
    {
        kit.AddNode(new(name, Body, Vec3.Zero) { Part = "bumper" });
        double[] along = [-0.99, -0.95, -0.5, 0, 0.5, 0.95, 0.99];
        Station[] path = [.. along.Select((u, i) => new Station(
            new(u * Half * share, y, wall(u * Half) - way * (i is 0 or 6 ? corner : i is 1 or 5 ? shoulder : 0)),
            i switch { 0 => -Vec3.Right, 6 => Vec3.Right, _ => new(0, 0, way) }))];
        kit.Claim(kit.Car.Mesh.Sweep(path, profile, material, 30), name);
    }

    protected static (double, double)[] BumperProfile(double half) => [(-0.04, -half), (0.05, -half), (0.07, -half * 0.6), (0.07, half * 0.6), (0.05, half), (-0.04, half)];

    /// <summary>Tail lamps, one above the other. `at` is the middle one on the left.</summary>
    protected void TailLamps(Vec3 at, double height)
    {
        foreach (int side in Workshop.BothSides)
        {
            var middle = at with { X = side * at.X };
            string part = Kit.AddNode(new($"Taillight_{Workshop.Letter(side)}", Body, middle) { Light = "tail" });
            if (Detail == 0)
            {
                Kit.Box(part, middle, 0.15, height * 2.9, 0.05, Material.LightTail);
                continue;
            }
            foreach (var (i, material) in new[] { Material.LightTail, Material.LightIndicator, Material.LightTail }.Index()) Kit.Box(part, middle with { Y = at.Y + (i - 1) * height }, 0.15, height * 0.9, 0.05, material);
        }
    }

    /// <summary>Strips along the flanks from bay to bay, but not over doors.</summary>
    protected void Strips(IReadOnlyList<Bay> bays, IReadOnlyList<double> edges, double[] heights, double height, Material material, bool overWheels = true)
    {
        foreach (int side in Workshop.BothSides)
        {
            var runs = new List<(double Front, double Back)>();
            bool going = false;
            for (int i = 0; i < bays.Count; i++)
            {
                bool fits = i > 0 && i < bays.Count - 1 && !(side < 0 && bays[i].Right == BayKind.Door) && (overWheels || bays[i].Arch is null);
                if (fits && going) runs[^1] = (runs[^1].Front, edges[i + 1]);
                else if (fits) runs.Add((edges[i], edges[i + 1]));
                going = fits;
            }
            foreach (var (front, back) in runs)
                if (front - back > 0.12)
                    foreach (double y in heights) Kit.Box(Body, new(side * (Half + 0.004), y, (front + back) / 2), 0.024, height, front - back - 0.03, material);
        }
    }

    // ---------------------------------------------------------------- inside

    /// <param name="Name">Goes after the name of its seats.</param>
    /// <param name="High">A thin floor above the wheels, more steps, and benches for two.</param>
    protected sealed record Saloon(IReadOnlyList<double> Edges, IReadOnlyList<Bay> Bays, double Deck, double Top, double FirstRow, string Name = "", bool High = false);

    private sealed class Stretch(bool door, double front, double back)
    {
        public readonly bool Door = door;
        public double Front = front, Back = back;
    }

    /// <summary>Deck, steps at the doors, seats and poles.</summary>
    protected void Furnish(BodyKit kit, Saloon s)
    {
        var (edges, deck, high) = (s.Edges, s.Deck, s.High);
        double wall = Half - 0.08, floor = Skirt + 0.05;
        string seats = kit.AddNode(new($"Seats{s.Name}", Body, new(0, deck, 0)) { Part = "interior" });
        var runs = new List<Stretch>();
        for (int i = 0; i < s.Bays.Count; i++)
        {
            bool door = s.Bays[i].Right == BayKind.Door;
            if (runs.Count > 0 && runs[^1].Door == door) runs[^1].Back = edges[i + 1];
            else runs.Add(new(door, edges[i], edges[i + 1]));
        }
        runs[0].Front -= 0.05;
        runs[^1].Back += 0.05;

        foreach (var q in runs)
        {
            kit.Slab(Body, (q.Door ? -wall + 0.55 : -wall, wall), (high && !q.Door ? deck - 0.05 : floor, deck), (q.Back, q.Front), Material.Plastic);
            if (!q.Door) continue;
            for (int i = 1; i <= (high ? 2 : 1); i++) // steps
                kit.Slab(Body, (-wall + (high ? 0.18 * i : 0.27), -wall + 0.55), (floor + (i - 1) * (deck - floor) / 3, Maths.Lerp(floor, deck, high ? i / 3.0 : 0.5)), (q.Back, q.Front), Material.Plastic);
            if (high) foreach (double z in new[] { q.Back, q.Front - 0.02 }) kit.Slab(Body, (-wall, -wall + 0.55), (floor, deck), (z, z + 0.02), Material.Plastic);
        }

        double last = edges[^1] + 0.45;
        int rows = Math.Max(2, (int)Math.Floor((s.FirstRow - last) / 0.78));
        foreach (double z in BodyKit.Spread(s.FirstRow, last, rows))
            foreach (int side in Workshop.BothSides)
                if (side > 0 || !runs.Any(q => q.Door && z < q.Front + 0.3 && z > q.Back - 0.3))
                    if (high) DoubleSeat(kit, seats, side, deck, z); else SingleSeat(kit, seats, side * (Half - 0.33), deck, z);
        if (!Fine) return;
        foreach (var q in runs.Where(q => q.Door))
            foreach (double z in new[] { q.Front + 0.04, q.Back - 0.04 }) kit.Tube(seats, [new(-wall + 0.6, deck, z), new(-wall + 0.6, s.Top + 0.12, z)], 0.018, Material.Chrome, 5, caps: false);
        foreach (int side in Workshop.BothSides) kit.Tube(seats, [new(side * 0.42, s.Top + 0.06, s.FirstRow + 0.25), new(side * 0.42, s.Top + 0.06, edges[^1] + 0.3)], 0.016, Material.Chrome, 5);
    }

    private static void SingleSeat(BodyKit kit, string part, double x, double deck, double z)
    {
        kit.AddPlace(new(Body, new(x, deck + 0.44, z)));
        kit.Slab(part, (x - 0.2, x + 0.2), (deck + 0.38, deck + 0.44), (z - 0.2, z + 0.2), Material.Seat);
        kit.Slab(part, (x - 0.2, x + 0.2), (deck + 0.44, deck + 0.86), (z - 0.24, z - 0.19), Material.Seat);
        kit.Slab(part, (x - 0.04, x + 0.04), (deck, deck + 0.38), (z - 0.05, z + 0.05), Material.Mechanical);
    }

    private void DoubleSeat(BodyKit kit, string part, int side, double deck, double z)
    {
        double wall = Half - 0.08, w = Math.Min(0.45, (wall - 0.24) / 2), c = side * (wall - 0.02 - w);
        foreach (int q in w > 0.35 ? Workshop.BothSides : [0]) kit.AddPlace(new(Body, new(c + q * w * 0.5, deck + 0.44, z + 0.03)));
        kit.Slab(part, (c - w, c + w), (deck + 0.3, deck + 0.44), (z - 0.2, z + 0.22), Material.Seat);
        kit.Slab(part, (c - w, c + w), (deck + 0.36, deck + 1.04), (z - 0.27, z - 0.19), Material.Seat);
        kit.Slab(part, (c - w + 0.05, c + w - 0.05), (deck, deck + 0.3), (z - 0.1, z + 0.1), Material.Mechanical);
    }

    /// <summary>The driver sits on the left, with half a wall behind.</summary>
    protected void DriversPlace(double nose, double deck)
    {
        double z = nose - 0.24, x = Half * 0.5;
        string seat = Kit.AddNode(new("Seat_Driver", Body, new(x, deck, z - 0.72)) { Part = "seat" });
        string desk = Kit.AddNode(new("Desk", Body, new(0, deck, z)) { Part = "interior" });
        Kit.Box(desk, new(Half * 0.12, deck + 0.3, z + 0.06), Half * 1.55, 0.6, 0.26, Material.Plastic, 0.04);
        Kit.Box(seat, new(x, deck + 0.42, z - 0.72), 0.46, 0.1, 0.44, Material.Plastic, 0.03);
        Kit.Box(seat, new(x, deck + 0.78, z - 0.94), 0.44, 0.62, 0.08, Material.Plastic, 0.03);
        Kit.Box(seat, new(x, deck + 0.19, z - 0.72), 0.2, 0.38, 0.2, Material.Mechanical);
        Kit.Slab(desk, (0.12, Half - 0.08), (deck, deck + 0.95), (z - 1.12, z - 1.08), Material.Plastic);
        SteeringWheel(new(x, deck + 0.72, z - 0.26), (0.23, 0.1, 0.21), 0.42, new(x, deck + 0.45, z - 0.06), 0.025);
    }

    /// <param name="size">Of the ring: half its width, and how far its top edge is up and ahead.</param>
    /// <param name="foot">Where its column goes into the desk.</param>
    protected void SteeringWheel(Vec3 hub, (double Across, double Up, double Ahead) size, double spoke, Vec3 foot, double column)
    {
        string part = Kit.AddNode(new("SteeringWheel", Body, hub) { Part = "steering" });
        Vec3[] ring = [.. Enumerable.Range(0, 13).Select(i =>
        {
            double a = i / 12.0 * Math.PI * 2;
            return hub + new Vec3(Math.Cos(a) * size.Across, Math.Sin(a) * size.Up, Math.Sin(a) * size.Ahead);
        })];
        Kit.Tube(part, ring, 0.016, Material.Trim, 5, caps: false);
        Kit.Box(part, hub, spoke, 0.02, 0.05, Material.Trim);
        Kit.Tube("Desk", [hub, foot], column, Material.Trim, 6);
    }
}
