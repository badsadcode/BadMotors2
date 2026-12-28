namespace BadMotors.Core;

/// <summary>
/// The workshop: a car while it's being built. Each class in this folder makes one group of parts on it, in the order given in <see cref="CarBuilder"/>.
/// That order matters: glass is cut before doors, for example, so that a door takes its window along.
/// </summary>
internal sealed class CarBuild
{
    /// <summary>Distance between the outer skin and the lining of the cabin.</summary>
    public const double WallDepth = 0.022;
    /// <summary>How deep the edges of a lid go that has no lining behind it.</summary>
    public const double LidDepth = 0.03;

    public readonly CarDesign Design;
    public readonly DetailLevel Detail;
    public readonly CarInclude Include;
    public readonly BodySkin Skin;
    public readonly Mesh Mesh;
    public readonly BandColumns Columns;
    /// <summary>All parts by name, in the order in which they were made.</summary>
    public readonly OrderedDictionary<string, CarNode> Nodes = [];

    /// <summary>The inside of the cabin walls. It's empty when nothing opens.</summary>
    public Lining Lining = new([], new Dictionary<int, int>());
    /// <summary>Each door with its first and last column of the band and its side.</summary>
    public readonly List<(string Part, int From, int To, int Side)> Doors = [];
    /// <summary>Lids outside the cabin. They need a back of their own.</summary>
    public readonly List<(string Part, List<Face> Faces)> Lids = [];
    /// <summary>The edge of the body round the hood and round the trunk lid, once these are cut.</summary>
    public List<Face>? HoodJamb, TrunkJamb;
    /// <summary>A hood in two halves that fold up from the middle.</summary>
    public bool HoodInHalves;

    public CarBuild(CarDesign design, DetailLevel detail, CarInclude include)
    {
        (Design, Detail, Include) = (design, detail, include);
        Skin = BodyBuilder.Build(design, detail);
        (Mesh, Columns) = (Skin.Mesh, Skin.Columns);
        AddNode(new("Body", null, Vec3.Zero));
    }

    /// <summary>True when the bumpers are moulded parts of the skin rather than bars in front of it.</summary>
    public bool MouldedBumper => Design.Bumper is "body" or "plastic";

    // ---------------------------------------------------------------- parts

    /// <summary>Adds a part. A name that exists already is left as it is.</summary>
    public string AddNode(CarNode node)
    {
        Nodes.TryAdd(node.Name, node);
        return node.Name;
    }

    /// <summary>Adds a part that stays where the body is.</summary>
    public string AddFixed(string name) => AddNode(new(name, "Body", Vec3.Zero));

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

    /// <summary>L for the left of the car (side 1), R for the right (side -1).</summary>
    public static char Letter(int side) => side > 0 ? 'L' : 'R';
    public static readonly int[] BothSides = [1, -1];

    // ---------------------------------------------------------------- cutting

    /// <summary>The faces of the skin that pass a test on where they lie, including strips made by earlier cuts.</summary>
    public List<Face> Pick(Func<FaceTag, bool> test) => [.. Skin.Faces.Where(f => test(f.Tag))];

    /// <summary>Shrinks and sinks a region of the skin. The strip round it becomes part of the skin.</summary>
    public List<Face> Inset(List<Face> cells, double width, double depth, Material ring, Material? wall = null)
    {
        var strip = Mesh.Inset(cells, width, depth, ring, wall);
        Skin.Faces.AddRange(strip);
        return strip;
    }

    /// <summary>Sinks a region as a separate part, such as a lamp or a grille.</summary>
    public void Sink(List<Face> cells, double width, double depth, Material ring, Material? fill, string part)
    {
        Claim(cells, part);
        if (Detail.Parts > 0) Claim(Inset(cells, width, depth, ring, Material.Trim), part);
        if (fill is { } material) Paint(cells, material);
    }

    public static void Paint(IEnumerable<Face> faces, Material material)
    {
        foreach (var f in faces) f.Material = material;
    }

    /// <summary>
    /// Cuts a panel free with a gap round it. A panel of the cabin meets the lining, any other gets an edge of the given depth.
    /// Returns the faces on the body side of the gap.
    /// </summary>
    public List<Face> CutPanel(List<Face> region, string part, double? depth = null)
    {
        bool opens = Detail.Opens;
        var fold = region.FirstOrDefault(f => f.Material is Material.Paint or Material.Plastic)?.Material ?? Material.Paint;
        double foldDepth = opens ? WallDepth : Detail.Parts > 0 ? 0.008 : 0, jambDepth = Detail.Parts == 0 ? 0 : opens ? depth ?? WallDepth : 0.012;
        var cut = Mesh.Cut(region, 0.0035, foldDepth, jambDepth, fold, Material.Trim, depth is null ? Lining.TwinOf : null);
        Claim(cut.Fold, part);
        Claim(cut.Jamb, "Body");
        return cut.Jamb;
    }

    // ---------------------------------------------------------------- small parts

    public void Box(string part, Vec3 centre, double width, double height, double depth, Material material, double chamfer = 0, double taper = 1, Frame? frame = null) =>
        Claim(Mesh.Box(centre, width, height, depth, material, chamfer, taper, frame), part);

    /// <summary>A box lying on the band.</summary>
    public void Plaque(string part, SurfacePoint at, double lift, double width, double height, double depth, Material material, double chamfer = 0, double taper = 1) =>
        Box(part, at.Point + at.Normal * lift, width, height, depth, material, chamfer, taper, Frame.Facing(at.Normal));

    /// <summary>A round lens in a ring, looking mostly ahead rather than straight out of the surface.</summary>
    public void Lens(string part, SurfacePoint at, double radius, Material material, double stand, Material ring = Material.Chrome)
    {
        var n = new Vec3(at.Normal.X * 0.35, at.Normal.Y * 0.3, at.Normal.Z).Unit();
        var frame = Frame.Facing(n);
        int segments = Detail.Parts switch { 2 => 14, 1 => 8, _ => 6 };
        int[] Ring(double r, double forward) => [.. Enumerable.Range(0, segments).Select(i =>
        {
            double a = (double)i / segments * Math.PI * 2;
            return Mesh.Loose(at.Point + (n * forward + (frame.X * (Math.Cos(a) * r) + frame.Y * (Math.Sin(a) * r))));
        })];
        int[] back = Ring(radius, -0.03), edge = Ring(radius, stand), inner = Ring(radius * 0.86, stand);
        int centre = Mesh.Loose(at.Point + n * (stand + radius * 0.12));
        List<Face?> rim = [], glass = [];
        for (int i = 0; i < segments; i++)
        {
            int j = (i + 1) % segments;
            rim.Add(Mesh.Add([back[i], back[j], edge[j], edge[i]], ring, FaceTag.Plain));
            rim.Add(Mesh.Add([edge[i], edge[j], inner[j], inner[i]], ring, FaceTag.Plain));
            glass.Add(Mesh.Add([inner[i], inner[j], centre], material, FaceTag.Plain));
        }
        Mesh.Shade([.. glass.OfType<Face>()], 60);
        Claim(rim.Concat(glass).OfType<Face>(), part);
    }
}
