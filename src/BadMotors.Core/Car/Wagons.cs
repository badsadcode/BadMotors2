namespace BadMotors.Core;

/// <summary>Goods wagons, the handcar and the mine cart.</summary>
internal sealed class Wagons(BodyKit kit) : RailKit(kit)
{
    private const double PerMetre = 1700, Floor = 1.24;
    private double Half => D.Width / 2;
    /// <summary>Length without the buffers.</summary>
    private double Long => D.Length - 1.1;

    // ---------------------------------------------------------------- closed

    public Drawn BoxCar()
    {
        const double floor = 1.22;
        double half = Half, length = Long, height = D.Height, eaves = height - 0.62, door = Math.Min(1.9, length * 0.22), side = (length - door) / 2;
        var body = new BayBody(Kit, new()
        {
            Front = length / 2, Profile = [(half, floor), (half, floor + 0.4), (half, eaves - 0.32), (half, eaves), (half * 0.86, Maths.Lerp(eaves, height, 0.55)), (half * 0.5, Maths.Lerp(eaves, height, 0.88)), (0, height)], Windows = (2, 3),
            Bays = [new(side * 0.72), new(side * 0.28, BayKind.Vent), new(door, BayKind.Gate), new(side * 0.28, BayKind.Vent), new(side * 0.72)],
            Paint = (r, _) => r < 3 ? Material.Paint : Material.Roof, Lined = true, Inside = Material.Wood, Frame = 0.06, DoorPop = 0.09,
        });
        Kit.AddSpace(new(Body, new(0, floor, 0), D.Width - 0.06, eaves - floor, length));
        Frame(floor, D.Width - 0.06, length);
        TwoAxles(length * 0.58);
        Buffers(length / 2);
        if (Detail > 0) foreach (int s in Workshop.BothSides) BoxCarSide(s, floor, eaves, length, door);
        foreach (var (way, _) in Ends)
        {
            Ladder(way * (half - 0.5), way * (length / 2 + 0.05), floor - 0.1, height - 0.3, across: true);
            Step(half - 0.1, 0.62, way * (length / 2 - 0.35), 0.4);
            Step(-half + 0.1, 0.62, way * (length / 2 - 0.35), 0.4);
            if (Detail > 0) foreach (int s in Workshop.BothSides) Kit.Box(Body, new(s * 0.6, (floor + eaves) / 2, way * (length / 2 + 0.02)), 0.07, eaves - floor, 0.05, Material.Paint);
        }
        return Finish(PerMetre, body.OpenEdges);
    }

    /// <summary>Ribs, a brace, the rails of the sliding door and the seams between the boards.</summary>
    private void BoxCarSide(int side, double floor, double eaves, double length, double door)
    {
        double half = Half, high = eaves - floor, middle = (floor + eaves) / 2;
        foreach (var (a, b) in new[] { (length / 2, door / 2), (-door / 2, -length / 2) })
        {
            for (int i = 0; i <= 3; i++) Kit.Box(Body, new(side * (half + 0.018), middle, Maths.Lerp(a, b, i / 3.0) + (i == 0 ? -1 : i == 3 ? 1 : 0) * 0.04), 0.05, high, 0.07, Material.Paint);
            if (Fine) Kit.Strut(Body, new(side * (half + 0.012), floor + 0.05, a > 0 ? a - 0.1 : b + 0.1), new(side * (half + 0.012), eaves - 0.4, a > 0 ? b + 0.35 : a - 0.35), 0.03, 0.07, Material.Paint);
        }
        foreach (double y in new[] { floor + 0.02, eaves - 0.24 }) Kit.Box(Body, new(side * (half + 0.1), y, -door / 2), 0.05, 0.05, door * 2.05, Material.Mechanical);
        string part = side > 0 ? "Door_1L" : "Door_2R";
        if (Kit.Car.Nodes.ContainsKey(part))
        {
            foreach (double e in new[] { -0.3, 0.3 }) Kit.Box(part, new(side * (half + 0.02), middle - 0.1, e * door), 0.035, high - 0.45, 0.06, Material.Paint);
            Kit.Box(part, new(side * (half + 0.03), floor + 1.1, door * 0.42), 0.05, 0.3, 0.05, Material.Chrome);
        }
        if (!Fine) return;
        for (int row = 1; row < 6; row++)
            foreach (var (a, b) in new[] { (length / 2 - 0.08, door / 2 + 0.08), (-door / 2 - 0.08, -length / 2 + 0.08) })
                Kit.Slab(Body, (side * half, side * (half + 0.003)), (floor + row * 0.29, floor + row * 0.29 + 0.014), (b, a), Material.Trim);
    }

    public Drawn TankCar()
    {
        double half = Half, length = Long, y = Floor, height = D.Height, radius = Math.Min(half * 0.94, (height - 0.42 - y - 0.1) / 2), centre = y + 0.1 + radius, end = length / 2 - 0.42;
        string tank = Kit.AddNode(new("Tank", Body, new(0, centre, 0)) { Part = "tank" });
        const int segments = 22;
        Vec3 At(double z) => new(0, centre, z);
        Kit.AddSpace(new(Body, new(0, centre - radius, 0), radius * 2, radius * 2, end * 2) { Kind = "tank", Exact = true, Open = false, Fill = 0.76 });
        Frame(y, D.Width - 0.3, length);
        (double Z, double Share)[] dome = [(end, 0.32), (end - 0.05, 0.62), (end - 0.16, 0.88), (end - 0.34, 1)], whole = [.. dome, .. dome.Reverse().Select(p => (-p.Z, p.Share))];
        Kit.Tube(tank, [.. whole.Select(p => At(p.Z))], [.. whole.Select(p => p.Share * radius)], Material.Paint, segments);
        if (Detail > 0) Kit.Tube(tank, [At(0.24), At(-0.24)], radius + 0.008, Material.Paint2, segments);
        Kit.Tube(tank, [new(0, centre + radius - 0.08, 0), new(0, height - 0.12, 0), new(0, height - 0.04, 0), new(0, height, 0)], [0.42, 0.4, 0.34, 0.16], Material.Paint, 14);
        foreach (var (way, _) in Ends)
        {
            Kit.Box(Body, new(0, y + 0.22, way * end * 0.72), D.Width * 0.72, 0.44, 0.22, Material.Trim);
            if (Detail > 0) Kit.Tube(tank, [At(way * end * 0.72 + 0.04), At(way * end * 0.72 - 0.04)], radius + 0.012, Material.Trim, segments);
        }
        if (Detail > 0)
        {
            foreach (int side in Workshop.BothSides)
            {
                double shoulder = centre + radius * 0.82, walk = centre + radius * 0.9, rail = walk + 0.55;
                Ladder(side * (radius + 0.1), 0, y, shoulder, 0.4);
                Kit.Strut(Body, new(side * (radius + 0.1), shoulder, 0), new(side * 0.35, centre + radius + 0.02, 0), 0.4, 0.03, Material.Trim);
                Kit.Box(Body, new(side * 0.62, walk + 0.04, 0), 0.34, 0.03, length * 0.5, Material.Mechanical);
                Handrail(new(side * 0.8, rail, -length / 4), new(side * 0.8, rail, length / 4), Spread(-length / 4, length / 4, 3).Select(z => new Vec3(side * 0.8, rail, z)), centre + radius * 0.8, Material.Trim);
            }
            Kit.Tube(Body, [new(0, y + 0.14, 0.3), new(0, 0.72, 0.3)], 0.1, Material.Mechanical, 8); // the outlet
            Kit.Tube(Body, [new(-half * 0.7, 0.76, 0.3), new(half * 0.7, 0.76, 0.3)], 0.06, Material.Mechanical, 8);
        }
        foreach (var (way, letter) in Ends) Bogie(letter, way * (length / 2 - 1.6), 1.8);
        Buffers(length / 2);
        return Finish(PerMetre);
    }

    // ---------------------------------------------------------------- open

    public Drawn Gondola()
    {
        const double wall = 0.06;
        double half = Half, length = Long, y = Floor, height = D.Height, middle = (y + height) / 2;
        Frame(y, D.Width - 0.08, length);
        Kit.Box(Body, new(0, y + 0.02, 0), D.Width - 0.02, 0.06, length, Material.Wood);
        foreach (var (way, letter) in Ends)
        {
            Bogie(letter, way * (length / 2 - 1.75), 1.8);
            Kit.Slab(Body, (-half + wall, half - wall), (y + 0.05, height), (way * (length / 2 - wall), way * length / 2), Material.Paint);
            if (Detail > 0) foreach (double x in new[] { -0.6, 0, 0.6 }) Kit.Box(Body, new(x * half, middle, way * (length / 2 + 0.03)), 0.1, height - y, 0.07, Material.Paint);
            Ladder(way * (half - 0.3), way * (length / 2 + 0.09), y - 0.25, height - 0.05, 0.34, across: true);
        }
        int n = Math.Max(4, (int)Maths.Round(length / 1.45));
        double Along(double i) => Maths.Lerp(length / 2 - 0.05, -length / 2 + 0.05, i / n);
        foreach (int side in Workshop.BothSides)
        {
            Kit.Slab(Body, (side * (half - wall), side * half), (y + 0.05, height), (-length / 2, length / 2), Material.Paint);
            Kit.Box(Body, new(side * (half - 0.01), height, 0), 0.12, 0.09, length + 0.04, Material.Paint);
            if (Detail > 0) for (int i = 0; i <= n; i++) Kit.Box(Body, new(side * (half + 0.035), middle, Along(i)), 0.08, height - y + 0.02, 0.1, Material.Paint);
            if (Fine)
                for (int i = 0; i < n; i += 2)
                {
                    double z = Along(i + 0.5), width = length / n * 0.72;
                    string hatch = Kit.AddNode(new($"Hatch_{i / 2 + 1}{Workshop.Letter(side)}", Body, new(side * (half + 0.01), y + 0.12, z)) { Hinge = new(new(0, 0, 1), -side * 2.2), Part = "door" });
                    Kit.Box(hatch, new(side * (half + 0.012), y + 0.12 + 0.46, z), 0.03, 0.9, width, Material.Paint);
                    foreach (double e in new[] { -0.34, 0.34 }) Kit.Box(hatch, new(side * (half + 0.034), y + 0.58, z + e * width), 0.02, 0.92, 0.05, Material.Trim);
                }
        }
        Buffers(length / 2);
        Cargo.Load(Kit.Car, D.Cargo, new(D.Width - wall * 2 - 0.01, length - wall * 2 - 0.01, y + 0.05, 0, D.Cargo == "container" ? 0 : height - y - 0.05), Body);
        return Finish(PerMetre);
    }

    /// <summary>The floor of its tub slopes, so that the load runs out below.</summary>
    public Drawn Hopper()
    {
        const double wall = 0.05, bend = 1.95;
        double half = Half, length = Long, y = Floor, height = D.Height, end = length / 2 - 0.55;
        Frame(y, D.Width - 0.3, length);

        // an outer and an inner skin between two rings, so it's hollow
        Vec3[] Ring(double x, double at, double z) => [new(x, at, z), new(x, at, -z), new(-x, at, -z), new(-x, at, z)];
        void Walls(Vec3[] low, Vec3[] high, int way)
        {
            for (int i = 0; i < 4; i++)
            {
                int j = (i + 1) % 4;
                Vec3[] corners = [low[i], low[j], high[j], high[i]];
                var middle = (corners[0] + corners[1] + corners[2] + corners[3]) * 0.25;
                if (Kit.Car.AddFacing(corners, Material.Paint, new Vec3(middle.X, 0, middle.Z) * way) is { } f) Kit.Claim([f], Body);
            }
        }
        Vec3[] knee = Ring(half, bend, end), kneeInside = Ring(half - wall, bend + 0.02, end - wall);
        Walls(Ring(half * 0.62, y + 0.06, end * 0.42), knee, 1);
        Walls(knee, Ring(half, height, end), 1);
        Walls(Ring(half * 0.6, y + 0.12, end * 0.4), kneeInside, -1);
        Walls(kneeInside, Ring(half - wall, height, end - wall), -1);
        Kit.Box(Body, new(0, y + 0.09, 0), half * 1.22, 0.06, end * 0.84, Material.Paint);
        foreach (int side in Workshop.BothSides)
        {
            Kit.Box(Body, new(side * (half - 0.01), height, 0), 0.13, 0.09, end * 2 + 0.06, Material.Paint);
            Kit.Box(Body, new(0, height, side * (end - 0.01)), D.Width - 0.1, 0.09, 0.13, Material.Paint);
        }
        int n = Math.Max(4, (int)Maths.Round(length / 1.5));
        if (Detail > 0)
            foreach (int side in Workshop.BothSides)
            {
                for (int i = 0; i <= n; i++) Kit.Box(Body, new(side * (half + 0.03), (bend + height) / 2, Maths.Lerp(end - 0.05, -end + 0.05, (double)i / n)), 0.07, height - bend, 0.09, Material.Paint);
                foreach (var (way, _) in Ends)
                {
                    Kit.Strut(Body, new(side * (half - 0.12), y, way * (end + 0.35)), new(side * (half - 0.06), bend + 0.2, way * end), 0.1, 0.1, Material.Trim);
                    if (Fine) Kit.Tube(Body, [new(side * 0.75, y + 0.02, way * end * 0.2 - 0.3), new(side * (half + 0.02), y + 0.34, way * end * 0.2 - 0.3)], 0.035, Material.Mechanical, 6);
                }
                Kit.Box(Body, new(side * half * 0.78, y + 0.2, 0), 0.5, 0.05, end * 0.7, Material.Trim, frame: new(new(0.8, side * -0.6, 0), new(side * 0.6, 0.8, 0), new(0, 0, 1))); // the chute
            }
        foreach (var (way, letter) in Ends)
        {
            Bogie(letter, way * (length / 2 - 1.45), 1.8);
            Ladder(way * 0.7, way * (end + 0.08), y, height, across: true);
            Vec3 left = new(-half + 0.2, y + 1, way * (length / 2 - 0.06)), right = left with { X = half - 0.2 };
            Handrail(left, right, [left, right], y);
        }
        Buffers(length / 2);
        Cargo.Load(Kit.Car, D.Cargo, new(D.Width - wall * 2 - 0.01, (end - wall) * 2 - 0.01, bend, 0, height - bend), Body);
        return Finish(PerMetre);
    }

    public Drawn FlatCar()
    {
        double half = Half, length = Long, y = D.Height;
        Frame(y - 0.06, D.Width, length, Material.Paint, 0.3);
        Kit.Box(Body, new(0, y - 0.03, 0), D.Width - 0.02, 0.06, length, Material.Wood);
        if (Fine) for (int i = 1; i < 26; i++) Kit.Box(Body, new(0, y + 0.0015, Maths.Lerp(-length / 2, length / 2, i / 26.0)), D.Width - 0.05, 0.003, 0.014, Material.Trim);
        int n = Math.Max(4, (int)Maths.Round(length / 1.9));
        if (Detail > 0)
            foreach (int side in Workshop.BothSides)
            {
                for (int i = 0; i < n; i++)
                {
                    double z = Maths.Lerp(length / 2 - 0.5, -length / 2 + 0.5, (double)i / (n - 1));
                    Kit.Box(Body, new(side * (half + 0.04), y - 0.18, z), 0.09, 0.22, 0.14, Material.Trim);
                    if (D.Cargo is "logs" or "none") Kit.Box(Kit.AddNode(new("Stakes", Body, new(0, y, 0)) { Part = "stakes" }), new(side * (half + 0.045), y + 0.52, z), 0.06, 1.25, 0.09, Material.Mechanical);
                }
                Kit.Slab(Body, (side * (half - 0.4), side * (half - 0.3)), (y - 0.62, y - 0.3), (-length * 0.24, length * 0.24), Material.Trim);
            }
        foreach (var (way, letter) in Ends)
        {
            Bogie(letter, way * (length / 2 - 1.75), 1.8);
            Step(half - 0.12, 0.62, way * (length / 2 - 0.35), 0.4);
            Step(-half + 0.12, 0.62, way * (length / 2 - 0.35), 0.4);
        }
        Buffers(length / 2, 1.0);
        Cargo.Load(Kit.Car, D.Cargo, new(D.Width - (D.Cargo == "container" ? 0 : 0.3), length - 0.25, y, 0), Body);
        return Finish(PerMetre);
    }

    // ---------------------------------------------------------------- small ones

    /// <summary>Two people pump it along.</summary>
    public Drawn HandCar()
    {
        double length = D.Length, radius = D.WheelRadius, y = radius * 2 + 0.16, height = D.Height;
        foreach (var (way, _) in Ends)
        {
            Wheelset(way * length * 0.31, radius, spokes: Fine ? 8 : 0);
            foreach (int side in Workshop.BothSides) Kit.Box(Body, new(side * 0.58, radius + 0.02, way * length * 0.31), 0.1, 0.18, 0.16, Material.Mechanical);
            Kit.Box(Body, new(0, y - 0.09, way * (length / 2 - 0.1)), D.Width - 0.3, 0.1, 0.1, Material.Paint);
        }
        foreach (int side in Workshop.BothSides) Kit.Box(Body, new(side * 0.58, y - 0.1, 0), 0.09, 0.13, length, Material.Paint);
        int planks = Fine ? 9 : 3;
        for (int i = 0; i < planks; i++) Kit.Box(Body, new(0, y, Maths.Lerp(-length / 2, length / 2, (i + 0.5) / planks)), D.Width, 0.05, length / planks - 0.012, Material.Wood);
        foreach (int side in Workshop.BothSides)
            foreach (var (way, _) in Ends) Kit.Strut(Body, new(side * 0.2, y, way * 0.42), new(side * 0.09, height - 0.32, 0), 0.055, 0.055, Material.Paint);
        Kit.Box(Body, new(0, height - 0.3, 0), 0.3, 0.12, 0.14, Material.Mechanical);

        string pump = Kit.AddNode(new("Pump", Body, new(0, height - 0.26, 0)) { Hinge = new(Vec3.Right, 0.3), Part = "pump" });
        Kit.Box(pump, new(0, height - 0.22, 0), 0.07, 0.1, length * 0.76, Material.Paint);
        foreach (var (way, _) in Ends) Kit.Tube(pump, [new(-0.42, height - 0.2, way * length * 0.37), new(0.42, height - 0.2, way * length * 0.37)], 0.022, Material.Wood, 8);
        Kit.Tube(Body, [new(0.12, height - 0.24, 0.3), new(0.12, radius + 0.05, length * 0.2)], 0.022, Material.Mechanical, 6);
        foreach (int way in new[] { -1, 1 }) Kit.AddPlace(new(Body, new(0, y + 0.025, way * (length / 2 - 0.13)), way < 0 ? "driver" : "crew", "stand", way < 0 ? 0 : Math.PI));
        Hook = y - 0.1;
        return Finish(210);
    }

    public Drawn MineCart()
    {
        const double wall = 0.025;
        double length = D.Length, w = D.Width, radius = D.WheelRadius, y = radius * 2 + 0.1, height = D.Height, end = length * 0.46;
        foreach (var (way, _) in Ends)
        {
            Wheelset(way * length * 0.22, radius);
            Kit.Box(Body, new(0, y - 0.05, way * length * 0.44), w * 0.5, 0.12, 0.1, Material.Mechanical);
            Kit.Tube(Body, [new(0, y - 0.05, way * length * 0.46), new(0, y - 0.05, way * (length * 0.5 + 0.04))], 0.05, Material.Trim, 8);
        }
        foreach (int side in Workshop.BothSides) Kit.Box(Body, new(side * w * 0.23, y - 0.05, 0), 0.07, 0.1, length * 0.86, Material.Trim);

        string tub = Kit.AddNode(new("Tub", Body, new(0, y + 0.1, 0)) { Hinge = new(new(0, 0, 1), -0.8), Part = "dump" });
        TubSkin(tub, 0, end, 1);
        TubSkin(tub, wall, end - wall, -1);
        foreach (int side in Workshop.BothSides)
        {
            Kit.Box(tub, new(side * (w / 2 - 0.005), height, 0), 0.055, 0.05, end * 2 + 0.05, Material.Mechanical);
            Kit.Box(tub, new(0, height, side * (end - 0.005)), w, 0.05, 0.055, Material.Mechanical);
            if (Detail > 0) foreach (double z in new[] { -0.55, 0.55 }) Kit.Box(tub, new(side * (w / 2 + 0.008), (y + 0.36 + height) / 2, z * end), 0.02, height - y - 0.36, 0.07, Material.Mechanical);
        }
        if (Fine) // rivets
            foreach (int side in Workshop.BothSides)
                foreach (double z in new[] { -0.55, 0, 0.55 })
                    foreach (double down in new[] { 0.1, 0.3 }) Kit.Box(tub, new(side * (w / 2 + 0.014), height - down, z * end), 0.02, 0.025, 0.025, Material.Trim);
        Cargo.Load(Kit.Car, D.Cargo, new(w - wall * 2, (end - wall) * 2, y + 0.36, 0, height - y - 0.36), tub);
        Hook = y - 0.05;
        return Finish(280);
    }

    /// <summary>One skin of the tub, a trough that's closed at both ends.</summary>
    /// <param name="way">1 for the outside, -1 for the inside.</param>
    private void TubSkin(string tub, double gap, double end, int way)
    {
        var mesh = Kit.Car.Mesh;
        double w = D.Width, y = D.WheelRadius * 2 + 0.1, height = D.Height;
        (double X, double Y)[] half = [(w * 0.18 - gap, y + gap), (w * 0.36 - gap, y + 0.1 + gap * 0.6), (w / 2 - gap, y + 0.36), (w / 2 - gap, height)];
        int[] Loop(double z) => [.. half.Reverse().Select(p => mesh.Loose(new(p.X, p.Y, z))), .. half.Select(p => mesh.Loose(new(-p.X, p.Y, z)))];
        int[] front = Loop(end), back = Loop(-end);
        var made = new List<Face>();
        void Put(int[] corners, Vec3 outwards) { if (Kit.Car.AddFacing(corners, Material.Paint, outwards * way) is { } f) made.Add(f); }
        for (int i = 0; i + 1 < front.Length; i++)
        {
            var middle = (mesh.Points[front[i]] + mesh.Points[front[i + 1]]) * 0.5;
            Put([front[i], front[i + 1], back[i + 1], back[i]], new(middle.X, middle.Y - height, 0));
        }
        Put(front, new(0, 0, 1));
        Put(back, new(0, 0, -1));
        Kit.Claim(made, tub);
    }
}
