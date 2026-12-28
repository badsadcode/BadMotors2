namespace BadMotors.Core;

/// <summary>
/// A car while it's being built. Each class in this folder makes one group of parts on it, in the order given in <see cref="CarBuilder"/>.
/// That order matters: glass is cut before doors, for example, so that a door takes its window along.
/// </summary>
internal sealed class CarBuild : Workshop
{
    /// <summary>Distance between the outer skin and the lining of the cabin.</summary>
    public readonly double WallDepth;
    /// <summary>How deep the edges of a lid go that has no lining behind it.</summary>
    public const double LidDepth = 0.03;

    public readonly CarInclude Include;
    public readonly BodySkin Skin;
    public readonly BandColumns Columns;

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
    /// <summary>Where you sit on the front axle, the door reaches forward over the wheel.</summary>
    public readonly int FrontDoorStart;
    /// <summary>Where the cabin begins, as Z.</summary>
    public readonly double CabinFront;
    /// <summary>Points along the upper edge of an open car: above a door there's nothing.</summary>
    public HashSet<int> OpenEdge = [];
    /// <summary>How far a grille stands off the nose, when it hangs down over the bumper.</summary>
    public double GrilleStand;
    /// <summary>How far the last flat piece of a face was lifted off the nose.</summary>
    public double LastLift;
    /// <summary>Edges that are open on purpose in bodies other than the skin, such as a motorhome's.</summary>
    public int OpenOnPurpose;
    /// <summary>What age has done to the parts.</summary>
    public required Damage Damage { get; init; }
    /// <summary>Inner edge of the rear fenders when a bed stands between them, or null.</summary>
    public double? BedBetween { get; set; }

    public CarBuild(CarDesign design, DetailLevel detail, CarInclude include) : this(design, detail, include, BodyBuilder.Build(design, detail)) { }

    private CarBuild(CarDesign design, DetailLevel detail, CarInclude include, BodySkin skin) : base(design, detail, skin.Mesh)
    {
        (Include, Skin, Columns) = (include, skin, skin.Columns);
        WallDepth = design.Fender is not null && design.ShortDeck ? 0.012 : 0.022;
        FrontDoorStart = design.DoorsOverWheels ? Columns.Screen : Columns.FrontDoor;
        CabinFront = design.Fender is not null ? Skin.Places.ScreenFoot : Skin.Band[Columns.Screen].Max(p => p.Z);
    }

    /// <summary>True when the bumpers are moulded parts of the skin rather than bars in front of it.</summary>
    public bool MouldedBumper => Design.Bumper is "body" or "plastic";

    /// <summary>The column that passes a place along the car at a given row. Columns lean, so every row has its own answer.</summary>
    public double ColumnAt(double from, double to, double row, double z)
    {
        for (int i = 0; i < 20; i++)
        {
            double middle = (from + to) / 2;
            if (Skin.BandAt(middle, row).Point.Z > z) from = middle; else to = middle;
        }
        return (from + to) / 2;
    }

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
        if (OpenEdge.Count > 0)
        {
            var air = cut.Jamb.Where(f => OpenEdge.Contains(f.Corners[0]) && OpenEdge.Contains(f.Corners[1])).ToHashSet();
            Mesh.Faces.RemoveAll(air.Contains);
        }
        return cut.Jamb;
    }

    // ---------------------------------------------------------------- small parts

    /// <summary>A box lying on the band.</summary>
    public void Plaque(string part, SurfacePoint at, double lift, double width, double height, double depth, Material material, double chamfer = 0, double taper = 1) =>
        Box(part, at.Point + at.Normal * lift, width, height, depth, material, chamfer, taper, Frame.Facing(at.Normal));

    /// <summary>Leaves out the faces that lie against the body and so are never seen: those that look the other way than `outwards`.</summary>
    public List<Face> WithoutBacks(List<Face> faces, Vec3 outwards)
    {
        var hidden = faces.Where(f => Vec3.Dot(Mesh.FlatNormal(f), outwards) < -0.7).ToHashSet();
        Mesh.Faces.RemoveAll(hidden.Contains);
        return [.. faces.Where(f => !hidden.Contains(f))];
    }

    /// <summary>
    /// A round lens in a ring, looking mostly ahead rather than straight out of the surface.
    /// As a bowl it's a mirror that sinks in from the rim, with the bulb's glow in the middle of it.
    /// </summary>
    public void Lens(string part, SurfacePoint at, double radius, Material material, double stand, Material ring = Material.Chrome, bool bowl = false)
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
        List<Face?> rim = [], glass = [], mirror = [];
        for (int i = 0; i < segments; i++)
        {
            int j = (i + 1) % segments;
            rim.Add(Mesh.Add([back[i], back[j], edge[j], edge[i]], ring, FaceTag.Plain));
            rim.Add(Mesh.Add([edge[i], edge[j], inner[j], inner[i]], ring, FaceTag.Plain));
            if (!bowl) glass.Add(Mesh.Add([inner[i], inner[j], centre], material, FaceTag.Plain));
        }
        if (bowl)
        {
            int[] deep = Ring(radius * 0.5, stand - radius * 0.2);
            int bulb = Mesh.Loose(at.Point + n * (stand - radius * 0.08));
            for (int i = 0; i < segments; i++)
            {
                int j = (i + 1) % segments;
                mirror.Add(Mesh.Add([inner[i], inner[j], deep[j], deep[i]], Material.Chrome, FaceTag.Plain));
                glass.Add(Mesh.Add([deep[i], deep[j], bulb], material, FaceTag.Plain));
            }
            Mesh.Shade([.. mirror.OfType<Face>()], 60);
        }
        Mesh.Shade([.. glass.OfType<Face>()], 60);
        Claim(rim.Concat(mirror).Concat(glass).OfType<Face>(), part);
    }
}
