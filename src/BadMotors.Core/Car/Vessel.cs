namespace BadMotors.Core;

/// <summary>One of the long lines that make a hull: an edge that runs from the stern to the bow.</summary>
/// <param name="Stern">Where it begins, as Z.</param>
/// <param name="Bow">Where it ends.</param>
/// <param name="Height">Its height at t, from 0 at the stern to 1 at the bow.</param>
/// <param name="HalfWidth">How far it is from the middle at t.</param>
/// <param name="Below">What the strip below it is painted with.</param>
internal sealed record HullLine(double Stern, double Bow, Func<double, double> Height, Func<double, double> HalfWidth, Material Below = Material.Antifoul)
{
    public double AlongAt(double z) => Maths.Clamp((z - Stern) / (Bow - Stern), 0, 1);
    public double PlaceAt(double t) => Maths.Lerp(Stern, Bow, t);
}

/// <summary>A deck from the end of the one behind it up to `To`. Level with the rail it's flush; a lower one has walls round it.</summary>
/// <param name="Height">Its height at a place along the ship.</param>
/// <param name="Camber">How much higher it is in the middle, as a share of its half width.</param>
internal sealed record ShipDeck(double To, Func<double, double> Height, Material Material, double Camber = 0.02);

internal sealed record VesselPlan
{
    /// <summary>From the rail down to the keel, where the width is 0.</summary>
    public required HullLine[] Lines { get; init; }
    /// <summary>From the stern to the bow.</summary>
    public required ShipDeck[] Decks { get; init; }
    /// <summary>Places where the rail bends sharply.</summary>
    public double[] Cuts { get; init; } = [];
    /// <summary>Width of the rail's top.</summary>
    public double Rail { get; init; } = 0.1;
    public Material RailMaterial { get; init; } = Material.Paint2;
    /// <summary>The inside of the bulwark.</summary>
    public Material Wall { get; init; } = Material.Paint2;
    public double Crease { get; init; } = 32;
}

/// <summary>
/// A ship's hull: one closed skin from a few long lines, with the inside of the bulwark and the decks in one piece with it. y = 0 is the water, the bow points to +Z and z = 0 is the middle.
/// If the top line is still wide at its end, the bow is cut off square like the stern, for a ramp.
/// </summary>
internal sealed class Vessel
{
    private const double Nowhere = 9; // a height above any rail

    private readonly BodyKit _kit;
    private readonly Mesh _mesh;
    private readonly VesselPlan _plan;
    private readonly HullLine[] _lines;
    private readonly HullLine _top;
    private readonly bool _blunt;
    /// <summary>The hull's stations, from 0 at the stern to 1 at the bow.</summary>
    private readonly double[] _stations;
    /// <summary>The outside: per station one point for each line.</summary>
    private readonly Vec3[][] _outside;
    /// <summary>The inner edge of the rail.</summary>
    private readonly List<Vec3> _inner = [];
    /// <summary>The station where the inner edges of both sides meet.</summary>
    private int _meeting;
    private readonly List<Face> _skin = [];

    public int OpenEdges { get; }
    /// <summary>A simple shape for physics: five corners a side, seen from above.</summary>
    public Hull Shape { get; }

    public Vessel(BodyKit kit, VesselPlan plan)
    {
        (_kit, _mesh, _plan, _lines, _top) = (kit, kit.Car.Mesh, plan, plan.Lines, plan.Lines[0]);
        _blunt = _top.HalfWidth(1) > 0.01;
        _stations = FindStations();
        _outside = [.. _stations.Select(t => _lines.Select(l => new Vec3(t == 1 && !_blunt ? 0 : l.HalfWidth(t), l.Height(t), l.PlaceAt(t))).ToArray())];
        DrawOutside();
        FindInnerEdge();
        DrawInside();
        OpenEdges = _mesh.Rim(_skin).Count;
        _mesh.Shade(_skin, plan.Crease);
        kit.Claim(_skin, "Body");
        Shape = MakeShape();
    }

    // ---------------------------------------------------------------- measures

    /// <summary>
    /// How wide a line is at t, as a share of its greatest width.
    /// </summary>
    /// <param name="stern">The share that's left at the stern.</param>
    /// <param name="sternFrom">Where the stern begins to narrow.</param>
    /// <param name="bowFrom">Where the bow does.</param>
    /// <param name="fullness">High for a full bow, low for a fine one.</param>
    /// <param name="round">A round stern.</param>
    public static Func<double, double> Outline(double stern = 1, double sternFrom = 0.3, double bowFrom = 0.5, double fullness = 2, bool round = false) => t =>
    {
        double v = Maths.Clamp(1 - t / sternFrom, 0, 1), u = Maths.Clamp((t - bowFrom) / (1 - bowFrom), 0, 1);
        return (stern + (1 - stern) * (round ? Math.Sqrt(1 - v * v) : 1 - v * v)) * Math.Pow(1 - Math.Pow(u, fullness), fullness > 2 ? 0.75 : 1);
    };

    /// <summary>The sweep of a deck line: lowest at `at`, rising to both ends.</summary>
    public static Func<double, double> Sheer(double low, double stern, double bow, double at = 0.35) =>
        t => t < at ? Maths.Lerp(low, stern, Math.Pow(1 - t / at, 2)) : Maths.Lerp(low, bow, Math.Pow((t - at) / (1 - at), 2));

    /// <summary>How high the rail is.</summary>
    public double Rail(double z) => _top.Height(_top.AlongAt(z));

    /// <summary>How far the hull reaches to the side at a point.</summary>
    public double Half(double z, double y)
    {
        (double Y, double Width)[] q = [.. _lines.Select(l => (l.Height(l.AlongAt(z)), z > l.Bow || z < l.Stern ? 0 : l.HalfWidth(l.AlongAt(z))))];
        if (y >= q[0].Y) return q[0].Width;
        for (int i = 0; i + 1 < q.Length; i++)
            if (y >= q[i + 1].Y) return Maths.Lerp(q[i + 1].Width, q[i].Width, Share(y, q[i + 1].Y, q[i].Y));
        return 0;
    }

    /// <summary>How far the rail is from the middle.</summary>
    public double Half(double z) => Half(z, Nowhere);

    /// <summary>A point of the skin, or `off` metres outside it.</summary>
    public Vec3 Skin(int side, double z, double y, double off = 0) => new(side * (Half(z, y) + off), y, z);

    /// <summary>How high you stand there.</summary>
    public double Deck(double z) => Math.Min(Rail(z), DeckAt(z).Height(z));

    /// <summary>
    /// Points along a line, from the stern to the bow, `off` metres outside it. Without a count there's one at each of the hull's own stations, so they follow the skin at every level of detail.
    /// </summary>
    public Vec3[] Along(int line, int count, double off = 0, double from = 0, double to = 1)
    {
        var l = _lines[line];
        double Width(double t) => t >= 1 && !_blunt ? 0 : l.HalfWidth(t);
        return [.. (count != 0 ? Enumerable.Range(0, count + 1).Select(i => Maths.Lerp(from, to, (double)i / count)) : _stations).Select(t =>
        {
            const double step = 0.01;
            double before = Math.Max(0, t - step), after = Math.Min(1, t + step), dx = Width(after) - Width(before), dz = (after - before) * (l.Bow - l.Stern), length = Maths.Hypot(dx, dz);
            return new Vec3(l.HalfWidth(t) + dz / length * off, l.Height(t), l.PlaceAt(t) - dx / length * off);
        })];
    }

    private ShipDeck DeckAt(double z) => _plan.Decks.FirstOrDefault(d => z < d.To) ?? _plan.Decks[^1];

    private static double Share(double y, double low, double high) => (y - low) / (high - low is not 0 and var range ? range : 1);

    // ---------------------------------------------------------------- skin

    private double[] FindStations()
    {
        int n = _kit.Car.ByDetail(8, 13, 22);
        double[] edges = [.. _plan.Decks[..^1].Select(d => d.To).Concat(_plan.Cuts).Select(_top.AlongAt)];
        // Closer together at both ends, and out of the way of the edges.
        var even = Enumerable.Range(0, n + 1).Select(i => Maths.Lerp((double)i / n, 0.5 - 0.5 * Math.Cos((double)i / n * Math.PI), 0.55));
        return [.. even.Where(t => t == 0 || t == 1 || !edges.Any(e => Math.Abs(e - t) < 0.3 / n)).Concat(edges).Order()];
    }

    /// <summary>Adds a face to the skin and tells whether it had to be turned round.</summary>
    private bool Put(IEnumerable<Vec3> corners, Material material, Vec3? outwards, FaceTag? tag = null)
    {
        if (_mesh.Add([.. corners.Select(_mesh.Weld)], material, tag ?? FaceTag.Plain) is not { } f) return false;
        bool turned = outwards is { } way && Vec3.Dot(_mesh.AreaNormal(f), way) < 0;
        if (turned) f.Flip();
        _skin.Add(f);
        return turned;
    }

    private void DrawOutside()
    {
        int last = _stations.Length - 1;
        foreach (int side in CarBuild.BothSides)
            for (int i = 0; i < last; i++)
                for (int r = 0; r + 1 < _lines.Length; r++)
                    Put(new[] { _outside[i][r], _outside[i + 1][r], _outside[i + 1][r + 1], _outside[i][r + 1] }.Select(p => p.OnSide(side)), _lines[r].Below, new(side, r + 2 == _lines.Length ? -1 : 0, 0), new(Side: side, Chart: Chart.Side));
        (int, int)[] ends = _blunt ? [(0, -1), (last, 1)] : [(0, -1)];
        for (int r = 0; r + 1 < _lines.Length; r++)
            foreach (var (i, way) in ends)
            {
                Vec3 a = _outside[i][r], b = _outside[i][r + 1];
                Put([a, a.OnSide(-1), b.OnSide(-1), b], _lines[r].Below, new(0, 0, way));
            }
    }

    /// <summary>The rail's inner edge lies one rail's width further in, square to the outer one.</summary>
    private void FindInnerEdge()
    {
        int last = _stations.Length - 1;
        double width = _plan.Rail;
        _meeting = last;
        for (int i = 0; i <= last; i++)
        {
            Vec3 a = _outside[Math.Max(0, i - 1)][0], b = _outside[Math.Min(last, i + 1)][0], p = _outside[i][0];
            double length = Maths.Hypot(b.X - a.X, b.Z - a.Z), outX = (b.Z - a.Z) / length, outZ = -(b.X - a.X) / length;
            bool square = i == 0 || (_blunt && i == last);
            double z = square ? p.Z + (i != 0 ? -width : width) : p.Z - outZ * width, x = p.X - (square ? 1 : outX) * width;
            if (x > 0.02 && (i == 0 || z > _inner[i - 1].Z)) _inner.Add(new(x, Rail(z), z));
            else if (i > last / 2.0) // the bow: here the two sides meet
            {
                _meeting = i;
                double tip = Math.Max(Math.Min(z, _top.Bow - width), _inner[i - 1].Z + 0.02);
                _inner.Add(new(0, Rail(tip), tip));
                break;
            }
            else _inner.Add(new(Math.Max(0.03, x), Rail(z), Math.Max(z, i == 0 ? double.NaN : _inner[i - 1].Z + 0.001)));
        }
        while (_inner.Count <= last) _inner.Add(_inner[_meeting]);
    }

    /// <summary>Where the stem or the stern stands at a height. A deck must not reach past it.</summary>
    private double PostAt(double y, bool bow)
    {
        (double Y, double Z)[] q = [.. _lines.Select(l => (l.Height(bow ? 1 : 0), bow ? l.Bow : l.Stern))];
        for (int i = 0; i + 1 < q.Length; i++)
            if (y <= q[i].Y && y >= q[i + 1].Y) return Maths.Lerp(q[i + 1].Z, q[i].Z, Share(y, q[i + 1].Y, q[i].Y));
        return q[0].Z;
    }

    /// <summary>The edge of a deck at a station, straight below the inner edge of the rail.</summary>
    private Vec3 Foot(int i, ShipDeck deck)
    {
        int last = _stations.Length - 1;
        var (x, y, z) = _inner[i];
        double h = Math.Min(y, deck.Height(z));
        if (h > y - 0.02) return _inner[i];
        double back = PostAt(h, false) + 0.05, front = PostAt(h, true) - 0.05, wide = Math.Min(x, Half(z, h) - 0.04);
        return z > front || z < back || (wide < 0.03 && i > 0 && i < last) ? new(0, h, i > last / 2.0 ? front : back) : new(Math.Max(0, wide), h, z);
    }

    private static Vec3 Middle(Vec3 foot, ShipDeck deck) => new(0, foot.Y + deck.Camber * foot.X, foot.Z);

    private void DrawInside()
    {
        int last = _stations.Length - 1;
        var (rail, wall) = (_plan.RailMaterial, _plan.Wall);
        ShipDeck[] over = [.. Enumerable.Range(0, last).Select(i => DeckAt(Maths.Lerp(_outside[i][0].Z, _outside[i + 1][0].Z, 0.5)))];
        foreach (int side in CarBuild.BothSides)
        {
            bool PutHere(Material material, Vec3? outwards, params IEnumerable<Vec3> corners) => Put(corners.Select(p => p.OnSide(side)), material, outwards);
            for (int i = 0; i < last; i++)
            {
                PutHere(rail, Vec3.Up, _outside[i][0], _outside[i + 1][0], _inner[i + 1], _inner[i]);
                if (i >= _meeting) continue;
                var deck = over[i];
                Vec3 a = Foot(i, deck), b = Foot(i + 1, deck);
                PutHere(wall, new(-side, 0, 0), _inner[i], _inner[i + 1], b, a);
                PutHere(deck.Material, Vec3.Up, a, b, Middle(b, deck), Middle(a, deck));
                if (i + 1 >= _meeting || over[i + 1] == deck) continue;
                // a step up or down to the next deck
                var next = over[i + 1];
                var c = Foot(i + 1, next);
                bool turned = PutHere(wall, new(0, 0, c.Y > b.Y ? -1 : 1), b, c, Middle(c, next), Middle(b, deck));
                if (turned) PutHere(wall, null, b, c, _inner[i + 1]);
                else PutHere(wall, null, _inner[i + 1], c, b);
            }
        }
        DrawEnd(0, over[0], 1);
        if (_blunt) DrawEnd(last, over[last - 1], -1);
    }

    /// <summary>The rail and the bulwark across a square end.</summary>
    private void DrawEnd(int i, ShipDeck deck, int way)
    {
        Vec3 foot = Foot(i, deck), outer = _outside[i][0], inner = _inner[i];
        bool walled = foot != inner;
        IEnumerable<Vec3> top = [outer, outer.OnSide(-1), inner.OnSide(-1)];
        Put(walled ? [.. top, inner] : [.. top, Middle(inner, deck), inner], _plan.RailMaterial, Vec3.Up);
        if (walled) Put([inner, inner.OnSide(-1), foot.OnSide(-1), Middle(foot, deck), foot], _plan.Wall, new(0, 0, way));
    }

    // ---------------------------------------------------------------- physics

    private Hull MakeShape()
    {
        double Wide(double z) => _top.HalfWidth(_top.AlongAt(z));
        double[] places = [_top.Stern, .. new[] { 0.35, 0.75 }.Select(_top.PlaceAt), .. _blunt ? [_top.Bow] : Array.Empty<double>()];
        (double X, double Z)[] ring = [.. places.Select(z => (Wide(z), z)), (0, _top.Bow), .. places.Reverse().Select(z => (-Wide(z), z))];
        double low = _lines[^1].Height(0.3), high = Rail(0);
        int n = ring.Length;
        var indices = new List<int>();
        for (int i = 0; i < n; i++)
        {
            int j = (i + 1) % n;
            indices.AddRange([i, i + n, j + n, i, j + n, j]);
            if (i > 0 && i + 1 < n) indices.AddRange([0, i, i + 1, n, n + i + 1, n + i]);
        }
        return new([.. new[] { low, high }.SelectMany(y => ring.SelectMany(p => new[] { (float)p.X, (float)y, (float)p.Z }))], [.. indices.Select(i => (ushort)i)]);
    }
}
