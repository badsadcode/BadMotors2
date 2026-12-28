namespace BadMotors.Core;

/// <summary>One station of a sweep: a point on the path, the direction that counts as "out" there, and the size of the profile.</summary>
public readonly record struct Station(Vec3 Point, Vec3 Out, double Scale = 1);

/// <summary>Separate solids for everything that's bolted on.</summary>
public sealed partial class Mesh
{
    /// <summary>A closed and more or less convex solid from polygons. They're all turned to face away from the middle.</summary>
    public List<Face> Solid(IReadOnlyList<Vec3[]> polygons, Material material, double smoothDegrees = 0)
    {
        int count = polygons.Sum(p => p.Length);
        var centre = Sum(polygons.SelectMany(p => p)) * (1.0 / count);
        var known = new Dictionary<(double, double, double), int>();
        var made = new List<Face>();
        foreach (var polygon in polygons)
        {
            if (Add([.. polygon.Select(Id)], material, FaceTag.Plain) is not { } f) continue;
            var middle = Sum(polygon) * (1.0 / polygon.Length);
            if (Vec3.Dot(AreaNormal(f), middle - centre) < 0) f.Flip();
            made.Add(f);
        }
        if (smoothDegrees != 0) Shade(made, smoothDegrees);
        return made;

        int Id(Vec3 p)
        {
            var key = (Maths.Round(p.X * 1e5), Maths.Round(p.Y * 1e5), Maths.Round(p.Z * 1e5));
            if (!known.TryGetValue(key, out int id)) known[key] = id = Loose(p);
            return id;
        }
    }

    private static Vec3 Sum(IEnumerable<Vec3> points) => points.Aggregate(Vec3.Zero, (a, b) => a + b);

    /// <summary>A box. `chamfer` cuts the four corners seen from the front, `taper` makes the front smaller than the back.</summary>
    public List<Face> Box(Vec3 centre, double width, double height, double depth, Material material, double chamfer = 0, double taper = 1, Frame? frame = null)
    {
        double w = width / 2, h = height / 2, d = depth / 2;
        double c = Math.Min(chamfer, Math.Min(w * 0.9, h * 0.9));
        (double X, double Y)[] outline = c != 0
            ? [(-w + c, -h), (w - c, -h), (w, -h + c), (w, h - c), (w - c, h), (-w + c, h), (-w, h - c), (-w, -h + c)]
            : [(-w, -h), (w, -h), (w, h), (-w, h)];
        var turned = frame ?? Frame.Straight;
        return Prism([.. outline.Select(p => centre + turned.At(p.X, p.Y, -d))], [.. outline.Select(p => centre + turned.At(p.X * taper, p.Y * taper, d))], material);
    }

    /// <summary>The solid between two polygons with the same number of corners.</summary>
    public List<Face> Prism(Vec3[] back, Vec3[] front, Material material) => Solid([back, front, .. Walls(back, front)], material);

    /// <summary>The quads that join two polygons corner by corner.</summary>
    public static IEnumerable<Vec3[]> Walls(Vec3[] a, Vec3[] b) => Enumerable.Range(0, a.Length).Select(i =>
    {
        int j = (i + 1) % a.Length;
        return new[] { a[i], a[j], b[j], b[i] };
    });

    /// <summary>Pulls a closed profile of (out, up) points along a path.</summary>
    public List<Face> Sweep(IReadOnlyList<Station> path, IReadOnlyList<(double Out, double Up)> profile, Material material, double smoothDegrees = 35, bool caps = true)
    {
        int n = profile.Count;
        var rings = path.Select(s => profile.Select(q => Loose(s.Point + (s.Out * (q.Out * s.Scale) + new Vec3(0, q.Up * s.Scale, 0)))).ToArray()).ToArray();
        var made = new List<Face>();
        void Put(int[] corners) { if (Add(corners, material, FaceTag.Plain) is { } f) made.Add(f); }
        for (int i = 0; i + 1 < rings.Length; i++)
            for (int k = 0; k < n; k++)
            {
                int m = (k + 1) % n;
                Put([rings[i][k], rings[i + 1][k], rings[i + 1][m], rings[i][m]]);
            }
        if (caps)
        {
            Put([.. rings[0]]);
            Put([.. rings[^1].Reverse()]);
        }

        // The first face has to look away from the middle of the first stretch; if it doesn't, they're all inside out.
        var first = made[0];
        double midOut = 0, midUp = 0;
        foreach (var (o, u) in profile) { midOut += o / n; midUp += u / n; }
        var centre = (path[0].Point + path[1].Point) * 0.5 + (path[0].Out * midOut + new Vec3(0, midUp, 0));
        var middle = Sum(first.Corners.Select(v => Points[v])) * (1.0 / first.Corners.Length);
        if (Vec3.Dot(AreaNormal(first), middle - centre) < 0) made.ForEach(f => f.Flip());
        if (smoothDegrees != 0) Shade(made, smoothDegrees);
        return made;
    }

    /// <summary>A turned shape round a line along X through `centre`. The profile is a list of (x, radius), outer side first; the material may differ per ring.</summary>
    public List<Face> Lathe(Vec3 centre, IReadOnlyList<(double X, double Radius)> profile, int segments, Func<int, Material> material, double smoothDegrees)
    {
        var rings = profile.Select(p => Enumerable.Range(0, p.Radius < 1e-6 ? 1 : segments).Select(i =>
        {
            double a = (double)i / segments * Math.PI * 2;
            return Loose(new(centre.X + p.X, centre.Y + Math.Cos(a) * p.Radius, centre.Z + Math.Sin(a) * p.Radius));
        }).ToArray()).ToArray();
        var made = new List<Face>();
        for (int k = 0; k + 1 < rings.Length; k++)
            for (int i = 0; i < segments; i++)
            {
                int[] a = rings[k], b = rings[k + 1];
                if (Add([a[i % a.Length], a[(i + 1) % a.Length], b[(i + 1) % b.Length], b[i % b.Length]], material(k), FaceTag.Plain) is { } f) made.Add(f);
            }
        if (smoothDegrees != 0) Shade(made, smoothDegrees);
        return made;
    }

    /// <summary>A round tube through a row of points, with a radius for each of them.</summary>
    public List<Face> Tube(IReadOnlyList<Vec3> points, IReadOnlyList<double> radii, Material material, int segments = 6, bool caps = true)
    {
        var rings = new List<int[]>();
        Vec3? side = null;
        for (int i = 0; i < points.Count; i++)
        {
            var along = (points[Math.Min(i + 1, points.Count - 1)] - points[Math.Max(i - 1, 0)]).Unit();
            var across = side is { } s ? s - along * Vec3.Dot(s, along) : Vec3.Cross(along, Math.Abs(along.Y) > 0.8 ? Vec3.Right : Vec3.Up);
            var x = across.Unit();
            side = x;
            var up = Vec3.Cross(along, x);
            double r = radii[i];
            var centre = points[i];
            rings.Add([.. Enumerable.Range(0, segments).Select(k =>
            {
                double a = (k + 0.5) / segments * Math.PI * 2;
                return Loose(centre + (x * (Math.Cos(a) * r) + up * (Math.Sin(a) * r)));
            })]);
        }

        var made = new List<Face>();
        double outward = 0; // judged over all faces, because a single one may be a sliver
        for (int i = 0; i + 1 < rings.Count; i++)
            for (int k = 0; k < segments; k++)
            {
                int j = (k + 1) % segments;
                if (Add([rings[i][j], rings[i][k], rings[i + 1][k], rings[i + 1][j]], material, FaceTag.Plain) is not { } f) continue;
                made.Add(f);
                outward += Vec3.Dot(AreaNormal(f), Points[f.Corners[0]] - points[i]);
            }
        if (outward < 0) made.ForEach(f => f.Flip());
        if (caps)
            foreach (var (ring, direction) in new[] { (rings[0], points[0] - points[1]), (rings[^1], points[^1] - points[^2]) })
            {
                if (Add([.. ring], material, FaceTag.Plain) is not { } f) continue;
                if (Vec3.Dot(AreaNormal(f), direction) < 0) f.Flip();
                made.Add(f);
            }
        Shade(made, 65);
        return made;
    }
}
