namespace BadMotors.Core;

/// <summary>
/// One cross-section of a round body. The belt is its widest place. `Upper` and `Lower` round the halves above and below it: 2 is an ellipse, more is boxier.
/// </summary>
/// <param name="Sharp">The skin has a corner here instead of running on smoothly.</param>
internal sealed record HullKey(double Z, double Bottom, double Belt, double Top, double HalfWidth, double Upper, double Lower, bool Sharp = false, string? Name = null);

/// <summary>Everything between two sections and two lines of a hull that is cut out of its skin: a window, a door with or without glass, a canopy or a ramp.</summary>
/// <param name="From">The section in front, by name.</param>
/// <param name="To">The section behind it.</param>
/// <param name="Low">The line below, by name.</param>
/// <param name="High">The line above.</param>
internal sealed record HullOpening(string From, string To, string Low, string High)
{
    /// <summary>Its name. A pair gets _L and _R behind it; a window without one gets a number.</summary>
    public string? Name { get; init; }
    /// <summary>1 or -1 for one side only. Without it there's one on each side.</summary>
    public int? Side { get; init; }
    /// <summary>One piece right across the middle.</summary>
    public bool Across { get; init; }
    public HullLid Kind { get; init; }
    /// <summary>The lines between which a door has glass.</summary>
    public (string Low, string High)? Pane { get; init; }
    /// <summary>It slides back instead of swinging.</summary>
    public bool Slides { get; init; }
    /// <summary>Width of the paint round the glass, if it isn't the usual.</summary>
    public double? Frame { get; init; }
    /// <summary>For a flap in the belly: the section where it's hinged, how far it opens, and the section where it meets another flap, with no bar between them.</summary>
    public string? HingedAt { get; init; }
    public double Opens { get; init; }
    public string? Meets { get; init; }
}

internal enum HullLid { Window, Door, Canopy }

/// <summary>What <see cref="RoundHull"/> needs to know about a round body.</summary>
internal sealed record HullPlan
{
    /// <summary>The sections that give it its shape, from the nose back.</summary>
    public required HullKey[] Keys { get; init; }
    /// <summary>Sections in between, for the edges of doors and windows.</summary>
    public (string Name, double Z)[] Cuts { get; init; } = [];
    /// <summary>Lines along the body, from -1 at the keel through 0 at the belt to 1 at the ridge.</summary>
    public (string Name, double At)[] Lines { get; init; } = [("keel", -1), ("belt", 0), ("ridge", 1)];
    /// <summary>The number of strips between each two lines, for the levels of detail: far away, further off, close up.</summary>
    public required int[][] Strips { get; init; }
    /// <summary>The longest stretch without a section, for the same levels.</summary>
    public required double[] Step { get; init; }
    public HullOpening[] Openings { get; init; } = [];
    /// <summary>The stretch with an inside, by the names of two sections.</summary>
    public (string From, string To)? Cabin { get; init; }
    /// <summary>The colour at a height between the lines and a place along the body.</summary>
    public Func<double, double, Material> Paint { get; init; } = (_, _) => Material.Paint;
    public Material Inside { get; init; } = Material.Interior;
    public string Part { get; init; } = "Body";
    public double Frame { get; init; } = 0.05;
    /// <summary>How far a sliding door comes out before it goes back.</summary>
    public double SlideOut { get; init; } = 0.09;
    public double Crease { get; init; } = 38;
    /// <summary>How far beside the middle it lies.</summary>
    public double X { get; init; }
    /// <summary>For an air intake: the front is an opening this deep.</summary>
    public double Mouth { get; init; }
}

/// <summary>
/// A round body such as a fuselage: one closed skin through a row of oval sections, with windows and doors cut out of it afterwards.
/// </summary>
internal sealed class RoundHull
{
    private readonly BodyKit _kit;
    private readonly HullPlan _plan;
    private readonly Mesh _mesh;
    private readonly int _detail;
    /// <summary>Places of all sections, and of all lines.</summary>
    private readonly List<double> _z = [], _t = [];
    private readonly Dictionary<string, int> _line = [];
    private readonly HullKey[] _sections;
    private readonly Dictionary<(long, long, long), int> _known = [];
    private readonly List<Face> _skin = [];
    /// <summary>The faces of the left and of the right side, by section and strip. Squeezed ones are missing.</summary>
    private readonly Face?[][] _left, _right;
    /// <summary>The faces that have an inside.</summary>
    private readonly HashSet<Face> _room = [];

    /// <summary>Edges where the skin gapes. Always 0, or something is wrong.</summary>
    public int OpenEdges { get; }

    public RoundHull(BodyKit kit, HullPlan plan)
    {
        (_kit, _plan, _mesh, _detail) = (kit, plan, kit.Car.Mesh, kit.Car.Detail.Parts);
        PlaceSections();
        PlaceLines();
        _sections = [.. _z.Select(At)];
        _left = PullSide(1);
        _right = PullSide(-1);
        var front = Close(_sections[0], 1);
        Close(_sections[^1], -1);
        OpenEdges = _mesh.Rim(_skin).Count;
        _mesh.Shade(_skin, plan.Crease);
        if (plan.Mouth != 0)
        {
            _skin.AddRange(_mesh.Inset(front, 0.03, plan.Mouth, front[0].Material, Material.Underbody));
            Workshop.Paint(front, Material.Underbody);
        }
        CutOpenings();
    }

    // ---------------------------------------------------------------- shape

    /// <summary>The section at a place along the body: a smooth line through the keys that never overshoots them.</summary>
    public HullKey At(double z)
    {
        var keys = _plan.Keys;
        int i = 0;
        while (i < keys.Length - 2 && z < keys[i + 1].Z) i++;
        HullKey a = keys[i], b = keys[i + 1];
        double h = b.Z - a.Z, t = (z - a.Z) / h, t2 = t * t, t3 = t2 * t;
        double Value(Func<HullKey, double> of) => (2 * t3 - 3 * t2 + 1) * of(a) + (t3 - 2 * t2 + t) * h * Slope(i, of, 1) + (3 * t2 - 2 * t3) * of(b) + (t3 - t2) * h * Slope(i + 1, of, -1);
        return new(z, Value(k => k.Bottom), Value(k => k.Belt), Value(k => k.Top), Value(k => k.HalfWidth), Value(k => k.Upper), Value(k => k.Lower));
    }

    /// <summary>How steep a line is at a key, on one side of it. Where it turns back it's level.</summary>
    private double Slope(int i, Func<HullKey, double> of, int side)
    {
        var keys = _plan.Keys;
        double Between(int j) => (of(keys[j + 1]) - of(keys[j])) / (keys[j + 1].Z - keys[j].Z);
        if (i == 0) return Between(0);
        if (i == keys.Length - 1) return Between(i - 1);
        double before = Between(i - 1), after = Between(i);
        if (keys[i].Sharp) return side < 0 ? before : after;
        return before * after <= 0 ? 0 : 2 * before * after / (before + after);
    }

    /// <summary>A point of a section on one side, at a height between the lines.</summary>
    private static Vec3 PointOf(HullKey s, double t, int side)
    {
        bool low = t < 0;
        double e = low ? s.Lower : s.Upper, a = Math.Abs(t) * Math.PI / 2, c = Math.Abs(t) == 1 ? 0 : Math.Cos(a), q = Math.Sin(a), scale = Math.Pow(Math.Pow(c, e) + Math.Pow(q, e), -1 / e);
        return new(side * s.HalfWidth * c * scale, s.Belt + (low ? s.Bottom - s.Belt : s.Top - s.Belt) * q * scale, s.Z);
    }

    /// <summary>A point on the left of the skin.</summary>
    public Vec3 PointAt(double z, double t) => PointOf(At(z), t, 1);

    private void PlaceSections()
    {
        var wanted = new List<double>();
        foreach (double z in _plan.Keys.Select(k => k.Z).Concat(_plan.Cuts.Select(c => c.Z)).OrderByDescending(z => z)) wanted.Add(z);
        double[] places = [.. wanted.Where((z, i) => i == 0 || wanted[i - 1] - z > 1e-4)];
        _z.Add(places[0]);
        for (int i = 1; i < places.Length; i++)
        {
            int n = (int)Math.Max(1, Maths.Round((places[i - 1] - places[i]) / _plan.Step[_detail]));
            for (int q = 1; q <= n; q++) _z.Add(Maths.Lerp(places[i - 1], places[i], (double)q / n));
        }
    }

    private void PlaceLines()
    {
        var lines = _plan.Lines;
        for (int i = 0; i < lines.Length; i++)
        {
            if (i > 0)
                for (int q = 1, n = _plan.Strips[_detail][i - 1]; q < n; q++) _t.Add(Maths.Lerp(lines[i - 1].At, lines[i].At, (double)q / n));
            _line[lines[i].Name] = _t.Count;
            _t.Add(lines[i].At);
        }
    }

    /// <summary>The number of the section with this name.</summary>
    private int Section(string name)
    {
        double z = _plan.Cuts.Any(c => c.Name == name) ? _plan.Cuts.First(c => c.Name == name).Z : _plan.Keys.First(k => k.Name == name).Z;
        int best = 0;
        for (int i = 1; i < _z.Count; i++)
            if (Math.Abs(_z[i] - z) < Math.Abs(_z[best] - z)) best = i;
        return best;
    }

    // ---------------------------------------------------------------- skin

    private Face? Put(Vec3[] corners, Material material, Vec3 outwards)
    {
        int Vertex(Vec3 p)
        {
            var key = ((long)Maths.Round(p.X * 1e4), (long)Maths.Round(p.Y * 1e4), (long)Maths.Round(p.Z * 1e4));
            if (!_known.TryGetValue(key, out int id)) _known[key] = id = _mesh.Loose(p);
            return id;
        }
        var f = _kit.Car.AddFacing([.. corners.Select(p => Vertex(p with { X = p.X + _plan.X }))], material, outwards);
        if (f is not null) _skin.Add(f);
        return f;
    }

    private Face?[][] PullSide(int side)
    {
        var grid = new Face?[_z.Count - 1][];
        for (int j = 0; j + 1 < _z.Count; j++)
        {
            HullKey a = _sections[j], b = _sections[j + 1];
            grid[j] = new Face?[_t.Count - 1];
            for (int r = 0; r + 1 < _t.Count; r++)
            {
                Vec3[] corners = [PointOf(a, _t[r], side), PointOf(b, _t[r], side), PointOf(b, _t[r + 1], side), PointOf(a, _t[r + 1], side)];
                var middle = (corners[0] + corners[1] + corners[2] + corners[3]) * 0.25;
                grid[j][r] = Put(corners, _plan.Paint((_t[r] + _t[r + 1]) / 2, (_z[j] + _z[j + 1]) / 2), new(middle.X, middle.Y - (a.Belt + b.Belt) / 2, 0));
            }
        }
        return grid;
    }

    private List<Face> Close(HullKey s, int way)
    {
        var made = new List<Face>();
        for (int r = 0; r + 1 < _t.Count; r++)
            if (Put([PointOf(s, _t[r], 1), PointOf(s, _t[r + 1], 1), PointOf(s, _t[r + 1], -1), PointOf(s, _t[r], -1)], _plan.Paint((_t[r] + _t[r + 1]) / 2, s.Z), new(0, 0, way)) is { } f) made.Add(f);
        return made;
    }

    // ---------------------------------------------------------------- openings

    /// <summary>One opening on its way to becoming a part.</summary>
    private sealed class Piece(HullOpening plan, string? name, int[] sides)
    {
        public readonly HullOpening Plan = plan;
        public readonly string? Name = name;
        public readonly int[] Sides = sides;
        public List<Face> Faces = [], Glass = [];
        /// <summary>The door or lid it became, and the part its glass is.</summary>
        public string? Part, Pane;
    }

    private IEnumerable<Piece> Pieces()
    {
        foreach (var o in _plan.Openings)
            if (o.Across) yield return new(o, o.Name, [1, -1]);
            else if (o.Side is { } only) yield return new(o, o.Name, [only]);
            else foreach (int side in CarBuild.BothSides) yield return new(o, o.Name is null ? null : $"{o.Name}_{CarBuild.Letter(side)}", [side]);
    }

    private List<Face> Area(Piece p, string low, string high)
    {
        int from = Section(p.Plan.From), to = Section(p.Plan.To), bottom = _line[low], top = _line[high];
        return [.. p.Sides.SelectMany(side => (side > 0 ? _left : _right)[from..to].SelectMany(strip => strip[bottom..top])).OfType<Face>()];
    }

    private void CutOpenings()
    {
        bool clear = _plan.Cabin is not null && _kit.Car.Detail.Opens;
        if (_plan.Cabin is { } cabin)
            foreach (var side in new[] { _left, _right })
                _room.UnionWith(side[Section(cabin.From)..Section(cabin.To)].SelectMany(strip => strip).OfType<Face>());

        Piece[] pieces = [.. Pieces()];
        foreach (var p in pieces)
        {
            p.Faces = Area(p, p.Plan.Low, p.Plan.High);
            p.Glass = p.Plan.Kind == HullLid.Window ? [.. p.Faces] : p.Plan.Pane is { } pane ? Area(p, pane.Low, pane.High) : [];
        }
        int windows = 0;
        foreach (var p in pieces.Where(p => p.Glass.Count > 0))
        {
            FrameGlass(p, clear);
            p.Pane = p.Plan.Kind == HullLid.Window && p.Name is not null ? p.Name : $"Window_{++windows}";
        }

        var lining = clear ? Line() : null;
        foreach (var p in pieces.Where(p => p.Plan.Kind == HullLid.Door)) CutDoor(p, lining);
        foreach (var p in pieces.Where(p => p.Plan.Kind == HullLid.Canopy))
        {
            CutLid(p, lining);
            if (p.Pane is not null) p.Pane = "Canopy_Glass";
        }
        foreach (var p in pieces)
        {
            if (p.Pane is null) continue;
            _kit.AddNode(new(p.Pane, p.Part ?? _plan.Part, p.Part is null ? Vec3.Zero : _kit.Car.Nodes[p.Part].Pivot) { Part = "window" });
            _kit.Claim(p.Glass, p.Pane);
        }
        foreach (var (face, source) in lining?.Faces ?? []) _kit.Claim([face], source?.Part ?? _plan.Part);
        _kit.Claim(_skin.Where(f => f.Part is null), _plan.Part);
    }

    /// <summary>Paint and rubber round a pane.</summary>
    private void FrameGlass(Piece p, bool clear)
    {
        var glass = p.Glass;
        List<Face> frame = _mesh.Inset(glass, p.Plan.Frame ?? _plan.Frame, 0, glass[0].Material);
        List<Face> rubber = _detail > 0 ? _mesh.Inset(glass, 0.02, _detail > 1 ? 0.014 : 0, Material.Trim, Material.Trim) : [];
        var panes = glass.ToHashSet();
        p.Faces = [.. p.Faces.Where(f => !panes.Contains(f)), .. glass, .. frame, .. rubber];
        foreach (var f in frame.Concat(rubber))
        {
            _skin.Add(f);
            _room.Add(f);
        }
        Workshop.Paint(glass, clear ? Material.Glass : Material.GlassDark);
    }

    private Lining Line()
    {
        Face[] walls = [.. _skin.Where(f => _room.Contains(f) && f.Material != Material.Glass)];
        return _mesh.Line([.. walls.Where(f => f.Normals is not null)], [.. walls.Where(f => f.Normals is null)], 0.04, _plan.Inside, double.PositiveInfinity);
    }

    private void CutDoor(Piece p, Lining? lining)
    {
        int side = p.Sides[0];
        double front = _z[Section(p.Plan.From)], back = _z[Section(p.Plan.To)], way = (front - back) * 0.98, outwards = _plan.SlideOut, far = Maths.Hypot(outwards, way);
        var s = At((front + back) / 2);
        bool slides = p.Plan.Slides;
        p.Part = _kit.AddNode(new(p.Name!, _plan.Part, new(side * s.HalfWidth, s.Belt, slides ? (front + back) / 2 : front - 0.02))
        {
            Part = "door",
            Slide = slides ? new(new(side * outwards / far, 0 / far, -way / far), far) : null,
            Hinge = slides ? null : new(Vec3.Up, -side * 1.25),
        });
        _kit.Claim(p.Faces, p.Part);
        if (CutFree(p, lining) is not { } cut) return;
        _kit.Claim(cut.Fold, p.Part);
        _kit.Claim(cut.Jamb, _plan.Part);
    }

    /// <summary>A canopy over both sides, or a flap in the belly.</summary>
    private void CutLid(Piece p, Lining? lining)
    {
        var plan = p.Plan;
        double back = _z[Section(plan.To)], length = (_z[Section(plan.From)] - back) * 0.8;
        var s = At(back);
        string name = p.Name ?? "Canopy";
        if (plan.HingedAt is { } hinge)
        {
            double z = _z[Section(hinge)];
            _kit.AddNode(new(name, _plan.Part, new(_plan.X, At(z).Bottom, z)) { Part = "ramp", Hinge = new(Vec3.Right, Maths.Fixed(plan.Opens, 4)) });
        }
        else
        {
            double l = Maths.Hypot(0.08, 1);
            _kit.AddNode(new(name, _plan.Part, new(_plan.X, s.Belt + (s.Top - s.Belt) * 0.3, back))
            {
                Part = "canopy",
                Slide = plan.Slides ? new(new(Maths.Fixed(0 / l, 4), Maths.Fixed(0.08 / l, 4), Maths.Fixed(-1 / l, 4)), Maths.Fixed(length, 3)) : null,
                Hinge = plan.Slides ? null : new(Vec3.Right, -0.75),
            });
        }
        p.Part = name;
        _kit.Claim(p.Faces, name);
        if (CutFree(p, lining) is not { } cut) return;
        _kit.Claim(cut.Fold, name);
        var jamb = cut.Jamb;
        if (plan.Meets is { } meets)
        {
            double z = _z[Section(meets)];
            var bar = jamb.Where(f => f.Corners.All(v => Math.Abs(_mesh.Points[v].Z - z) < 0.06)).ToHashSet();
            _mesh.Faces.RemoveAll(bar.Contains);
            jamb = [.. jamb.Where(f => !bar.Contains(f))];
        }
        _kit.Claim(jamb, _plan.Part);
    }

    private PanelCut? CutFree(Piece p, Lining? lining)
    {
        if (_detail == 0) return null;
        return _mesh.Cut(p.Faces, 0.006, lining is null ? 0.01 : 0.04, lining is null ? 0.015 : 0.04, Material.Trim, Material.Trim, lining?.TwinOf);
    }
}
