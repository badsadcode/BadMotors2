namespace BadMotors.Core;

/// <summary>Half a cross-section at `Z`, from the middle of the belly up to the middle of the roof. `Lean` moves a point along the vehicle.</summary>
internal readonly record struct Section(double Z, (double X, double Y, double Lean)[] Points)
{
    public Section(double z, (double X, double Y)[] points) : this(z, [.. points.Select(p => (p.X, p.Y, 0.0))]) { }
}

/// <summary>One skin pulled over half sections from nose to tail and mirrored. Hard edges are where the sections have corners.</summary>
internal static class HalfSkin
{
    /// <param name="material">From strip, row and side to a material. Null leaves a hole.</param>
    /// <param name="ends">What closes the first and the last section. Null leaves that end open.</param>
    /// <returns>The points of every section, first those on the left and then those on the right.</returns>
    public static Vec3[][][] Pull(BodyKit kit, string part, IReadOnlyList<Section> sections, Func<int, int, int, Material?> material, double crease = 24, (Material? First, Material? Last)? ends = null)
    {
        var mesh = kit.Car.Mesh;
        int n = sections[0].Points.Length;
        int[][][] rings = [.. sections.Select(s =>
        {
            int[] left = [.. s.Points.Select(p => mesh.Loose(new(p.X, p.Y, s.Z + p.Lean)))];
            int[] right = [.. s.Points.Select((p, j) => p.X < 1e-6 ? left[j] : mesh.Loose(new(-p.X, p.Y, s.Z + p.Lean)))];
            return new[] { left, right };
        })];

        var made = new List<Face>();
        for (int i = 0; i + 1 < sections.Count; i++)
            for (int j = 0; j + 1 < n; j++)
                foreach (int s in new[] { 0, 1 })
                {
                    if (material(i, j, s == 0 ? 1 : -1) is not { } m) continue;
                    int[] corners = [rings[i][s][j], rings[i][s][j + 1], rings[i + 1][s][j + 1], rings[i + 1][s][j]];
                    if (s == 1) Array.Reverse(corners);
                    if (mesh.Add(corners, m, FaceTag.Plain) is { } f) made.Add(f);
                }

        bool turned = LooksInwards(mesh, made, sections);
        int[] End(int i) => [.. rings[i][0], .. rings[i][1][1..^1].Reverse()];
        var (first, last) = ends ?? (Material.Paint, Material.Paint);
        if (first is { } a && mesh.Add([.. End(0).Reverse()], a, FaceTag.Plain) is { } front) made.Add(front);
        if (last is { } b && mesh.Add(End(sections.Count - 1), b, FaceTag.Plain) is { } back) made.Add(back);
        if (turned) made.ForEach(f => f.Flip());
        mesh.Shade(made, crease);
        kit.Claim(made, part);
        return [.. rings.Select(r => r.Select(side => side.Select(v => mesh.Points[v]).ToArray()).ToArray())];
    }

    /// <summary>Judged by the first strip.</summary>
    private static bool LooksInwards(Mesh mesh, List<Face> made, IReadOnlyList<Section> sections)
    {
        double start = sections[0].Z, next = sections[1].Z, middle = sections[0].Points.Sum(p => p.Y) / sections[0].Points.Length, outwards = 0;
        if (next == start) return false;
        foreach (var f in made)
        {
            var centre = f.Corners.Aggregate(Vec3.Zero, (sum, v) => sum + mesh.Points[v]) * (1.0 / f.Corners.Length);
            if (Math.Abs(centre.Z - start) <= Math.Abs(next - start) + 0.5) outwards += Vec3.Dot(mesh.AreaNormal(f), new(centre.X, centre.Y - middle, 0));
        }
        return outwards < 0;
    }
}
