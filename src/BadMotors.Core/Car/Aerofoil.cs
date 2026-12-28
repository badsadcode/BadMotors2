namespace BadMotors.Core;

/// <summary>One section of a wing, a fin or a blade.</summary>
/// <param name="At">How far along the wing it is, from 0 to 1.</param>
/// <param name="Edge">Its leading edge.</param>
/// <param name="Chord">From the leading to the trailing edge.</param>
/// <param name="Up">The way its upper side looks.</param>
/// <param name="Thick">Thickness, as a share of the chord.</param>
/// <param name="Camber">How much it bulges upwards.</param>
internal readonly record struct WingSection(double At, Vec3 Edge, Vec3 Chord, Vec3 Up, double Thick, double Camber = 0.02)
{
    public WingSection(Vec3 edge, Vec3 chord, Vec3 up, double thick, double camber = 0.02) : this(0, edge, chord, up, thick, camber) { }

    public static WingSection Mix(WingSection a, WingSection b, double t, double at) =>
        new(at, Vec3.Mix(a.Edge, b.Edge, t), Vec3.Mix(a.Chord, b.Chord, t), Vec3.Mix(a.Up, b.Up, t).Unit(), Maths.Lerp(a.Thick, b.Thick, t), Maths.Lerp(a.Camber, b.Camber, t));
}

/// <summary>A piece along the trailing edge that moves: a flap, an aileron, a rudder.</summary>
/// <param name="Span">Where it begins and ends along the wing.</param>
/// <param name="Limit">How far it turns each way.</param>
internal sealed record ControlSurface(string Name, (double From, double To) Span, (double Min, double Max) Limit, double[] Cycle)
{
    /// <summary>Its own colour, or null for the one of the wing.</summary>
    public Material? Colour { get; init; }
    /// <summary>For the right wing: it's drawn from the root to the left there, so its axis has to be turned round.</summary>
    public bool Mirrored { get; init; }
}

/// <summary>Wings, fins and blades: closed solids with the section of an aeroplane's wing.</summary>
internal static class Aerofoil
{
    /// <summary>What lies flat like a wing is painted from above, on both of its sides.</summary>
    public static readonly FaceTag FromAbove = new(Chart: Chart.Top);

    /// <summary>Places along the chord, for the three levels of detail.</summary>
    private static readonly double[][] Stops = [[0, 0.08, 0.35, 1], [0, 0.025, 0.1, 0.3, 0.62, 1], [0, 0.012, 0.05, 0.13, 0.28, 0.5, 0.74, 1]];

    /// <summary>Half the thickness at a place along the chord, for a section as thick as its chord.</summary>
    private static double Thickness(double u) => 5 * (0.2969 * Math.Sqrt(u) - 0.126 * u - 0.3516 * u * u + 0.2843 * Math.Pow(u, 3) - 0.0986 * Math.Pow(u, 4));

    /// <summary>A closed solid through two or more sections.</summary>
    /// <param name="stretch">Only this part of the chord: a wing up to its flap, or just the flap.</param>
    public static void Draw(BodyKit kit, string part, IReadOnlyList<WingSection> sections, (double From, double To) stretch, Material material, FaceTag? tag = null, double crease = 32)
    {
        var mesh = kit.Car.Mesh;
        var (from, to) = stretch;
        double[] stops = [from, .. Stops[kit.Car.Detail.Parts].Where(u => u > from + 0.03 && u < to - 0.03), to];
        int[][] rings = [.. sections.Select(s =>
        {
            double length = s.Chord.Length;
            Vec3 At(double u, int side) => s.Edge + (s.Chord * u + s.Up * (length * (s.Camber * 4 * u * (1 - u) + side * (Thickness(u) * s.Thick + (u >= 1 ? 0.003 : 0)))));
            return new[] { stops.Select(u => At(u, 1)), stops.Skip(from != 0 ? 0 : 1).Reverse().Select(u => At(u, -1)) }.SelectMany(p => p).Select(mesh.Loose).ToArray();
        })];
        int n = rings[0].Length;
        Vec3[] middles = [.. rings.Select(r => r.Aggregate(Vec3.Zero, (sum, v) => sum + mesh.Points[v]) * (1.0 / n))];

        var made = new List<Face>();
        void Put(int[] corners, Vec3 outwards) { if (kit.Car.AddFacing(corners, material, outwards, tag) is { } f) made.Add(f); }
        for (int i = 0; i + 1 < rings.Length; i++)
            for (int q = 0; q < n; q++)
            {
                int next = (q + 1) % n;
                int[] corners = [rings[i][q], rings[i][next], rings[i + 1][next], rings[i + 1][q]];
                var centre = corners.Aggregate(Vec3.Zero, (sum, v) => sum + mesh.Points[v]) * 0.25;
                Put(corners, centre - (middles[i] + middles[i + 1]) * 0.5);
            }
        Put([.. rings[0]], middles[0] - middles[1]);
        Put([.. rings[^1]], middles[^1] - middles[^2]);
        mesh.Shade(made, crease);
        kit.Claim(made, part);
    }

    /// <summary>The section at a place between those of a list.</summary>
    public static WingSection Along(IReadOnlyList<WingSection> list, double at)
    {
        int i = 0;
        while (i < list.Count - 2 && at > list[i + 1].At) i++;
        return WingSection.Mix(list[i], list[i + 1], (at - list[i].At) / (list[i + 1].At - list[i].At), at);
    }

    /// <summary>A moving piece, hung on the line where the wing in front of it ends.</summary>
    /// <param name="hinge">Where that is along the chord.</param>
    public static void Draw(BodyKit kit, string parent, IReadOnlyList<WingSection> list, double hinge, ControlSurface surface, Material material, FaceTag? tag = null)
    {
        var (from, to) = surface.Span;
        WingSection a = Along(list, from), b = Along(list, to);
        static Vec3 OnHinge(WingSection s, double u) => s.Edge + s.Chord * u + s.Up * (0.02 * s.Chord.Length * (s.Camber != 0 ? 1 : 0));
        Vec3 start = OnHinge(a, hinge), axis = (OnHinge(b, hinge) - start).Unit() * (surface.Mirrored ? -1 : 1);
        string part = kit.AddNode(new(surface.Name, parent, start)
        {
            Part = "flap", Cycle = surface.Cycle,
            Joint = new(new(Maths.Fixed(axis.X, 4), Maths.Fixed(axis.Y, 4), Maths.Fixed(axis.Z, 4)), surface.Limit.Min, surface.Limit.Max),
        });
        Draw(kit, part, [a, .. list.Where(s => s.At > from + 0.01 && s.At < to - 0.01), b], (hinge + 0.006, 1), surface.Colour ?? material, tag);
    }

    /// <summary>A wing or a fin with moving pieces along its trailing edge, given in order from the root.</summary>
    public static void Draw(BodyKit kit, string part, IReadOnlyList<WingSection> list, double hinge, IReadOnlyList<ControlSurface> surfaces, Material material, FaceTag? tag = null)
    {
        WingSection[] Strip(double a, double b) => [Along(list, a), .. list.Where(s => s.At > a + 0.004 && s.At < b - 0.004), Along(list, b)];
        Draw(kit, part, list, (0, hinge), material, tag);
        double at = 0;
        foreach (var surface in surfaces)
        {
            var (from, to) = surface.Span;
            if (from - at > 0.012) Draw(kit, part, Strip(at, from - 0.003), (hinge, 1), material, tag);
            Draw(kit, part, list, hinge, surface, material, tag);
            at = to + 0.003;
        }
        if (1 - at > 0.012) Draw(kit, part, Strip(at, 1), (hinge, 1), material, tag);
    }
}
