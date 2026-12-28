namespace BadMotors.Core;

/// <summary>
/// The tools every vehicle is built with: one mesh, the parts by name, and a few simple shapes to add to them.
/// A car has a body skin as well, see <see cref="CarBuild"/>. Trailers, buses and trains do without.
/// </summary>
internal class Workshop
{
    public readonly CarDesign Design;
    public readonly DetailLevel Detail;
    public readonly Mesh Mesh;
    /// <summary>All parts by name, in the order in which they were made.</summary>
    public readonly OrderedDictionary<string, CarNode> Nodes = [];

    /// <summary>Beds, benches and other places for people that aren't a seat of their own.</summary>
    public readonly List<PlaceMark> Places = [];
    /// <summary>Rooms for cargo, as rough boxes.</summary>
    public readonly List<SpaceMark> Spaces = [];
    /// <summary>A room narrower, lower or shorter than this isn't one.</summary>
    public const double SmallestSpace = 0.16;

    public Workshop(CarDesign design, DetailLevel detail, Mesh mesh)
    {
        (Design, Detail, Mesh) = (design, detail, mesh);
        AddNode(new("Body", null, Vec3.Zero));
    }

    // ---------------------------------------------------------------- parts

    /// <summary>Adds a part. A name that exists already is left as it is.</summary>
    public string AddNode(CarNode node)
    {
        Nodes.TryAdd(node.Name, node);
        return node.Name;
    }

    /// <summary>Adds a part that stays where the body is.</summary>
    public string AddFixed(string name) => AddNode(new(name, "Body", Vec3.Zero));

    /// <summary>Notes down room for cargo, unless a slider has left none.</summary>
    public void AddSpace(SpaceMark space)
    {
        if (space.Width > SmallestSpace && space.Height > SmallestSpace && space.Length > SmallestSpace) Spaces.Add(space);
    }

    /// <summary>Gives faces to a part, whoever had them before.</summary>
    public static void Claim(IEnumerable<Face> faces, string part)
    {
        foreach (var f in faces) f.Part = part;
    }

    /// <summary>Gives faces to a part, except those that belong to another one.</summary>
    public static void ClaimFree(IEnumerable<Face> faces, string part)
    {
        foreach (var f in faces) f.Part ??= part;
    }

    public static void Paint(IEnumerable<Face> faces, Material material)
    {
        foreach (var f in faces) f.Material = material;
    }

    /// <summary>L for the left of the car (side 1), R for the right (side -1).</summary>
    public static char Letter(int side) => side > 0 ? 'L' : 'R';
    public static readonly int[] BothSides = [1, -1];

    // ---------------------------------------------------------------- shapes

    public void Box(string part, Vec3 centre, double width, double height, double depth, Material material, double chamfer = 0, double taper = 1, Frame? frame = null) =>
        Claim(Mesh.Box(centre, width, height, depth, material, chamfer, taper, frame), part);

    /// <summary>A box from its limits instead of its middle.</summary>
    public void Slab(string part, (double A, double B) x, (double A, double B) y, (double A, double B) z, Material material, double chamfer = 0) =>
        Box(part, new((x.A + x.B) / 2, (y.A + y.B) / 2, (z.A + z.B) / 2), Math.Abs(x.B - x.A), Math.Abs(y.B - y.A), Math.Abs(z.B - z.A), material, chamfer);

    /// <summary>A straight bar between two points.</summary>
    /// <param name="up">Which way its height goes, or nothing for up.</param>
    public void Strut(string part, Vec3 from, Vec3 to, double width, double height, Material material, Vec3? up = null)
    {
        var z = (to - from).Unit();
        var x = Vec3.Cross(Math.Abs(Vec3.Dot(up ?? Vec3.Up, z)) > 0.95 ? Vec3.Right : up ?? Vec3.Up, z).Unit();
        Box(part, (from + to) * 0.5, width, height, (to - from).Length, material, frame: new(x, Vec3.Cross(z, x), z));
    }

    public void Tube(string part, IReadOnlyList<Vec3> points, IReadOnlyList<double> radii, Material material, int segments = 6, bool caps = true) =>
        Claim(Mesh.Tube(points, radii, material, segments, caps), part);

    /// <summary>A tube that's equally thick everywhere.</summary>
    public void Tube(string part, IReadOnlyList<Vec3> points, double radius, Material material, int segments = 6, bool caps = true) =>
        Tube(part, points, [.. points.Select(_ => radius)], material, segments, caps);

    public void Sweep(string part, IReadOnlyList<Station> path, IReadOnlyList<(double, double)> profile, Material material, double smooth = 35, bool caps = true) =>
        Claim(Mesh.Sweep(path, profile, material, smooth, caps), part);

    /// <summary>Adds one face that looks the way of `outwards`.</summary>
    public Face? AddFacing(int[] corners, Material material, Vec3 outwards, FaceTag? tag = null)
    {
        var f = Mesh.Add(corners, material, tag ?? FaceTag.Plain);
        if (f is not null && Vec3.Dot(Mesh.AreaNormal(f), outwards) < 0) f.Flip();
        return f;
    }

    public Face? AddFacing(IEnumerable<Vec3> corners, Material material, Vec3 outwards, FaceTag? tag = null) => AddFacing([.. corners.Select(Mesh.Loose)], material, outwards, tag);

    /// <summary>One of three values, for the level of detail: far away, further off, close up.</summary>
    public T ByDetail<T>(T far, T middle, T near) => Detail.Parts switch { 0 => far, 1 => middle, _ => near };
}
