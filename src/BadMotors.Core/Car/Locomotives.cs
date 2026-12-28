namespace BadMotors.Core;

/// <summary>The electric and the diesel locomotive. Steam has a file of its own.</summary>
internal sealed class Locomotives(BodyKit kit) : RailKit(kit)
{
    public Drawn Electric()
    {
        const double sill = 1.02;
        double half = D.Width / 2, length = D.Length, machinery = length - 0.7 - 2 * 2.4;
        double[] lean = [0.03, 0, 0, 0.05, 0.36, 0.44, 0.62, 0.8, 0.9];
        var nose = new EndWall { Cuts = [-1, -0.88, -0.05, 0.05, 0.88, 1], Windows = [[1], [3]], Bow = 0.26, Rake = r => lean[r] };
        var body = new BayBody(Kit, new()
        {
            Front = length / 2 - 0.35, Profile = Section(half, sill, 2.2, 2.98, 3.16, D.Height - 0.12, 0.16), Windows = (3, 4), Nose = nose, Tail = nose with { Scale = 0.92 }, Doors = BayDoors.Hinged, Crease = 38,
            Bays =
            [
                new(0.95) { Scale = 0.92 }, new(0.65, BayKind.Window), new(0.65, BayKind.Door), new(0.15), .. Bay.Row(Math.Max(4, (int)Maths.Round(machinery / 1.5)), machinery, BayKind.Vent),
                new(0.15), new(0.65, BayKind.Door), new(0.65, BayKind.Window), new(0.95),
            ],
            Paint = (r, _) => r == 2 ? Material.Paint2 : r < 5 ? Material.Paint : Material.Roof, Lined = true, Frame = 0.07,
        });
        foreach (var (way, letter) in Ends)
        {
            double door = way * (length / 2 - 2.275);
            Bogie(letter, way * length * 0.265, 2.8, closed: true);
            Collector(D.Height - 0.14, way * length * 0.29, way, $"_{letter}");
            foreach (int side in Workshop.BothSides)
            {
                Step(side * (half - 0.1), 0.62, door, 0.55);
                if (Fine) foreach (double e in new[] { -0.4, 0.4 }) Kit.Tube(Body, [new(side * (half + 0.035), 1.25, door + e), new(side * (half + 0.035), 2.4, door + e)], 0.016, Material.Chrome, 4);
            }
            Kit.Box(Body, new(0, 0.96, way * (length / 2 - 0.36)), D.Width * 0.88, 0.36, 0.18, Material.Trim);
            Kit.Box(Body, new(0, 0.4, way * (length / 2 - 0.34)), D.Width * 0.8, 0.3, 0.06, Material.Trim, 0.04);
        }
        Kit.Box(Body, new(0, 0.9, 0), 2.1, 0.26, length - 1.2, Material.Underbody);
        Underfloor(sill, D.Width, length * 0.53 - 4.2);
        Buffers(length / 2 - 0.34);
        EndLamps(length / 2 - 0.17, 1.6, 0.86, 0.12);
        foreach (var (way, letter) in Ends) RoundLamp.Draw(Kit, $"Headlight_{letter}T", new(0, 3.22, way * (length / 2 - 0.62)), 0.12, way);
        if (Detail > 0) Kit.Box(Body, new(0, D.Height - 0.1, 0), 1.3, 0.22, length * 0.26, Material.Roof, 0.07);
        if (Fine) // slats, and a live rail along the roof on its insulators
        {
            foreach (double z in Spread(length * 0.12, -length * 0.12, 5)) Kit.Box(Body, new(0, D.Height + 0.02, z), 0.9, 0.04, 0.3, Material.Trim);
            Kit.Tube(Body, [new(0.55, D.Height + 0.16, length * 0.3), new(0.55, D.Height + 0.16, -length * 0.3)], 0.02, Material.Mechanical, 4);
            foreach (double z in Spread(length * 0.28, -length * 0.28, 5)) Kit.Tube(Body, [new(0.55, D.Height - 0.2, z), new(0.55, D.Height + 0.15, z)], [0.06, 0.035], Material.Paint2, 6);
        }
        foreach (var (way, letter) in Ends) Desk(sill + 0.045, half * 0.8, way * (length / 2 - 1.05), way, $"_{letter}");
        return Finish(5200, body.OpenEdges);
    }

    /// <summary>A cab between a long and a short hood, with a walkway all round.</summary>
    public Drawn Diesel()
    {
        const double y = 1.36, cab = 2.5, hood = 0.84;
        double half = D.Width / 2, length = D.Length, height = D.Height, middle = -length * 0.2, front = middle + cab / 2, back = middle - cab / 2, tall = height - 1.02, end = length / 2 - 0.75;
        Frame(y, D.Width, length, Material.Trim, 0.3);
        Kit.Slab(Body, (-half, half), (y - 0.01, y + 0.03), (-length / 2, length / 2), Material.Mechanical);
        foreach (int side in Workshop.BothSides) Kit.Slab(Body, (side * half, side * (half + 0.012)), (y - 0.3, y - 0.17), (-length / 2 + 0.02, length / 2 - 0.02), Material.Paint2);

        var wall = new EndWall { Cuts = [-1, -0.64, 0.64, 1], Windows = [[0], [2]] };
        var body = new BayBody(Kit, new()
        {
            Front = front, Profile = Section(half - 0.02, y + 0.03, y + 1.12, y + 1.98, y + 2.1, height), Windows = (2, 3), Nose = wall, Tail = wall, Doors = BayDoors.Hinged,
            Bays = [new(0.72, BayKind.Door), new(0.16), new(cab - 1.04, BayKind.Window), new(0.16)], Paint = (r, _) => r < 4 ? Material.Paint : Material.Roof, Lined = true, Frame = 0.08,
        });

        (double, double)[] Hood(double h) => [(hood, y + 0.03), (hood, Math.Min(y + 0.75, h - 0.7)), (hood, h - 0.62), (hood, h - 0.2), (hood * 0.86, h - 0.06), (hood * 0.5, h - 0.01), (0, h)];
        double longHood = end - front, shortHood = back + end;
        int n = Math.Max(3, (int)Maths.Round(longHood / 1.05));
        static bool IsVent(int bay) => bay == 0 || bay % 3 == 1;
        var round = new EndWall { Bow = 0.12, Cuts = [-1, -0.4, 0.4, 1], Rake = r => r > 3 ? (r - 3) * 0.05 : 0 };
        static Material HoodPaint(int row, BayKind _) => row < 5 ? Material.Paint : Material.Roof;
        var ahead = new BayBody(Kit, new()
        {
            Front = end, Profile = Hood(tall), Windows = (1, 3), Bays = [.. Enumerable.Range(0, n).Select(i => new Bay(longHood / n, IsVent(i) ? BayKind.Vent : BayKind.Wall))], Nose = round, Paint = HoodPaint, Frame = 0.1, Name = "_A",
        });
        var behind = new BayBody(Kit, new()
        {
            Front = back, Profile = Hood(tall - 0.25), Windows = (1, 3), Bays = [new(shortHood / 2), new(shortHood / 2, BayKind.Vent)], Tail = round, Paint = HoodPaint, Frame = 0.1, Name = "_B",
        });

        if (Fine) // the engine's doors
            for (int i = 0; i < n; i++)
                if (!IsVent(i))
                    foreach (int side in Workshop.BothSides)
                        foreach (double e in new[] { -0.25, 0.25 })
                        {
                            double z = end - (i + 0.5 + e) * (longHood / n);
                            Kit.Box(Body, new(side * (hood + 0.006), y + 0.86, z), 0.02, 1.0, longHood / n * 0.42, Material.Paint);
                            Kit.Box(Body, new(side * (hood + 0.022), y + 0.9, z + 0.12), 0.02, 0.14, 0.03, Material.Chrome);
                        }
        Kit.Tube(Body, [new(0, tall - 0.06, length * 0.2), new(0, tall + 0.2, length * 0.2)], [0.2, 0.17], Material.Trim, 12);
        Kit.Tube(Body, [new(0, tall - 0.05, length * 0.36), new(0, tall + 0.06, length * 0.36)], 0.5, Material.Trim, 16);
        if (Detail > 0) foreach (int side in Workshop.BothSides) Kit.Tube(Body, [new(side * 0.2, height - 0.02, middle + 0.5), new(side * 0.2, height + 0.05, middle + 0.75), new(side * 0.2, height + 0.05, middle + 1.15)], [0.03, 0.035, 0.08], Material.Chrome, 8); // horns
        foreach (int side in Workshop.BothSides) Railings(side, y, front, back);

        foreach (var (way, letter) in Ends)
        {
            Bogie(letter, way * length * 0.29, 2.3, closed: true);
            foreach (int side in Workshop.BothSides)
            {
                RoundLamp.Draw(Kit, $"Headlight_{letter}{Workshop.Letter(side)}", new(side * 0.45, (way > 0 ? tall : tall - 0.25) - 0.5, way * (length / 2 - 0.66)), 0.1, way);
                if (Detail > 0) TailLamp($"{letter}{Workshop.Letter(side)}", new(side * 1.05, y - 0.12, way * (length / 2 + 0.02)), 0.06, way);
            }
        }
        if (D.Under == "tanks")
        {
            string tank = Kit.AddNode(new("FuelTank", Body, new(0, 0.7, 0)) { Part = "fuel tank" });
            Kit.Box(tank, new(0, 0.7, 0), D.Width - 0.3, 0.72, length * 0.58 - 3.5, Material.Trim, 0.16);
            if (Fine) foreach (int side in Workshop.BothSides) Kit.Tube(Body, [new(side * (half - 0.2), 0.86, 0.3), new(side * (half - 0.02), 0.98, 0.3)], 0.05, Material.Mechanical, 8);
        }
        else Underfloor(1.06, D.Width, length * 0.58 - 3.4);
        Buffers(length / 2);
        Desk(y + 0.075, half * 0.75, front - 0.32, 1);
        return Finish(5200, body.OpenEdges + ahead.OpenEdges + behind.OpenEdges);
    }

    /// <summary>Railings along one side of the walkway, and the steps at its corners.</summary>
    private void Railings(int side, double y, double cabFront, double cabBack)
    {
        double half = D.Width / 2, end = D.Length / 2, x = side * (half - 0.05), high = y + 1.0;
        void Along(double from, double to, int posts) => Handrail(new(x, high, from), new(x, high, to), Spread(from, to, posts).Select(z => new Vec3(x, high, z)), y);
        Along(cabFront + 0.1, end - 0.1, 5);
        Along(cabBack - 0.1, -end + 0.1, 2);
        foreach (var (way, _) in Ends)
        {
            Vec3 corner = new(x, high, way * (end - 0.1)), gap = new(side * 0.42, high, way * (end - 0.1));
            Handrail(corner, gap, [gap, corner], y);
            if (Detail == 0) continue;
            foreach (double step in new[] { 0.42, 0.74, 1.04 }) Kit.Box(Body, new(side * (half - 0.14), step, way * (end - 0.36)), 0.24, 0.035, 0.5, Material.Mechanical);
            Kit.Box(Body, new(side * (half - 0.28), 0.8, way * (end - 0.36)), 0.04, 0.8, 0.52, Material.Trim);
        }
    }
}
