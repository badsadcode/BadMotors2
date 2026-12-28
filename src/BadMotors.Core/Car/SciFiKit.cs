namespace BadMotors.Core;

/// <summary>Half a section of a <see cref="SciFiKit.Skin"/>, from the middle of the belly (x = 0) up to the middle of the roof (x = 0).</summary>
/// <param name="Z">Where it is. Its points may lie a little ahead of that or behind it.</param>
internal sealed record HalfSection(double Z, Vec3[] Points)
{
    public HalfSection(double z, params (double X, double Y)[] points) : this(z, [.. points.Select(p => new Vec3(p.X, p.Y, z))]) { }
}

/// <summary>Things that don't exist yet. Nobody's in particular. y = 0 is the ground they rest on.</summary>
internal abstract class SciFiKit(BodyKit kit) : MachineKit(kit)
{
    /// <summary>
    /// Pulls one skin over half sections from nose to tail. The hard edges are where the sections have corners.
    /// A list of sections that runs back into itself makes a hollow body with a wall.
    /// </summary>
    /// <param name="material">The material of a strip and a row; null leaves a hole.</param>
    protected void Skin(string part, HalfSection[] sections, Func<int, int, Material?> material, Material? front = Material.Paint, Material? back = Material.Paint, double crease = 24)
    {
        var mesh = Kit.Car.Mesh;
        int n = sections[0].Points.Length;
        (int[] Left, int[] Right)[] rings = [.. sections.Select(s =>
        {
            int[] left = [.. s.Points.Select(mesh.Loose)];
            return (left, s.Points.Select((p, j) => p.X < 1e-6 ? left[j] : mesh.Loose(p.OnSide(-1))).ToArray());
        })];
        var faces = new List<Face>();
        void Put(int[] corners, Material m)
        {
            if (mesh.Add(corners, m, FaceTag.Plain) is { } f) faces.Add(f);
        }
        for (int i = 0; i + 1 < sections.Length; i++)
            for (int j = 0; j + 1 < n; j++)
            {
                if (material(i, j) is not { } m) continue;
                int[] a = rings[i].Left, b = rings[i + 1].Left, c = rings[i].Right, d = rings[i + 1].Right;
                Put([a[j], a[j + 1], b[j + 1], b[j]], m);
                Put([d[j], d[j + 1], c[j + 1], c[j]], m);
            }
        bool isInsideOut = LooksInwards(sections, faces);

        int[] Ring(int i) => [.. rings[i].Left, .. rings[i].Right[1..^1].Reverse()];
        if (front is { } nose) Put([.. Ring(0).Reverse()], nose);
        if (back is { } tail) Put(Ring(sections.Length - 1), tail);
        if (isInsideOut) faces.ForEach(f => f.Flip());
        mesh.Shade(faces, crease);
        Kit.Claim(faces, part);
    }

    /// <summary>Tells by the first strip whether the faces have to be turned round.</summary>
    private bool LooksInwards(HalfSection[] sections, List<Face> faces)
    {
        var mesh = Kit.Car.Mesh;
        double first = sections[0].Z, strip = Math.Abs(sections[1].Z - first), middle = sections[0].Points.Sum(p => p.Y) * (1.0 / sections[0].Points.Length), sum = 0;
        foreach (var f in faces)
        {
            var c = f.Corners.Aggregate(Vec3.Zero, (q, v) => q + mesh.Points[v]) * (1.0 / f.Corners.Length);
            if (strip != 0 && Math.Abs(c.Z - first) <= strip + 0.5) sum += Vec3.Dot(mesh.AreaNormal(f), new(c.X, c.Y - middle, 0));
        }
        return sum < 0;
    }

    protected void Prism(string part, Vec3[] a, Vec3[] b, Material material) => Kit.Claim(Kit.Car.Mesh.Prism(a, b, material), part);

    /// <summary>The same tube on both sides.</summary>
    protected void BothTubes(string part, IEnumerable<Vec3> points, double radius, Material material, int segments = 5)
    {
        foreach (int side in CarBuild.BothSides) Kit.Tube(part, [.. points.Select(p => p.OnSide(side))], radius, material, segments);
    }

    /// <summary>A two-piece arm or leg: how far each piece leans from straight up, and where the joint between them is.</summary>
    protected readonly record struct Limb(double Upper, double Lower, Side Knee);

    // ---------------------------------------------------------------- gait

    /// <summary>Keys to a stride, and the beats it takes.</summary>
    protected const int Keys = 24, Beats = 3;
    /// <summary>The share of a stride that a foot is on the ground.</summary>
    protected const double OnGround = 0.62;

    /// <summary>Where a foot is at t, from 0 to 1 of a stride: how far ahead, from -1 to 1, and how high, from 0 to 1.</summary>
    protected static (double Ahead, double High) Foot(double t)
    {
        t = (t % 1 + 1) % 1;
        if (t < OnGround) return (1 - 2 * t / OnGround, 0);
        double q = (t - OnGround) / (1 - OnGround), soft = q * q * (3 - 2 * q);
        return (-1 + 2 * soft, Math.Sin(q * Math.PI));
    }

    protected static Stride MakeStride(Func<double, double> at) => new(Beats, [.. Enumerable.Range(0, Keys).Select(i => Maths.Fixed(at((double)i / Keys), 4) + 0.0)]);

    /// <summary>A joint that leaves room for the stride.</summary>
    protected static Joint Range(Stride stride, Vec3 axis, double more = 0.1) => new(axis, Maths.Fixed(Math.Min(0, stride.Keys.Min()) - more, 3), Maths.Fixed(Math.Max(0, stride.Keys.Max()) + more, 3));

    /// <summary>The short way round: a leg hangs straight down, right where angles jump from half a turn to minus half a turn.</summary>
    protected static double Short(double angle) => angle - Maths.Round(angle / Math.PI / 2) * Math.PI * 2;

    /// <summary>The angles that bring the end of a limb from its hub to a target.</summary>
    /// <param name="a">Length of the upper piece, `b` that of the lower one.</param>
    /// <param name="bend">1 or -1: the side the joint points to.</param>
    protected static Limb Reach(Side hub, Side target, double a, double b, int bend)
    {
        double z = target.Z - hub.Z, y = target.Y - hub.Y, d = Maths.Clamp(Maths.Hypot(z, y), Math.Abs(a - b) + 0.01, a + b - 0.01);
        double upper = Math.Atan2(z, y) + bend * Math.Acos(Maths.Clamp((a * a + d * d - b * b) / (2 * a * d), -1, 1));
        Side knee = new(hub.Z + Math.Sin(upper) * a, hub.Y + Math.Cos(upper) * a);
        return new(upper, Math.Atan2(target.Z - knee.Z, target.Y - knee.Y), knee);
    }
}
