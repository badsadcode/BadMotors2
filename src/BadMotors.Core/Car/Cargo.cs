namespace BadMotors.Core;

/// <summary>The inside of a bed or box that's going to be loaded: width, length, height of the floor, its middle as Z, and the height of the sides (0 for none).</summary>
internal readonly record struct CargoFloor(double Width, double Length, double Y, double Middle, double Sides = 0);

/// <summary>What trucks carry.</summary>
internal static class Cargo
{
    /// <summary>A number from 0 to 1 that looks random but is always the same for the same place.</summary>
    private static double Noise(int i, int j)
    {
        double s = Math.Sin(i * 127.1 + j * 311.7) * 43758.5453;
        return s - Math.Floor(s);
    }

    /// <param name="room">False for fuel, which leaves no room for anything else.</param>
    public static void Load(Workshop car, string kind, CargoFloor at, string parent, bool room = true)
    {
        if (at.Width < 0.2 || at.Length < 0.3) return;
        if (room) car.AddSpace(new(parent, new(0, at.Y, at.Middle), at.Width, Math.Max(at.Sides, Math.Min(4 - at.Y, at.Width * 1.1)), at.Length)); // stacked no higher than it's wide
        if (kind == "none") return;
        string part = car.AddNode(new("Cargo", parent, new(0, at.Y, at.Middle)) { Part = "cargo" });
        switch (kind)
        {
            case "gravel": Heap(car, part, Material.Gravel, at); break;
            case "sand": Heap(car, part, Material.Sand, at); break;
            case "coal": Heap(car, part, Material.Coal, at); break;
            case "logs": Logs(car, part, at); break;
            case "crates": Crates(car, part, at); break;
            case "barrels": Barrels(car, part, at); break;
            case "hay": Hay(car, part, at); break;
            case "container":
                bool two = at.Length > 13;
                int n = two ? 2 : 1;
                double length = Math.Min(at.Length / n - 0.1, two ? 6.06 : 12.19), width = Math.Min(2.44, at.Width), height = Math.Min(2.59, width * 1.06);
                for (int i = 0; i < n; i++)
                    new Container(car, parent, two ? $"Container_{i + 1}" : "Container", at.Middle + (i - (n - 1) / 2.0) * (length + 0.16), at.Y + 0.01, width, height, length).Build();
                break;
        }
    }

    /// <summary>A heap of something loose without a space for cargo, for a hold with several.</summary>
    /// <param name="rise">How high it's heaped.</param>
    public static void Pour(BodyKit kit, string kind, CargoFloor at, double rise)
    {
        if (at.Width < 0.2 || at.Length < 0.3) return;
        string part = kit.AddNode(new("Cargo", "Body", new(0, at.Y, at.Middle)) { Part = "cargo" });
        Heap(kit.Car, part, kind switch { "gravel" => Material.Gravel, "sand" => Material.Sand, _ => Material.Coal }, at, rise);
    }

    /// <summary>One welded surface, down to the walls all round.</summary>
    private static void Heap(Workshop car, string part, Material material, CargoFloor at, double? peak = null)
    {
        var (w, length, y, middle, sides) = at;
        var mesh = car.Mesh;
        bool sand = material == Material.Sand;
        int across = car.Detail.Parts > 0 ? 6 : 3, along = Math.Max(3, (int)Maths.Round(length / w * across * 0.8));
        double foot = y + Math.Max(0.03, sides * 0.62), rise = peak ?? Math.Min(0.42, w * 0.2), rough = sand ? 0.02 : 0.07 * Math.Min(1, w);
        int[][] grid = [.. Enumerable.Range(0, along + 1).Select(i => Enumerable.Range(0, across + 1).Select(j =>
        {
            double u = (double)j / across * 2 - 1, v = (double)i / along * 2 - 1;
            bool edge = Math.Abs(u) == 1 || Math.Abs(v) == 1;
            double hump = Math.Sqrt(Math.Max(0, 1 - u * u)) * (1 - Math.Pow(v, 6)) * (0.88 + 0.12 * Math.Cos(v * 7));
            return mesh.Loose(new(u * w / 2, edge ? foot : foot + rise * hump + (Noise(i, j) - 0.5) * rough, middle + v * length / 2));
        }).ToArray())];
        var made = new List<Face>();
        for (int i = 0; i < along; i++)
            for (int j = 0; j < across; j++)
                if (car.AddFacing([grid[i][j], grid[i + 1][j], grid[i + 1][j + 1], grid[i][j + 1]], material, Vec3.Up) is { } f) made.Add(f);
        if (sides == 0) car.Box(part, new(0, (y + foot) / 2, middle), w, foot - y, length, material);
        mesh.Shade(made, sand ? 60 : 24);
        Workshop.Claim(made, part);
    }

    private static void Logs(Workshop car, string part, CargoFloor at)
    {
        var (w, length, y, middle, _) = at;
        double r = Math.Min(0.17, w * 0.11);
        int n = Math.Max(2, (int)Math.Floor(w / (r * 2.06))), rows = Math.Min(n, w > 1.2 ? 4 : 3), segments = car.Detail.Parts > 1 ? 9 : 5;
        for (int row = 0; row < rows; row++)
            for (int i = 0; i < n - row; i++)
            {
                double x = (i - (n - row - 1) / 2.0) * r * 2.04, height = y + r + row * r * 1.76, t = Noise(row, i), half = length * (0.93 + t * 0.06) / 2, off = (t - 0.5) * 0.04 * length, radius = r * (0.9 + t * 0.09);
                var log = car.Mesh.Tube([new(x, height, middle + off * 0.5 - half), new(x, height, middle + off * 0.5 + half)], [radius, radius], Material.Wood, segments);
                Workshop.Claim(log, part);
                Workshop.Paint(log[^2..], Material.WoodPale); // the sawn ends
            }
    }

    private static void Crates(Workshop car, string part, CargoFloor at)
    {
        var (w, length, y, middle, _) = at;
        int n = Math.Max(1, (int)Maths.Round(length / 1.05));
        bool two = w > 1.1;
        double size = Math.Min(Math.Min(two ? w / 2 - 0.04 : w - 0.05, length / n - 0.05), 0.95);
        for (int i = 0; i < n; i++)
            foreach (int side in two ? Workshop.BothSides : [0])
            {
                double t = Noise(i, side + 2);
                if (n > 1 && t < 0.14) continue; // a gap where one was taken off
                int high = t > 0.7 && car.Detail.Parts > 0 ? 2 : 1;
                double x = side * (size / 2 + 0.02), z = middle + ((i + 0.5) / n - 0.5) * length, lower = size * (0.96 - t * 0.1);
                for (int q = 0; q < high; q++)
                {
                    double edge = q > 0 ? size * 0.8 : lower, h = edge * 0.74, foot = y + (q > 0 ? lower * 0.74 : 0) + 0.005;
                    car.Box(part, new(x, foot + h / 2, z), edge, h, edge, Material.WoodPale);
                    if (car.Detail.Parts < 2) continue;
                    foreach (var (dx, dz) in new[] { (1, 1), (1, -1), (-1, 1), (-1, -1) }) car.Box(part, new(x + dx * edge / 2, foot + h / 2, z + dz * edge / 2), 0.05, h + 0.012, 0.05, Material.Wood);
                }
            }
    }

    private static readonly (double Up, double Wide)[] RibbedBarrel = [(0, 0.97), (0.31, 0.97), (0.33, 1), (0.35, 0.97), (0.65, 0.97), (0.67, 1), (0.69, 0.97), (1, 0.97)], PlainBarrel = [(0, 1), (1, 1)];

    private static void Barrels(Workshop car, string part, CargoFloor at)
    {
        var (w, length, y, middle, _) = at;
        double r = Math.Min(0.29, w / 2 - 0.02), height = r * 3;
        int across = Math.Max(1, (int)Math.Floor((w + 0.02) / (r * 2.08))), along = Math.Max(1, (int)Math.Floor(length / (r * 2.12))), all = across * along;
        int segments = car.ByDetail(5, 6, all > 16 ? 8 : 12);
        var profile = car.Detail.Parts > 1 && all <= 16 ? RibbedBarrel : PlainBarrel;
        for (int i = 0; i < along; i++)
            for (int j = 0; j < across; j++)
            {
                if (all > 3 && Noise(i, j) < 0.12) continue;
                double x = (j - (across - 1) / 2.0) * r * 2.08, z = middle + (i - (along - 1) / 2.0) * r * 2.12;
                car.Tube(part, [.. profile.Select(p => new Vec3(x, y + 0.004 + p.Up * height, z))], [.. profile.Select(p => p.Wide * r)], Noise(j, i) > 0.5 ? Material.Cargo : Material.Mechanical, segments);
            }
    }

    private static void Hay(Workshop car, string part, CargoFloor at)
    {
        var (w, length, y, middle, _) = at;
        const double height = 0.37;
        double bale = Math.Min(0.92, w * 0.62);
        int along = Math.Max(1, (int)Math.Floor(length / 0.46)), layers = w > 1.1 ? 3 : 2;
        for (int layer = 0; layer < layers; layer++)
        {
            int rows = along - (layer > 1 ? 2 : 0);
            double width = w - layer * 0.12;
            int n = Math.Max(1, (int)Maths.Round(width / bale));
            for (int i = 0; i < rows; i++)
                for (int j = 0; j < n; j++)
                {
                    double z = middle + (i - (rows - 1) / 2.0) * (length / along) + (Noise(i * 3 + layer, j) - 0.5) * 0.03;
                    car.Box(part, new(-width / 2 + width / n * (j + 0.5), y + 0.005 + height * (layer + 0.5), z), width / n - 0.02, height - 0.012, length / along - 0.02, Material.Hay, chamfer: car.Detail.Parts > 1 ? 0.03 : 0);
                }
        }
    }
}
