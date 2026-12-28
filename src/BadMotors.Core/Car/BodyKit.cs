namespace BadMotors.Core;

/// <summary>A point of a side view: how far along the car and how high.</summary>
internal readonly record struct Side(double Z, double Y)
{
    public Vec3 At(double x) => new(x, Y, Z);
    public static Side Mix(Side a, Side b, double t) => new(Maths.Lerp(a.Z, b.Z, t), Maths.Lerp(a.Y, b.Y, t));

    /// <summary>Turns a distance from a hub, the way a part turns about the X axis.</summary>
    public Side Turn(double angle) => new(Y * Math.Sin(angle) + Z * Math.Cos(angle), Y * Math.Cos(angle) - Z * Math.Sin(angle));
}

/// <summary>One station of a beam: a point of its upper and of its lower edge, and half its width.</summary>
internal readonly record struct BeamStation(Side Top, Side Bottom, double HalfWidth)
{
    /// <summary>An upright one.</summary>
    public BeamStation(double z, double top, double bottom, double halfWidth) : this(new(z, top), new(z, bottom), halfWidth) { }
}

/// <summary>One ring of a <see cref="BodyKit.Pod"/>: its middle, and half its width and height.</summary>
internal readonly record struct PodRing(double Z, double Y, double HalfWidth, double HalfHeight);

/// <summary>
/// What truck bodies, campers and machines are bolted together from: beams, plates, pins and rams, most of them drawn in a side view.
/// A car in home-made armour or full chrome has spent its triangles already, so it gets plainer bodies.
/// </summary>
internal sealed class BodyKit
{
    private const string Body = "Body";

    public readonly Workshop Car;
    /// <summary>Level of detail for the larger parts, as in <see cref="DetailLevel.Parts"/>.</summary>
    public int Detail { get; private init; }
    /// <summary>True when the smallest parts are made too.</summary>
    public bool Fine;
    private readonly bool _roundTubes;
    /// <summary>What share of its sides a tube keeps on the way to a far level of detail: first further off, then far away.</summary>
    public (double Middle, double Far) Roundness { get; init; } = (0.6, 0.6);
    /// <summary>What everything hangs on that would hang on the body: a trailer, for example, or the house of an excavator.</summary>
    public string Root { get; private init; } = Body;

    /// <param name="spareFine">Leaves the smallest parts out as well on a car that has spent its triangles.</param>
    public BodyKit(Workshop car, bool spareFine = false)
    {
        var d = car.Design;
        int parts = car.Detail.Parts;
        bool plain = parts > 1 && (d.Armour != "none" || (d.Dress == "chrome" && d.Load != "fifth"));
        Car = car;
        Detail = plain ? 1 : parts;
        Fine = _roundTubes = parts > 1 && !(plain && spareFine);
    }

    private BodyKit(BodyKit other) => (Car, Fine, _roundTubes) = (other.Car, other.Fine, other._roundTubes);

    /// <summary>The same kit for something with a full set of details of its own that hangs on another part than the body.</summary>
    public BodyKit Onto(string root) => new(this) { Root = root, Detail = Car.Detail.Parts };

    /// <summary>The same for another vehicle that this one pulls or pushes: its parts get `_T` behind their names, and nothing on it works by itself.</summary>
    public BodyKit Towing(string root) => new(this) { Root = root, Detail = Car.Detail.Parts, _isTowed = true };

    private bool _isTowed;

    private string On(string part) => part == Body ? Root : part;

    public string AddNode(CarNode node)
    {
        string parent = node.Parent is { } p ? On(p) : Root;
        return Car.AddNode(_isTowed ? node.AtRest(node.Name + "_T", parent, node.Pivot) : parent != node.Parent && node.Parent is not null ? node.Under(parent) : node);
    }

    /// <summary>A part that stays where it is.</summary>
    public string AddFixed(string name)
    {
        Car.AddFixed(name);
        return name;
    }

    public void AddSpace(SpaceMark space) => Car.AddSpace(space with { Parent = On(space.Parent) });

    public void AddPlace(PlaceMark place) => Car.Places.Add(place with { Parent = On(place.Parent) });

    public void Claim(IEnumerable<Face> faces, string part) => Workshop.Claim(faces, On(part));

    public void Box(string part, Vec3 centre, double width, double height, double depth, Material material, double chamfer = 0, Frame? frame = null, double taper = 1) =>
        Car.Box(On(part), centre, width, height, depth, material, chamfer, taper, frame);

    /// <summary>A straight bar between two points.</summary>
    public void Strut(string part, Vec3 from, Vec3 to, double width, double height, Material material, Vec3? up = null) => Car.Strut(On(part), from, to, width, height, material, up);

    /// <summary>A box from its limits instead of its middle.</summary>
    public void Slab(string part, (double A, double B) x, (double A, double B) y, (double A, double B) z, Material material, double chamfer = 0) => Car.Slab(On(part), x, y, z, material, chamfer);

    /// <summary>A tube whose number of sides follows the level of detail.</summary>
    public List<Face> Tube(string part, IReadOnlyList<Vec3> points, IReadOnlyList<double> radii, Material material, int segments = 8, bool caps = true)
    {
        var made = Car.Mesh.Tube(points, radii, material, _roundTubes ? segments : Math.Max(4, (int)Maths.Round(segments * (Detail > 0 ? Roundness.Middle : Roundness.Far))), caps);
        Claim(made, part);
        return made;
    }

    public List<Face> Tube(string part, IReadOnlyList<Vec3> points, double radius, Material material, int segments = 8, bool caps = true) => Tube(part, points, [.. points.Select(_ => radius)], material, segments, caps);

    /// <summary>`n` values spread evenly between two others, with half a step at each end.</summary>
    public static IEnumerable<double> Spread(double from, double to, int n) => Enumerable.Range(0, n).Select(i => Maths.Lerp(from, to, (i + 0.5) / n));

    /// <summary>A plate with a convex outline, seen from the side, between two distances from the middle.</summary>
    public void Plate(string part, IReadOnlyList<Side> outline, double from, double to, Material material) =>
        Claim(Car.Mesh.Prism([.. outline.Select(p => p.At(from))], [.. outline.Select(p => p.At(to))], material), part);

    /// <summary>The same seen from above, between two heights.</summary>
    public void FlatPlate(string part, IReadOnlyList<(double X, double Z)> outline, double from, double to, Material material) =>
        Claim(Car.Mesh.Prism([.. outline.Select(p => new Vec3(p.X, from, p.Z))], [.. outline.Select(p => new Vec3(p.X, to, p.Z))], material), part);

    /// <summary>The same seen from the front, between two places along the vehicle.</summary>
    public void FrontPlate(string part, IReadOnlyList<(double X, double Y)> outline, double from, double to, Material material) =>
        Claim(Car.Mesh.Prism([.. outline.Select(p => new Vec3(p.X, p.Y, from))], [.. outline.Select(p => new Vec3(p.X, p.Y, to))], material), part);

    /// <summary>A beam that changes its height along the way. `x` is its middle.</summary>
    public List<Face> Beam(string part, IReadOnlyList<BeamStation> stations, Material material, double x = 0)
    {
        var made = new List<Face>();
        void Put(Vec3 outwards, params Vec3[] corners) { if (Car.AddFacing(corners, material, outwards) is { } f) made.Add(f); }
        for (int i = 0; i + 1 < stations.Count; i++)
        {
            BeamStation a = stations[i], b = stations[i + 1];
            double u = a.HalfWidth, v = b.HalfWidth;
            var up = new Vec3(0, a.Top.Y - a.Bottom.Y, a.Top.Z - a.Bottom.Z);
            foreach (int side in CarBuild.BothSides) Put(new(side, 0, 0), a.Top.At(x + side * u), b.Top.At(x + side * v), b.Bottom.At(x + side * v), a.Bottom.At(x + side * u));
            Put(up, a.Top.At(x + u), b.Top.At(x + v), b.Top.At(x - v), a.Top.At(x - u));
            Put(-up, a.Bottom.At(x + u), b.Bottom.At(x + v), b.Bottom.At(x - v), a.Bottom.At(x - u));
        }
        foreach (var (end, next) in new[] { (stations[0], stations[1]), (stations[^1], stations[^2]) })
        {
            double w = end.HalfWidth;
            var away = new Vec3(0, end.Top.Y + end.Bottom.Y - next.Top.Y - next.Bottom.Y, end.Top.Z + end.Bottom.Z - next.Top.Z - next.Bottom.Z);
            Put(away, end.Top.At(x + w), end.Top.At(x - w), end.Bottom.At(x - w), end.Bottom.At(x + w));
        }
        Claim(made, part);
        return made;
    }

    /// <summary>A smooth hollow body of oval rings, closed at both ends: a fuel tank, a sidecar, a fuselage.</summary>
    /// <param name="boxy">2 is a true oval, more is boxier.</param>
    /// <param name="sides">Corners of a ring seen from close up.</param>
    /// <param name="crease">Degrees above which an edge stays sharp.</param>
    public List<Face> Pod(string part, IReadOnlyList<PodRing> stations, Material material, double x = 0, double boxy = 2.4, int sides = 14, double crease = 50)
    {
        var mesh = Car.Mesh;
        int n = Car.ByDetail(6, 9, sides);
        int[][] rings = [.. stations.Select(s => Enumerable.Range(0, n).Select(i =>
        {
            double a = (i + 0.5) / n * Math.PI * 2, c = Math.Cos(a), q = Math.Sin(a), scale = Math.Pow(Math.Pow(Math.Abs(c), boxy) + Math.Pow(Math.Abs(q), boxy), -1 / boxy);
            return mesh.Loose(new(x + c * scale * s.HalfWidth, s.Y + q * scale * s.HalfHeight, s.Z));
        }).ToArray())];
        var made = new List<Face>();
        for (int j = 0; j + 1 < rings.Length; j++)
            for (int i = 0; i < n; i++)
            {
                int next = (i + 1) % n;
                var p = mesh.Points[rings[j][i]];
                var away = new Vec3(p.X - x, p.Y - (stations[j].Y + stations[j + 1].Y) / 2, 0);
                if (Car.AddFacing([rings[j][i], rings[j][next], rings[j + 1][next], rings[j + 1][i]], material, away) is { } f) made.Add(f);
            }
        foreach (var (ring, way) in new[] { (rings[0], stations[0].Z - stations[1].Z), (rings[^1], stations[^1].Z - stations[^2].Z) })
            if (Car.AddFacing(ring.Select(v => mesh.Points[v]), material, new(0, 0, way)) is { } cap) made.Add(cap);
        mesh.Shade(made, crease);
        Claim(made, part);
        return made;
    }

    /// <summary>A beam bent round the axle of a wheel: a mudguard. Angles count from straight ahead, upwards.</summary>
    public void Mudguard(string part, Side hub, double radius, double thickness, IEnumerable<double> angles, double halfWidth, Material material, double x)
    {
        Side At(double angle, double r) => new(hub.Z + Math.Cos(angle) * r, hub.Y + Math.Sin(angle) * r);
        Beam(part, [.. angles.Select(a => new BeamStation(At(a, radius + thickness), At(a, radius), halfWidth))], material, x);
    }

    /// <summary>A bolt across the car.</summary>
    public void Pin(string part, Side at, double halfWidth, double radius, Material material = Material.Mechanical, double x = 0) => Tube(part, [at.At(x - halfWidth), at.At(x + halfWidth)], radius, material, 10);

    private static Side Swung(Side p, Side hub, double angle)
    {
        var turned = new Side(p.Z - hub.Z, p.Y - hub.Y).Turn(angle);
        return new(hub.Z + turned.Z, hub.Y + turned.Y);
    }

    /// <summary>
    /// A ram from `foot` on one part to `head` on the next, which turns about `hub`. Barrel and rod are as long as the shortest stroke allows.
    /// </summary>
    public void Ram(string id, string footPart, Side foot, string headPart, Side head, Side hub, (double Min, double Max) range, double x, double radius, Material casing = Material.Paint2)
    {
        var (length, along) = Stroke(foot, head, hub, range);
        Vec3 At(Side p, double distance) => new(x, p.Y + along.Y * distance, p.Z + along.Z * distance);
        string barrel = $"Cylinder_{id}", rod = $"Rod_{id}";
        AddNode(new(barrel, footPart, foot.At(x)) { Part = "ram", Aim = rod });
        AddNode(new(rod, headPart, head.At(x)) { Part = "ram", Aim = barrel });
        if (Detail > 0) Tube(barrel, [At(foot, 0), At(foot, length - 0.09), At(foot, length - 0.088), At(foot, length)], [radius, radius, radius * 1.15, radius * 1.15], casing, 10);
        else Tube(barrel, [At(foot, 0), At(foot, length)], radius, casing, 10);
        Tube(rod, [At(head, 0), At(head, -length)], radius * 0.55, Material.Chrome, 8, caps: false);
        if (!Fine) return;
        Pin(barrel, foot, radius * 1.05, radius * 0.95, Material.Paint2, x);
        Pin(rod, head, radius * 1.05, radius * 0.85, Material.Mechanical, x);
    }

    /// <summary>How long each half of a ram may be, and the way it points.</summary>
    private static (double Length, Side Along) Stroke(Side foot, Side head, Side hub, (double Min, double Max) range)
    {
        double Reach(double angle)
        {
            var p = Swung(head, hub, angle);
            return Maths.Hypot(p.Z - foot.Z, p.Y - foot.Y);
        }
        double rest = Reach(0);
        return (0.95 * Enumerable.Range(0, 33).Min(i => Reach(Maths.Lerp(range.Min, range.Max, i / 32.0))), new((head.Z - foot.Z) / rest, (head.Y - foot.Y) / rest));
    }

    /// <summary>A stay rope between two parts. It's made like a ram, from two halves that slide past each other, so it always looks tight.</summary>
    public void Stay(string foot, string footPart, Side footAt, string head, string headPart, Side headAt, Side hub, (double Min, double Max) range, double x, double radius)
    {
        var (length, along) = Stroke(footAt, headAt, hub, range);
        AddNode(new(foot, footPart, footAt.At(x)) { Part = "rope", Aim = head });
        AddNode(new(head, headPart, headAt.At(x)) { Part = "rope", Aim = foot });
        Tube(foot, [footAt.At(x), new(x, footAt.Y + along.Y * length, footAt.Z + along.Z * length)], radius, Material.Trim, 5);
        Tube(head, [headAt.At(x), new(x, headAt.Y - along.Y * length, headAt.Z - along.Z * length)], radius, Material.Trim, 5);
    }

    /// <summary>Takes a little off the range of a joint again and again, until one ram can follow it all the way.</summary>
    public static (double Min, double Max) FitRange(Side foot, Side head, Side hub, double min, double max)
    {
        for (int i = 0; i < 60; i++)
        {
            double[] reach = [.. Enumerable.Range(0, 25).Select(q =>
            {
                var p = Swung(head, hub, Maths.Lerp(min, max, q / 24.0));
                return Maths.Hypot(p.Z - foot.Z, p.Y - foot.Y);
            })];
            if (reach.Max() < 1.9 * reach.Min() - 0.08) break;
            (min, max) = (Maths.Fixed(min * 0.95, 3), Maths.Fixed(max * 0.95, 3));
        }
        return (min, max);
    }
}
