namespace BadMotors.Core;

/// <summary>One point of an <see cref="Outline"/>: its side, its quarter (front edge, corner, side, corner, rear edge) and how far along that.</summary>
internal readonly record struct OutlineSpot(int Side, int Quarter, double Along);

/// <summary>A rounded outline seen from above. Its points keep their place when it grows, shrinks or changes shape, so loops of it join into one skin.</summary>
/// <param name="FrontCorner">How far a front corner reaches across and along.</param>
internal sealed record Outline(double Half, double Back, double Front, (double Across, double Along) FrontCorner, (double Across, double Along) RearCorner)
{
    /// <summary>Where a spot is on the left side, `off` metres outside the outline.</summary>
    public (double X, double Z) At(double off, int quarter, double t)
    {
        double a = t * Math.PI / 2, s = Math.Sin(a), c = Math.Cos(a), w = Half + off, front = Front + off, back = Back - off;
        double Grown(double radius) => Math.Max(0.01, radius + off);
        var (fx, fz) = (Grown(FrontCorner.Across), Grown(FrontCorner.Along));
        var (rx, rz) = (Grown(RearCorner.Across), Grown(RearCorner.Along));
        return quarter switch
        {
            0 => (Maths.Lerp(0, w - fx, t), front),
            1 => (w - fx + fx * s, front - fz + fz * c),
            2 => (w, Maths.Lerp(front - fz, back + rz, t)),
            3 => (w - rx + rx * c, back + rz - rz * s),
            _ => (Maths.Lerp(w - rx, 0, t), back),
        };
    }

    /// <summary>Spots that lie evenly round it. The same list fits every outline of this kind.</summary>
    public OutlineSpot[] Evenly(int count)
    {
        const int m = 24;
        (int Quarter, double T)[] steps = [.. Enumerable.Range(0, 5).SelectMany(q => Enumerable.Range(0, m).Select(i => (q, (double)i / m))), (4, 1)];
        var points = steps.Select(p => At(0, p.Quarter, p.T)).ToArray();
        var run = new double[points.Length];
        for (int i = 1; i < points.Length; i++) run[i] = run[i - 1] + Maths.Hypot(points[i].X - points[i - 1].X, points[i].Z - points[i - 1].Z);

        return [.. Enumerable.Range(0, count).Select(i =>
        {
            double u = (double)i / count * 2, s = (u <= 1 ? u : 2 - u) * run[^1];
            int j = 0;
            while (j < steps.Length - 2 && run[j + 1] < s) j++;
            double step = run[j + 1] - run[j];
            return new OutlineSpot(u <= 1 ? 1 : -1, steps[j].Quarter, steps[j].T + Maths.Clamp((s - run[j]) / (step != 0 ? step : 1), 0, 1) / m);
        })];
    }

    /// <summary>Spots where an outline bends, and two across each end.</summary>
    /// <param name="corner">Steps to a corner.</param>
    /// <param name="side">Steps along a side.</param>
    public static OutlineSpot[] Bends(int corner, int side)
    {
        (int Quarter, double T)[] half = [(0, 0), .. new[] { (1, corner), (2, side), (3, corner) }.SelectMany(p => Enumerable.Range(0, p.Item2).Select(i => (p.Item1, (double)i / p.Item2))), (4, 0)];
        return [.. half.Select(p => new OutlineSpot(1, p.Quarter, p.T)), new(1, 4, 1), .. half[1..].Reverse().Select(p => new OutlineSpot(-1, p.Quarter, p.T))];
    }

    public Vec3[] Ring(OutlineSpot[] spots, Func<int, double> off, Func<double, double, double> height) => [.. spots.Select((p, i) =>
    {
        var (x, z) = At(off(i), p.Quarter, p.Along);
        return new Vec3(p.Side * x, height(x, z), z);
    })];

    public Vec3[] Ring(OutlineSpot[] spots, double off, double y) => Ring(spots, _ => off, (_, _) => y);
}

/// <summary>What hovercraft are made of. They stand on the ground at y = 0 on a full skirt, nose to +Z, and cross water the same way.</summary>
internal abstract class HoverKit(BodyKit kit) : ShipKit(kit)
{
    /// <summary>Loops of equal length joined into a skin. `material` colours the strip after each loop.</summary>
    /// <param name="first">Closes the first loop, `last` the last one.</param>
    /// <param name="wraps">The last loop is joined to the first.</param>
    /// <param name="flip">Turns it inside out.</param>
    private void Skin(Vec3[][] loops, Func<int, Material> material, double crease, Material? first = null, Material? last = null, bool wraps = false, bool flip = false)
    {
        var mesh = Kit.Car.Mesh;
        int[][] rings = [.. loops.Select(l => l.Select(mesh.Loose).ToArray())];
        var faces = new List<Face>();
        void Put(IEnumerable<int> corners, Material m, bool backwards)
        {
            if (mesh.Add([.. backwards ? corners.Reverse() : corners], m, FaceTag.Plain) is { } f) faces.Add(f);
        }
        int n = rings[0].Length;
        for (int i = 0; i < (wraps ? rings.Length : rings.Length - 1); i++)
        {
            int[] a = rings[i], b = rings[(i + 1) % rings.Length];
            for (int j = 0; j < n; j++) Put([a[j], a[(j + 1) % n], b[(j + 1) % n], b[j]], material(i), flip);
        }
        if (first is { } back) Put(rings[0], back, !flip);
        if (last is { } front) Put(rings[^1], front, flip);
        mesh.Shade(faces, crease);
        Kit.Claim(faces, Body);
    }

    protected void Hull(Vec3[][] loops, Func<int, Material> material, Material floor, Material deck, double crease) => Skin(loops, material, crease, floor, deck);

    /// <summary>The skirt: a round bag, and below it a row of rubber fingers that touch the ground.</summary>
    /// <param name="bulge">How far it stands out of the hull.</param>
    /// <param name="finger">Width of a finger.</param>
    protected void Skirt(Outline hull, double height, double bulge, double finger)
    {
        var (points, step, corner) = Kit.Car.ByDetail((2, 2.4, 3), (2, 1.4, 5), (3, 1.0, 9));
        double around = 4 * (hull.Half + (hull.Front - hull.Back) / 2);
        int count = (int)Math.Max(8, 2 * Maths.Round(around / finger / step / 2)) * points;
        OutlineSpot[] fingers = hull.Evenly(count), round = Outline.Bends(corner, 1);

        // Its open edges are inside the hull and the fingers.
        (double Off, double Y)[] bag = [(-0.06, height), (bulge * 0.62, height * 0.97), (bulge * 0.95, height * 0.82), (bulge, height * 0.68), (bulge * 0.86, height * 0.52), (bulge * 0.5, height * 0.43)];
        Skin([.. bag.Where((_, i) => Near || (i != 1 && i != 4)).Select(p => hull.Ring(round, p.Off, p.Y))], _ => Material.Rubber, 60, flip: true);

        Vec3[] Fingers(double off, double depth, double y) => hull.Ring(fingers, i => off - depth * (1 - Math.Sin((double)(i % points) / points * Math.PI)), (_, _) => y); // each is a little arch
        Vec3[][] rows = [Fingers(bulge * 0.76, bulge * 0.1, height * 0.62), Fingers(bulge * 0.68, bulge * 0.3, height * 0.24), Fingers(bulge * 0.45, bulge * 0.25, 0)];
        Skin(Near ? rows : [rows[0], rows[2]], _ => Material.Plastic, 50, last: Material.Underbody, flip: true);
    }

    /// <summary>The tunnel round a fan.</summary>
    /// <param name="radius">Its inside.</param>
    protected void Duct(Vec3 at, double radius, double length, double wall, Material material)
    {
        int n = Kit.Car.ByDetail(10, 16, 26);
        (double Along, double Wall)[] profile = [.. new[] { (0, 0.35), (0.03, 0.8), (0.16, 1), (0.6, 0.72), (1, 0.12), (1, 0), (0.5, 0), (0.1, 0.02) }.Where((_, i) => Near || i % 2 == 0)];
        Vec3[] Ring((double Along, double Wall) p)
        {
            double r = radius + wall * p.Wall;
            return [.. Enumerable.Range(0, n).Select(i => (double)i / n * Math.PI * 2).Select(a => new Vec3(at.X + Math.Sin(a) * r, at.Y + Math.Cos(a) * r, at.Z + length * (0.5 - p.Along)))];
        }
        bool IsInside(int i) => i < profile.Length - 1 && profile[i].Wall < 0.15 && profile[i + 1].Wall < 0.5;
        Skin([.. profile.Select(Ring)], i => IsInside(i) ? Material.Trim : material, 45, wraps: true);
    }

    /// <summary>Rudders behind a duct. They all turn together.</summary>
    /// <param name="places">How far from the middle they stand, as shares of the radius.</param>
    protected void Rudders(string id, Vec3 at, double radius, double[] places, double chord)
    {
        for (int i = 0; i < places.Length; i++)
        {
            double x = at.X + places[i] * radius, h = radius * Math.Sqrt(1 - places[i] * places[i]) * 0.97, z = at.Z + chord * 0.2;
            string rudder = Kit.AddNode(new($"Rudder{id}{i + 1}", Body, at with { X = x }) { Part = "rudder", Joint = Rudderstock, Cycle = HelmBeats(0.45) });
            WingSection Section(double y) => new(new(x, y, z), new(0, 0, -chord), Vec3.Right, 0.09, 0);
            Aerofoil.Draw(Kit, rudder, [Section(at.Y - h), Section(at.Y + h)], (0, 1), Material.Paint);
        }
    }

    protected Drawn Hovering(double mass, double gauge, CarDeck? hold = null) => new(new("cushion", mass) { Gauge = Maths.Fixed(gauge, 3), Hold = hold });
}
