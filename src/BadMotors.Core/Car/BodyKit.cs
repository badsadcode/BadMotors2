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
internal readonly record struct BeamStation(Side Top, Side Bottom, double HalfWidth);

/// <summary>
/// What truck bodies, campers and machines are bolted together from: beams, plates, pins and rams, most of them drawn in a side view.
/// A car in home-made armour or full chrome has spent its triangles already, so it gets plainer bodies.
/// </summary>
internal sealed class BodyKit
{
    public readonly CarBuild Car;
    /// <summary>Level of detail for the larger parts, as in <see cref="DetailLevel.Parts"/>.</summary>
    public readonly int Detail;
    /// <summary>True when the smallest parts are made too.</summary>
    public bool Fine;
    private readonly bool _roundTubes;

    /// <param name="spareFine">Leaves the smallest parts out as well on a car that has spent its triangles.</param>
    public BodyKit(CarBuild car, bool spareFine = false)
    {
        var d = car.Design;
        int parts = car.Detail.Parts;
        bool plain = parts > 1 && (d.Armour != "none" || (d.Dress == "chrome" && d.Load != "fifth"));
        Car = car;
        Detail = plain ? 1 : parts;
        Fine = _roundTubes = parts > 1 && !(plain && spareFine);
    }

    public void Box(string part, Vec3 centre, double width, double height, double depth, Material material, double chamfer = 0) => Car.Box(part, centre, width, height, depth, material, chamfer);

    /// <summary>A tube whose number of sides follows the level of detail.</summary>
    public List<Face> Tube(string part, IReadOnlyList<Vec3> points, IReadOnlyList<double> radii, Material material, int segments = 8, bool caps = true)
    {
        var made = Car.Mesh.Tube(points, radii, material, _roundTubes ? segments : Math.Max(4, (int)Maths.Round(segments * 0.6)), caps);
        CarBuild.Claim(made, part);
        return made;
    }

    public List<Face> Tube(string part, IReadOnlyList<Vec3> points, double radius, Material material, int segments = 8, bool caps = true) => Tube(part, points, [.. points.Select(_ => radius)], material, segments, caps);

    /// <summary>`n` values spread evenly between two others, with half a step at each end.</summary>
    public static IEnumerable<double> Spread(double from, double to, int n) => Enumerable.Range(0, n).Select(i => Maths.Lerp(from, to, (i + 0.5) / n));

    /// <summary>A plate with a convex outline, seen from the side, between two distances from the middle.</summary>
    public void Plate(string part, IReadOnlyList<Side> outline, double from, double to, Material material) =>
        CarBuild.Claim(Car.Mesh.Prism([.. outline.Select(p => p.At(from))], [.. outline.Select(p => p.At(to))], material), part);

    /// <summary>A beam that changes its height along the way.</summary>
    public void Beam(string part, IReadOnlyList<BeamStation> stations, Material material)
    {
        var made = new List<Face>();
        void Put(Vec3 outwards, params Vec3[] corners) { if (Car.AddFacing(corners, material, outwards) is { } f) made.Add(f); }
        for (int i = 0; i + 1 < stations.Count; i++)
        {
            BeamStation a = stations[i], b = stations[i + 1];
            double u = a.HalfWidth, v = b.HalfWidth;
            var up = new Vec3(0, a.Top.Y - a.Bottom.Y, a.Top.Z - a.Bottom.Z);
            foreach (int side in CarBuild.BothSides) Put(new(side, 0, 0), a.Top.At(side * u), b.Top.At(side * v), b.Bottom.At(side * v), a.Bottom.At(side * u));
            Put(up, a.Top.At(u), b.Top.At(v), b.Top.At(-v), a.Top.At(-u));
            Put(-up, a.Bottom.At(u), b.Bottom.At(v), b.Bottom.At(-v), a.Bottom.At(-u));
        }
        foreach (var (end, next) in new[] { (stations[0], stations[1]), (stations[^1], stations[^2]) })
        {
            double w = end.HalfWidth;
            var away = new Vec3(0, end.Top.Y + end.Bottom.Y - next.Top.Y - next.Bottom.Y, end.Top.Z + end.Bottom.Z - next.Top.Z - next.Bottom.Z);
            Put(away, end.Top.At(w), end.Top.At(-w), end.Bottom.At(-w), end.Bottom.At(w));
        }
        CarBuild.Claim(made, part);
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
    public void Ram(string id, string footPart, Side foot, string headPart, Side head, Side hub, (double Min, double Max) range, double x, double radius)
    {
        double Reach(double angle)
        {
            var p = Swung(head, hub, angle);
            return Maths.Hypot(p.Z - foot.Z, p.Y - foot.Y);
        }

        double length = 0.95 * Enumerable.Range(0, 33).Min(i => Reach(Maths.Lerp(range.Min, range.Max, i / 32.0))), rest = Reach(0);
        var along = new Side((head.Z - foot.Z) / rest, (head.Y - foot.Y) / rest);
        Vec3 At(Side p, double distance) => new(x, p.Y + along.Y * distance, p.Z + along.Z * distance);
        string barrel = $"Cylinder_{id}", rod = $"Rod_{id}";
        Car.AddNode(new(barrel, footPart, foot.At(x)) { Part = "ram", Aim = rod });
        Car.AddNode(new(rod, headPart, head.At(x)) { Part = "ram", Aim = barrel });
        if (Detail > 0) Tube(barrel, [At(foot, 0), At(foot, length - 0.09), At(foot, length - 0.088), At(foot, length)], [radius, radius, radius * 1.15, radius * 1.15], Material.Paint2, 10);
        else Tube(barrel, [At(foot, 0), At(foot, length)], radius, Material.Paint2, 10);
        Tube(rod, [At(head, 0), At(head, -length)], radius * 0.55, Material.Chrome, 8, caps: false);
        if (!Fine) return;
        Pin(barrel, foot, radius * 1.05, radius * 0.95, Material.Paint2, x);
        Pin(rod, head, radius * 1.05, radius * 0.85, Material.Mechanical, x);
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
