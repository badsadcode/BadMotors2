namespace BadMotors.Core;

/// <summary>A flat polygon of the car.</summary>
public sealed class Face(int[] corners, Material material, FaceTag tag)
{
    /// <summary>Vertex numbers, anticlockwise when seen from outside.</summary>
    public int[] Corners = corners;
    /// <summary>One normal per corner, or null: then the face is shaded flat.</summary>
    public Vec3[]? Normals;
    public Material Material = material;
    /// <summary>The node this face ends up in, or null for the body itself.</summary>
    public string? Part;
    public readonly FaceTag Tag = tag;

    /// <summary>Turns the face round. Its normals keep their direction and go with their corners.</summary>
    public void Flip()
    {
        Array.Reverse(Corners);
        if (Normals is not null) Array.Reverse(Normals);
    }

    /// <summary>Turns the face round with its normals: the outside of a bowl becomes the inside.</summary>
    public void TurnInsideOut()
    {
        Flip();
        for (int i = 0; i < Normals?.Length; i++) Normals[i] *= -1;
    }
}

/// <summary>The large patches the body skin is made of.</summary>
public enum Patch { None, Band, Side, Hood, Deck, Roof, Screen, Rear, Under }

/// <summary>From which direction a face is drawn on the flat paint template.</summary>
public enum Chart { None, Front, Rear, Side, Top, Under, Other }

/// <summary>Where a face comes from: its patch, its cell in that patch, and the side of the car (1 left, -1 right, 0 doesn't matter).</summary>
/// <param name="Near">For a small piece that isn't part of the skin itself: the patch it lies on, whose second colour it shares.</param>
public sealed record FaceTag(Patch Patch = Patch.None, int I = 0, int J = 0, int Side = 0, Chart Chart = Chart.None, Patch Near = Patch.None)
{
    public static readonly FaceTag Plain = new();
    /// <summary>Faces that belong to no view of the template, such as the edge of a door.</summary>
    public static readonly FaceTag Hidden = new(Chart: Chart.Other);

    /// <summary>The patch that decides the colour.</summary>
    public Patch ColourPatch => Near == Patch.None ? Patch : Near;
}

/// <summary>One edge on the rim of a group of faces, with the normals at both ends.</summary>
public readonly record struct RimEdge(int A, int B, Vec3 NormalA, Vec3 NormalB);

/// <summary>A small polygon mesh with the few operations a car needs. This part holds points, faces and shading; cutting and solids are in the other two files.</summary>
public sealed partial class Mesh
{
    private readonly Dictionary<(long, long, long), int> _welded = [];

    public List<Vec3> Points { get; } = [];
    public List<Face> Faces { get; } = [];

    /// <summary>A welded vertex: the same position always gives the same number. That keeps the skin free of gaps.</summary>
    public int Weld(Vec3 p)
    {
        var key = ((long)Maths.Round(p.X * 1e5), (long)Maths.Round(p.Y * 1e5), (long)Maths.Round(p.Z * 1e5));
        if (!_welded.TryGetValue(key, out int id)) _welded[key] = id = Loose(p);
        return id;
    }

    /// <summary>A vertex that must never weld with its neighbours.</summary>
    public int Loose(Vec3 p)
    {
        Points.Add(p);
        return Points.Count - 1;
    }

    /// <summary>Adds a face. Corners that follow themselves are left out; if fewer than three remain there's no face, and the answer is null.</summary>
    public Face? Add(int[] corners, Material material, FaceTag tag, Vec3[]? normals = null)
    {
        int[] keep = [.. Enumerable.Range(0, corners.Length).Where(i => corners[i] != corners[(i + 1) % corners.Length])];
        if (keep.Length < 3) return null;
        var face = new Face([.. keep.Select(i => corners[i])], material, tag);
        if (normals is not null) face.Normals = [.. keep.Select(i => normals[i])];
        Faces.Add(face);
        return face;
    }

    /// <summary>The direction a polygon faces; the length is twice its area.</summary>
    public Vec3 AreaNormal(int[] corners)
    {
        double x = 0, y = 0, z = 0;
        for (int i = 0; i < corners.Length; i++)
        {
            Vec3 a = Points[corners[i]], b = Points[corners[(i + 1) % corners.Length]];
            x += (a.Y - b.Y) * (a.Z + b.Z);
            y += (a.Z - b.Z) * (a.X + b.X);
            z += (a.X - b.X) * (a.Y + b.Y);
        }
        return new(x, y, z);
    }

    public Vec3 AreaNormal(Face face) => AreaNormal(face.Corners);
    public Vec3 FlatNormal(Face face) => AreaNormal(face).Unit();

    /// <summary>The normal at one corner, whether the face is smooth or flat.</summary>
    public Vec3 NormalAt(Face face, int corner) => face.Normals?[corner] ?? FlatNormal(face);

    /// <summary>
    /// Smooth normals with creases: the faces round a vertex are averaged, unless the edge between them is sharper than the given angle.
    /// Some edges can be told to be always hard or always soft.
    /// </summary>
    public void Shade(IReadOnlyList<Face> faces, double creaseDegrees, Func<int, int, bool>? alwaysHard = null, Func<int, int, bool>? alwaysSoft = null)
    {
        double limit = Math.Cos(creaseDegrees * Math.PI / 180);
        var area = faces.ToDictionary(f => f, AreaNormal);
        var flat = area.ToDictionary(f => f.Key, f => f.Value.Unit());
        var around = new Dictionary<int, List<Face>>();
        foreach (var f in faces)
        {
            f.Normals = new Vec3[f.Corners.Length];
            foreach (int v in f.Corners)
            {
                if (!around.TryGetValue(v, out var list)) around[v] = list = [];
                list.Add(f);
            }
        }
        foreach (var (v, neighbours) in around)
        {
            var seen = new HashSet<Face>();
            foreach (var start in neighbours)
            {
                if (!seen.Add(start)) continue;
                List<Face> group = [start];
                for (int q = 0; q < group.Count; q++)
                    foreach (var g in neighbours)
                    {
                        if (seen.Contains(g) || SharedEdge(g, group[q], v) is not { } w || alwaysHard?.Invoke(v, w) == true) continue;
                        if (alwaysSoft?.Invoke(v, w) != true && Vec3.Dot(flat[g], flat[group[q]]) < limit) continue;
                        seen.Add(g);
                        group.Add(g);
                    }
                var normal = group.Aggregate(Vec3.Zero, (sum, g) => sum + area[g]).Unit();
                foreach (var g in group) g.Normals![Array.IndexOf(g.Corners, v)] = normal;
            }
        }
    }

    /// <summary>The other end of an edge from v that two faces share, or null.</summary>
    private static int? SharedEdge(Face a, Face b, int v)
    {
        foreach (int x in a.Corners)
            if (x != v && b.Corners.Contains(x) && AreNeighbours(a, v, x) && AreNeighbours(b, v, x)) return x;
        return null;
    }

    private static bool AreNeighbours(Face f, int a, int b)
    {
        int n = f.Corners.Length, i = Array.IndexOf(f.Corners, a);
        return f.Corners[(i + 1) % n] == b || f.Corners[(i + n - 1) % n] == b;
    }

    /// <summary>The edges that only one of these faces has.</summary>
    public List<RimEdge> Rim(IReadOnlyList<Face> faces)
    {
        var all = new HashSet<(int, int)>();
        foreach (var f in faces)
            for (int i = 0; i < f.Corners.Length; i++) all.Add((f.Corners[i], f.Corners[(i + 1) % f.Corners.Length]));
        var rim = new List<RimEdge>();
        foreach (var f in faces)
            for (int i = 0; i < f.Corners.Length; i++)
            {
                int next = (i + 1) % f.Corners.Length, a = f.Corners[i], b = f.Corners[next];
                if (!all.Contains((b, a))) rim.Add(new(a, b, NormalAt(f, i), NormalAt(f, next)));
            }
        return rim;
    }

    /// <summary>The corner normals of a group of faces, added up per vertex, in the order in which the vertices are met.</summary>
    private OrderedDictionary<int, Vec3> SumOfNormals(IEnumerable<Face> faces)
    {
        var sum = new OrderedDictionary<int, Vec3>();
        foreach (var f in faces)
            for (int i = 0; i < f.Corners.Length; i++) sum[f.Corners[i]] = sum.GetValueOrDefault(f.Corners[i]) + NormalAt(f, i);
        return sum;
    }
}
