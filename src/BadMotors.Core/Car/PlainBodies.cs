namespace BadMotors.Core;

/// <summary>Truck bodies without machinery: drop sides, a steel box, canvas over hoops, a flat deck, a closed box and a tank.</summary>
internal static class PlainBodies
{
    /// <summary>Thickness of the sides.</summary>
    private const double Wall = 0.05;

    public static void Build(CarBuild car, BedPlace at)
    {
        var d = car.Design;
        bool sided = d.BedBetweenWheels;
        string bed = car.AddNode(new("Bed", "Body", new(0, at.Y, at.Middle)) { Part = "bed" });
        if (sided) car.AddNode(new("Trunk", "Body", new(0, at.Y, at.Back + Wall / 2)) { Hinge = new(Vec3.Right, -2.6), Part = "trunk" });
        car.Box(bed, new(0, at.Y - 0.03, at.Middle), at.Width, 0.09, at.Length, Material.Wood);
        foreach (int side in CarBuild.BothSides) car.Box(bed, new(side * (at.Width / 2 - 0.02), at.Y - 0.05, at.Middle), 0.06, 0.13, at.Length + 0.01, Material.Trim);

        if (d.Load == "box") ClosedBox(car, at);
        else if (d.Load == "tank") Tank(car, at);
        else if (sided) Sides(car, at, bed);
        else if (d.RoundWings) Rack(car, at, bed);
        else Headboard(car, at, bed);
        if (sided) Cargo.Load(car, d.Cargo, new(at.Width - (Wall * 2 + 0.02), at.Length - (Wall * 2 + 0.02), at.Y + 0.016, at.Middle, at.Sides), "Body");
        else if (d.Load == "flat") Cargo.Load(car, d.Cargo, new(at.Width - 0.02, at.Length - 0.14, at.Y + 0.016, at.Middle - 0.05), "Body");
    }

    /// <summary>A rack of steel bars behind an old cab, braced against the deck.</summary>
    private static void Rack(CarBuild car, BedPlace at, string bed)
    {
        double y = at.Y, top = Math.Min(car.Design.Height - 0.12, y + 1.05), half = Math.Min(at.Width / 2 - 0.1, 0.72), z = at.Front - 0.04;
        void Bar(Vec3 a, Vec3 b, double radius) => car.Tube(bed, [a, b], radius, Material.Trim, 4);
        foreach (int side in CarBuild.BothSides)
        {
            Bar(new(side * half, y, z), new(side * half, top, z), 0.028);
            Bar(new(side * half, top - 0.06, z), new(side * half, y + 0.02, z - 0.95), 0.032);
        }
        Bar(new(-half - 0.03, top, z), new(half + 0.03, top, z), 0.034);
        if (car.Detail.Parts == 0) return;
        foreach (double q in new[] { 0.35, 0.68 }) Bar(new(-half, Maths.Lerp(y, top, q), z), new(half, Maths.Lerp(y, top, q), z), 0.02);
    }

    private static void Headboard(CarBuild car, BedPlace at, string bed)
    {
        car.Box(bed, new(0, at.Y + 0.45, at.Front - 0.03), at.Width - 0.1, 0.9, 0.05, Material.Paint);
        if (car.Detail.Parts < 2) return;
        foreach (int side in CarBuild.BothSides)
            for (int i = 1; i < 5; i++) car.Box(bed, new(side * (at.Width / 2 + 0.012), at.Y - 0.04, Maths.Lerp(at.Front, at.Back, i / 5.0)), 0.03, 0.1, 0.1, Material.Mechanical); // rings for the ropes
    }

    // ---------------------------------------------------------------- sides

    /// <summary>Walls of planks or steel. The one at the back folds down.</summary>
    private static void Sides(CarBuild car, BedPlace at, string bed)
    {
        const string gate = "Trunk";
        var d = car.Design;
        var (w, y, h) = (at.Width, at.Y, at.Sides);
        bool fine = car.Detail.Parts > 1, steel = d.Load == "express";
        int boards = fine && !steel ? 3 : 1;
        double step = h / boards, high = step - (fine ? 0.012 : 0);
        for (int i = 0; i < boards; i++)
        {
            double middle = y + 0.015 + step * (i + 0.5);
            foreach (int side in CarBuild.BothSides) car.Box(bed, new(side * (w / 2 - Wall / 2), middle, at.Middle), Wall, high, at.Length - 0.02, Material.Paint);
            car.Box(bed, new(0, middle, at.Front - Wall / 2), w - Wall * 2, high, Wall, Material.Paint);
            car.Box(gate, new(0, middle, at.Back + Wall / 2), w - Wall * 2 - 0.02, high, Wall, Material.Paint);
        }
        if (fine)
        {
            int posts = Math.Max(3, (int)Maths.Round(at.Length / (steel ? 0.5 : 0.95)));
            foreach (int side in CarBuild.BothSides)
                for (int i = 0; i <= posts; i++)
                {
                    double z = Maths.Lerp(at.Front - 0.05, at.Back + 0.05, (double)i / posts);
                    if (steel) car.Box(bed, new(side * (w / 2 + 0.028), y + h - 0.1, z), 0.06, 0.2, 0.09, Material.Paint); // pockets for stakes
                    else car.Box(bed, new(side * (w / 2 + 0.012), y + h / 2 - 0.03, z), 0.035, h + 0.1, 0.06, Material.Trim);
                }
            if (steel) SteelTrim(car, at, bed, gate);
            else foreach (double x in new[] { -0.32, 0.32 }) car.Box(gate, new(x * w, y + h / 2, at.Back - 0.008), 0.05, h + 0.02, 0.025, Material.Trim);
        }
        if (d.Load == "canvas") Tent(car, at);
    }

    /// <summary>Rolled edges, a stamped frame on the gate, and steel strips along the planks of the floor.</summary>
    private static void SteelTrim(CarBuild car, BedPlace at, string bed, string gate)
    {
        var (w, y, h) = (at.Width, at.Y, at.Sides);
        foreach (int side in CarBuild.BothSides)
            car.Sweep(bed, [.. new[] { at.Front, at.Back }.Select(z => new Station(new(side * w / 2, y + h, z), new(side, 0, 0)))],
                [(-Wall, 0), (0.005, 0.004), (0.075, 0.03), (0.075, 0.046), (0.0, 0.024), (-Wall, 0.02)], Material.Paint, 0);
        car.Tube(gate, [new(-w / 2 + 0.06, y + h + 0.005, at.Back + Wall / 2), new(w / 2 - 0.06, y + h + 0.005, at.Back + Wall / 2)], 0.026, Material.Paint, 6);
        double wide = w - Wall * 2 - 0.16;
        foreach (double q in new[] { 0.12, 0.8 }) car.Box(gate, new(0, y + h * q, at.Back - 0.004), wide, 0.035, 0.022, Material.Paint, chamfer: 0.006);
        foreach (int x in new[] { -1, 0, 1 }) car.Box(gate, new(x * (wide / 2 - 0.0175), y + h * 0.46, at.Back - 0.004), 0.035, h * 0.68, 0.022, Material.Paint, chamfer: 0.006);
        if (car.Design.Cargo != "none") return;
        for (int i = 1; i < 6; i++) car.Box(bed, new(Maths.Lerp(-w / 2 + Wall, w / 2 - Wall, i / 6.0), y + 0.018, at.Middle), 0.028, 0.008, at.Length - Wall * 2, Material.Mechanical);
    }

    /// <summary>A tent over hoops, with an inside and an outside. Between the hoops it sags.</summary>
    private static void Tent(CarBuild car, BedPlace at)
    {
        var mesh = car.Mesh;
        double top = Math.Max(car.Design.Height + 0.22, at.Y + at.Sides + 1.0), foot = at.Y + at.Sides - 0.1, half = at.Width / 2 + 0.012;
        (double X, double Y)[] arch = [(half, foot), (half, Maths.Lerp(foot, top, 0.62)), (half * 0.9, Maths.Lerp(foot, top, 0.86)), (half * 0.55, top - 0.03), (0, top)];
        (double X, double Y)[] profile = [.. arch, .. arch[..^1].Reverse().Select(p => (-p.X, p.Y))];
        int n = car.Detail.Parts > 1 ? Math.Max(2, (int)Maths.Round(at.Length / 1.1)) * 2 : 1, last = profile.Length - 1;
        bool twoLayers = car.Detail.Parts > 0;
        string tent = car.AddNode(new("Canvas", "Body", new(0, at.Y, at.Middle)) { Part = "canvas" });

        int[][] Layer(double inset) => [.. Enumerable.Range(0, n + 1).Select(i => profile.Select((p, j) =>
        {
            double sag = i % 2 == 1 ? 0.022 : 0;
            bool free = j > 0 && j < last;
            return mesh.Loose(new(p.X * (1 - ((free ? sag : 0) + inset) / half), p.Y - (free ? sag + inset : 0), Maths.Lerp(at.Front + 0.02, at.Back, (double)i / n)));
        }).ToArray())];
        void Skin(int[][] rings, int way)
        {
            var made = new List<Face>();
            for (int i = 0; i < n; i++)
                for (int j = 0; j < last; j++)
                {
                    int[] q = [rings[i][j], rings[i + 1][j], rings[i + 1][j + 1], rings[i][j + 1]];
                    var centre = q.Aggregate(Vec3.Zero, (sum, v) => sum + mesh.Points[v]) * 0.25;
                    if (car.AddFacing(q, Material.Canvas, new Vec3(centre.X, centre.Y - Maths.Lerp(foot, top, 0.4), 0) * way) is { } f) made.Add(f);
                }
            mesh.Shade(made, 42);
            CarBuild.Claim(made, tent);
        }
        void Put(int[] corners, Vec3 outwards) { if (car.AddFacing(corners, Material.Canvas, outwards) is { } f) f.Part = tent; }

        int[][] outer = Layer(0), inner = Layer(0.02);
        foreach (int v in inner[0]) mesh.Points[v] -= Vec3.Ahead * 0.02;
        Skin(outer, 1);
        if (twoLayers) Skin(inner, -1);
        Put([.. outer[0]], Vec3.Ahead);
        if (!twoLayers) { Put([.. outer[n]], -Vec3.Ahead); return; }
        Put([.. inner[0]], -Vec3.Ahead);
        for (int j = 0; j < last; j++) Put([outer[n][j], outer[n][j + 1], inner[n][j + 1], inner[n][j]], -Vec3.Ahead); // the hem
        for (int i = 0; i < n; i++)
            foreach (int j in new[] { 0, last }) Put([outer[i][j], outer[i + 1][j], inner[i + 1][j], inner[i][j]], -Vec3.Up);
    }

    // ---------------------------------------------------------------- closed

    /// <summary>An ambulance's or a delivery truck's box: hollow, with two doors at the back.</summary>
    private static void ClosedBox(CarBuild car, BedPlace at)
    {
        const double wall = 0.045, round = 0.05;
        var d = car.Design;
        var (w, y) = (at.Width, at.Y);
        bool fine = car.Detail.Parts > 1;
        double top = d.LoadTop ?? Math.Max(d.Height + 0.35, y + 1.7), h = top - y, middle = y + h / 2;
        string box = car.AddNode(new("Box", "Body", new(0, y, at.Middle)) { Part = "box" });
        car.AddSpace(new(box, new(0, y, at.Middle), w - wall * 2, h - 0.06, at.Length - wall * 2));
        foreach (int side in CarBuild.BothSides) car.Box(box, new(side * (w / 2 - wall / 2), middle, at.Middle), wall, h - round, at.Length, Material.Paint);
        car.Box(box, new(0, middle, at.Front - wall / 2), w - wall * 2, h - round, wall, Material.Paint);
        car.Box(box, new(0, top - 0.03, at.Middle), w, 0.06, at.Length, Material.Paint, chamfer: 0.045);
        if (fine)
            foreach (int side in CarBuild.BothSides)
            {
                car.Box(box, new(side * (w / 2 + 0.004), y + 0.03, at.Middle), 0.02, 0.1, at.Length, Material.Trim);
                foreach (double z in new[] { at.Front - 0.03, at.Back + 0.03 }) car.Box(box, new(side * (w / 2), middle, z), 0.022, h - 0.08, 0.05, Material.Trim);
            }
        foreach (int side in CarBuild.BothSides)
        {
            double wide = w / 2 - wall - 0.006;
            string door = car.AddNode(new($"Door_B{CarBuild.Letter(side)}", "Body", new(side * (w / 2 - wall), y, at.Back + wall / 2)) { Hinge = new(Vec3.Up, -side * 1.9), Part = "door" });
            car.Box(door, new(side * (wide / 2 + 0.003), middle - 0.02, at.Back + wall / 2), wide, h - 0.1, wall, Material.Paint);
            if (fine)
            {
                car.Box(door, new(side * wide / 2, top - 0.42, at.Back - 0.004), wide * 0.6, 0.34, 0.012, Material.GlassDark);
                car.Box(door, new(side * 0.07, middle - 0.1, at.Back - 0.012), 0.03, h * 0.55, 0.025, Material.Chrome);
            }
            if (d.Purpose != "rescue") continue;
            car.Box(box, new(side * (w / 2 + 0.003), y + h * 0.42, at.Middle), 0.008, 0.16, at.Length - 0.1, Material.Paint2);
            car.Box(door, new(side * wide / 2, y + h * 0.42, at.Back - 0.002), wide - 0.02, 0.16, 0.008, Material.Paint2);
        }
    }

    /// <summary>An oval tank with filler caps and a walkway.</summary>
    private static void Tank(CarBuild car, BedPlace at)
    {
        const double halfHeight = 0.56;
        var mesh = car.Mesh;
        var (w, y, front, back) = (at.Width, at.Y, at.Front, at.Back);
        double half = w * 0.47, middle = y + halfHeight + 0.06;
        int n = car.Detail.Parts > 0 ? 16 : 8;
        string part = car.AddNode(new("Tank", "Body", new(0, y, at.Middle)) { Part = "tank" });
        car.AddSpace(new("Body", new(0, middle - halfHeight, at.Middle), half * 2, halfHeight * 2, at.Length - 0.12) { Kind = "tank", Exact = true, Open = false, Fill = 0.85 });
        int[] Ring(double z, double size) => [.. Enumerable.Range(0, n).Select(i =>
        {
            double a = (i + 0.5) / n * Math.PI * 2, c = Math.Cos(a), s = Math.Sin(a), e = Math.Pow(Math.Pow(Math.Abs(c), 2.6) + Math.Pow(Math.Abs(s), 2.6), -1 / 2.6); // between an ellipse and a box
            return mesh.Loose(new(c * e * half * size, middle + s * e * halfHeight * size, z));
        })];
        int[][] rings = [Ring(front - 0.04, 0.5), Ring(front - 0.09, 0.86), Ring(front - 0.17, 1), Ring(back + 0.17, 1), Ring(back + 0.09, 0.86), Ring(back + 0.04, 0.5)];
        var made = new List<Face>();
        void Put(int[] corners, Vec3 outwards) { if (car.AddFacing(corners, Material.Paint, outwards) is { } f) made.Add(f); }
        var centre = new Vec3(0, middle, at.Middle);
        for (int i = 0; i + 1 < rings.Length; i++)
            for (int j = 0; j < n; j++)
            {
                int[] q = [rings[i][j], rings[i + 1][j], rings[i + 1][(j + 1) % n], rings[i][(j + 1) % n]];
                Put(q, q.Aggregate(Vec3.Zero, (sum, v) => sum + mesh.Points[v]) * 0.25 - centre);
            }
        Put([.. rings[0]], Vec3.Ahead);
        Put([.. rings[^1].Reverse()], -Vec3.Ahead);
        mesh.Shade(made, 40);
        CarBuild.Claim(made, part);
        if (car.Detail.Parts < 2) return;
        foreach (double t in new[] { 0.25, 0.5, 0.75 })
        {
            double z = Maths.Lerp(front, back, t);
            car.Tube(part, [new(0, middle + halfHeight - 0.02, z), new(0, middle + halfHeight + 0.07, z)], 0.17, Material.Trim, 10);
        }
        foreach (int side in CarBuild.BothSides) car.Box(part, new(side * (w / 2 - 0.1), y + 0.05, at.Middle), 0.24, 0.03, at.Length * 0.96, Material.Trim);
        foreach (double t in new[] { 0.12, 0.88 }) car.Box(part, new(0, y + 0.08, Maths.Lerp(front, back, t)), w * 0.7, 0.16, 0.08, Material.Trim);
    }
}
