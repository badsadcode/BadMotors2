namespace BadMotors.Core;

/// <summary>What one side of a bay is. A gate is a door without glass; `End` only tells the colour of an end wall.</summary>
internal enum BayKind { Wall, Window, Door, Gate, Vent, Gap, End }

internal enum BayDoors { Slide, Hinged, Pair }

/// <summary>An opening for a wheel in the lowest row of a bay. The well behind it reaches up to `Inner` from the middle.</summary>
internal sealed record BayArch(double Z, double Y, double Radius, double Inner);

/// <summary>A stretch of a body with the same thing from top to bottom.</summary>
internal sealed record Bay(double Length, BayKind Left, BayKind Right)
{
    public Bay(double length, BayKind kind = BayKind.Wall) : this(length, kind, kind) { }
    /// <summary>Width at its front edge, as a share of the full width.</summary>
    public double Scale { get; init; } = 1;
    public BayArch? Arch { get; init; }
    /// <summary>Depth of a luggage hold behind the lowest row. The flap over it is the caller's.</summary>
    public double Hold { get; init; }
    /// <summary>Its window is one pane with the one before it.</summary>
    public bool Joined { get; init; }

    /// <summary>`n` equal bays that share a length.</summary>
    public static IEnumerable<Bay> Row(int n, double length, BayKind left, BayKind right) => Enumerable.Range(0, n).Select(_ => new Bay(length / n, left, right));
    public static IEnumerable<Bay> Row(int n, double length, BayKind kind) => Row(n, length, kind, kind);

    public BayKind On(int side) => side > 0 ? Left : Right;
}

/// <summary>The front or the back of a body.</summary>
internal sealed record EndWall
{
    /// <summary>Where it's divided, from -1 on the right to 1 on the left.</summary>
    public double[] Cuts { get; init; } = [-1, 1];
    /// <summary>Which of its cells have a window. Cells in the same group share a pane.</summary>
    public int[][] Windows { get; init; } = [];
    /// <summary>Its own rows of glass, if they aren't the same as at the sides.</summary>
    public (int From, int To)? Rows { get; init; }
    /// <summary>How far the middle stands out.</summary>
    public double Bow { get; init; }
    /// <summary>How far each point of the profile leans back.</summary>
    public Func<int, double>? Rake { get; init; }
    public double Scale { get; init; } = 1;
    public Material? Material { get; init; }
    /// <summary>A hole to walk through instead of windows.</summary>
    public bool Open { get; init; }
}

/// <summary>What a body of bays looks like.</summary>
internal sealed record BayPlan
{
    /// <summary>The front end, as Z.</summary>
    public required double Front { get; init; }
    /// <summary>The cross-section: half width and height, from the sill up to the ridge.</summary>
    public required (double X, double Y)[] Profile { get; init; }
    /// <summary>The rows with glass, as indices into the profile.</summary>
    public required (int From, int To) Windows { get; init; }
    /// <summary>The same for doors, if theirs is taller.</summary>
    public (int From, int To)? DoorWindows { get; init; }
    public required IReadOnlyList<Bay> Bays { get; init; }
    public EndWall Nose { get; init; } = new();
    public EndWall Tail { get; init; } = new();
    public required Func<int, BayKind, Material> Paint { get; init; }
    /// <summary>True when there's something to see behind the glass.</summary>
    public bool Lined { get; init; }
    public Material Inside { get; init; } = Material.Interior;
    /// <summary>Width of the frame round a window.</summary>
    public double Frame { get; init; } = 0.07;
    /// <summary>Goes into the names of doors and windows.</summary>
    public string Name { get; init; } = "";
    public BayDoors Doors { get; init; }
    /// <summary>How far a sliding door comes out before it slides.</summary>
    public double DoorPop { get; init; } = 0.07;
    /// <summary>The lowest row of a door.</summary>
    public int DoorRow { get; init; }
    public double Crease { get; init; } = 34;
}

/// <summary>
/// A body of bays, for motorhomes and buses: one closed skin from a cross-section and a row of bays, then windows and doors cut out of it.
/// Same idea as the car, only straighter. The inside is the skin's own inside, so there are no gaps to look through.
/// </summary>
internal sealed class BayBody
{
    /// <summary>One thing that's cut out: a window, a door, a vent, or just a piece of wall. `Side` is 0 at the ends.</summary>
    private sealed class Cell(BayKind kind, int bay, int side)
    {
        public readonly BayKind Kind = kind;
        public readonly int Bay = bay, Side = side;
        public readonly List<Face> Faces = [], Glass = [];
        public string? Pane, Door;
        public bool IsDoor => Kind is BayKind.Door or BayKind.Gate;
    }

    /// <summary>The panes of the windows on a side.</summary>
    public IEnumerable<IReadOnlyList<Face>> WindowsOn(int side) => _cells.Where(c => c.Side == side && c.Kind == BayKind.Window).Select(c => c.Glass);

    private readonly BodyKit _kit;
    private readonly Workshop _car;
    private readonly Mesh _mesh;
    private readonly BayPlan _plan;
    private readonly int _bays, _rows;
    private readonly double[] _edges, _scale;
    private readonly Dictionary<(double, double, double), int> _known = [];
    private readonly List<Face> _skin = [];
    private readonly List<Cell> _cells = [];
    private readonly List<(Face Face, double Depth)> _holds = [];

    /// <summary>Edges of the skin that only one face has. Every opening for a wheel leaves some.</summary>
    public int OpenEdges { get; }
    /// <summary>Where the bays begin and end, as Z, from the front.</summary>
    public IReadOnlyList<double> Edges => _edges;

    public BayBody(BodyKit kit, BayPlan plan)
    {
        (_kit, _car, _mesh, _plan) = (kit, kit.Car, kit.Car.Mesh, plan);
        (_bays, _rows) = (plan.Bays.Count, plan.Profile.Length);
        _edges = new double[_bays + 1];
        _edges[0] = plan.Front;
        for (int i = 0; i < _bays; i++) _edges[i + 1] = _edges[i] - plan.Bays[i].Length;
        _scale = [.. plan.Bays.Select(b => b.Scale), plan.Tail.Scale];

        MakeSides();
        MakeEnd(plan.Nose, 0, 1);
        MakeEnd(plan.Tail, _bays, -1);
        OpenEdges = _mesh.Rim(_skin).Count;
        _mesh.Shade(_skin, plan.Crease);
        CutOut();
    }

    // ---------------------------------------------------------------- skin

    private int Id(Vec3 p)
    {
        var key = (Maths.Round(p.X * 1e4), Maths.Round(p.Y * 1e4), Maths.Round(p.Z * 1e4));
        if (!_known.TryGetValue(key, out int id)) _known[key] = id = _mesh.Loose(p);
        return id;
    }

    /// <summary>A point of the skin. A nose that leans back further than its first bay is long pushes the next bays along, and so does a tail.</summary>
    private Vec3 At(int edge, int row, int side)
    {
        double nose = _edges[0] - (_plan.Nose.Rake?.Invoke(row) ?? 0), tail = _edges[_bays] + (_plan.Tail.Rake?.Invoke(row) ?? 0);
        double z = edge == 0 ? nose : edge == _bays ? tail : Math.Max(Math.Min(_edges[edge], nose - 0.02 * edge), tail + 0.02 * (_bays - edge));
        return new(side * _plan.Profile[row].X * _scale[edge], _plan.Profile[row].Y, z);
    }

    private Face? Put(IEnumerable<Vec3> corners, Material material, Vec3 outwards, Cell? cell = null)
    {
        if (_car.AddFacing([.. corners.Select(Id)], material, outwards) is not { } f) return null;
        _skin.Add(f);
        cell?.Faces.Add(f);
        return f;
    }

    private void MakeSides()
    {
        double middle = (_plan.Profile[0].Y + _plan.Profile[_plan.Windows.To].Y) / 2;
        for (int i = 0; i < _bays; i++)
        {
            var bay = _plan.Bays[i];
            foreach (int side in CarBuild.BothSides)
            {
                var kind = bay.On(side);
                var before = bay.Joined && kind == BayKind.Window ? _cells.FindLast(c => c.Side == side) : null;
                var cell = before?.Kind == BayKind.Window ? before : new Cell(kind, i, side);
                if (cell != before) _cells.Add(cell);
                var glass = kind == BayKind.Door ? _plan.DoorWindows ?? _plan.Windows : _plan.Windows;
                if (bay.Arch is { } arch) MakeArch(i, side, arch);
                for (int r = bay.Arch is null ? 0 : 1; r + 1 < _rows; r++)
                {
                    Vec3 a = At(i, r, side), b = At(i + 1, r, side), c = At(i + 1, r + 1, side), e = At(i, r + 1, side), centre = (a + b + c + e) * 0.25;
                    var f = Put([a, b, c, e], _plan.Paint(r, kind), new(centre.X, centre.Y - middle, 0), r >= _plan.DoorRow && r < _plan.Windows.To ? cell : null);
                    if (f is null) continue;
                    if (r == 0 && bay.Hold != 0) _holds.Add((f, bay.Hold));
                    if (r >= glass.From && r < glass.To && (kind is BayKind.Window or BayKind.Door or BayKind.Vent)) cell.Glass.Add(f);
                }
            }
            if (bay.Arch is null) Put([At(i, 0, 1), At(i + 1, 0, 1), At(i + 1, 0, -1), At(i, 0, -1)], Material.Underbody, -Vec3.Up);
        }
    }

    /// <summary>The lowest row of a bay with a wheel in it: the panel round the opening, the well behind it, and its share of the floor.</summary>
    private void MakeArch(int i, int side, BayArch arch)
    {
        int n = _kit.Detail switch { 0 => 4, 1 => 6, _ => 10 }, half = n / 2;
        double sill = _plan.Profile[0].Y, start = Math.Asin(Math.Max(-0.9, Math.Min(0.9, (sill - arch.Y) / arch.Radius)));
        double Wide(double y) => _plan.Profile[0].X + (_plan.Profile[1].X - _plan.Profile[0].X) * ((y - sill) / (_plan.Profile[1].Y - sill));
        Side[] arc = [.. Enumerable.Range(0, n + 1).Select(q =>
        {
            double a = start + (Math.PI - 2 * start) * ((double)q / n);
            return new Side(arch.Z + Math.Cos(a) * arch.Radius, q == 0 || q == n ? sill : arch.Y + Math.Sin(a) * arch.Radius);
        })];
        Vec3 Outer(int q) => arc[q].At(side * Wide(arc[q].Y));
        Vec3 Inner(int q) => arc[q].At(side * arch.Inner);

        Vec3 lowFront = At(i, 0, side), lowBack = At(i + 1, 0, side), topFront = At(i, 1, side), topBack = At(i + 1, 1, side), sideways = new(side, 0, 0);
        var paint = _plan.Paint(0, BayKind.Wall);
        // Hung low, the opening widens before it narrows: up to `low` its edge is joined to the bottom corner, from there to the top one.
        bool IsPast(int q) => (topFront.Z - arc[q].Z) * (arc[q + 1].Y - arc[q].Y) - (topFront.Y - arc[q].Y) * (arc[q + 1].Z - arc[q].Z) > 1e-4;
        int low = 0;
        while (low < half && !IsPast(low)) low++;
        Put([lowFront, Outer(low), topFront], paint, sideways);
        Put([lowBack, Outer(n - low), topBack], paint, sideways);
        Put([topFront, Outer(half), topBack], paint, sideways);
        for (int q = 0; q < n; q++)
        {
            Put([Outer(q), Outer(q + 1), q < low ? lowFront : q < half ? topFront : q < n - low ? topBack : lowBack], paint, sideways);
            var middle = Side.Mix(arc[q], arc[q + 1], 0.5);
            Put([Outer(q), Outer(q + 1), Inner(q + 1), Inner(q)], Material.Underbody, new(0, arch.Y - middle.Y, arch.Z - middle.Z));
        }
        Put(arc.Select((_, q) => Inner(q)), Material.Underbody, sideways);
        if (side < 0) return;
        foreach (var (corner, q) in new[] { (lowFront, 0), (lowBack, n) })
            Put([corner, corner.OnSide(-1), Outer(q).OnSide(-1), Inner(q).OnSide(-1), Inner(q), Outer(q)], Material.Underbody, -Vec3.Up);
        Put([Inner(0), Inner(0).OnSide(-1), Inner(n).OnSide(-1), Inner(n)], Material.Underbody, -Vec3.Up);
    }

    private void MakeEnd(EndWall end, int edge, int way)
    {
        double bow = end.Bow != 0 ? end.Bow : end.Cuts.Length > 2 ? 0.002 : 0;
        Vec3 Point(double across, int r)
        {
            var p = At(edge, r, 1);
            return new(across * p.X, p.Y, p.Z + way * bow * (1 - across * across) * (_plan.Profile[r].X / _plan.Profile[1].X));
        }

        var rows = end.Rows ?? _plan.Windows;
        var shared = new Dictionary<int[], Cell>();
        for (int c = 0; c + 1 < end.Cuts.Length; c++)
        {
            var group = end.Windows.FirstOrDefault(g => g.Contains(c));
            Cell? cell = null;
            if (group is null || !shared.TryGetValue(group, out cell))
            {
                _cells.Add(cell = new(group is null ? BayKind.Wall : end.Open ? BayKind.Gap : BayKind.Window, edge, 0));
                if (group is not null) shared[group] = cell;
            }
            for (int r = 0; r + 1 < _rows; r++)
            {
                double a = end.Cuts[c], b = end.Cuts[c + 1];
                var f = Put([Point(a, r), Point(b, r), Point(b, r + 1), Point(a, r + 1)], end.Material ?? _plan.Paint(r, BayKind.End), new(0, 0.02, way), cell);
                if (f is not null && cell.Kind != BayKind.Wall && r >= rows.From && r < rows.To) cell.Glass.Add(f);
            }
        }
        if (end.Cuts.Length > 2) Put(end.Cuts.Select(c => Point(c, 0)), Material.Underbody, -Vec3.Up); // the bow's own bit of floor
    }

    // ---------------------------------------------------------------- windows and doors

    private void CutOut()
    {
        bool clear = _plan.Lined && _car.Detail.Opens; // you only see through the glass where there's an inside
        CutWindows(clear);

        // At first a hold is cut like a window, so that the lining stops at its edge. Only then it gets its depth.
        var dug = new HashSet<Face>();
        if (clear)
            foreach (var (f, _) in _holds)
            {
                _skin.AddRange(_mesh.Inset([f], 0.05, 0, f.Material));
                _skin.AddRange(_mesh.Inset([f], 0.02, 0.018, Material.Trim, Material.Trim));
                f.Material = Material.Underbody;
                dug.Add(f);
            }
        Lining? lining = null;
        if (clear)
        {
            var walls = _skin.Where(f => f.Material != Material.Glass && !dug.Contains(f)).ToList();
            lining = _mesh.Line([.. walls.Where(f => f.Normals is not null)], [.. walls.Where(f => f.Normals is null)], 0.045, Material.Interior, double.PositiveInfinity);
            foreach (var (f, depth) in _holds) _mesh.Inset([f], 0, depth, Material.Underbody, Material.Underbody);
            var gone = _cells.Where(c => c.Kind == BayKind.Gap).SelectMany(c => c.Glass).ToHashSet();
            if (gone.Count > 0) _mesh.Faces.RemoveAll(gone.Contains);
        }

        CutDoors(lining);
        foreach (var c in _cells)
            if (c.Pane is not null)
            {
                _kit.AddNode(new(c.Pane, c.Door ?? "Body", c.Door is null ? Vec3.Zero : _car.Nodes[c.Door].Pivot) { Part = "window" });
                _kit.Claim(c.Glass, c.Pane);
            }
        if (lining is null) return;
        foreach (var (f, source) in lining.Faces)
        {
            f.Part = source?.Part ?? _kit.Root;
            if (source?.Material != Material.Underbody) f.Material = _plan.Inside;
        }
    }

    private void CutWindows(bool clear)
    {
        int count = 0;
        foreach (var c in _cells.Where(c => c.Glass.Count > 0))
        {
            bool vent = c.Kind == BayKind.Vent;
            double frame = vent ? _plan.Frame * 0.8 : _plan.Frame;
            List<Face> strips = _mesh.Inset(c.Glass, frame, 0, c.Glass[0].Material);
            if (_kit.Detail > 0) strips.AddRange(_mesh.Inset(c.Glass, 0.022, _kit.Detail > 1 && !vent ? 0.018 : 0, Material.Trim, Material.Trim));
            c.Faces.AddRange(strips);
            _skin.AddRange(strips);
            CarBuild.Paint(c.Glass, vent || (c.Kind == BayKind.Gap && !clear) ? Material.Trim : clear ? Material.Glass : Material.GlassDark);
            if (vent && _kit.Detail > 1) Slats(c, frame);
            if (!vent && c.Kind != BayKind.Gap) c.Pane = $"Window{_plan.Name}_{++count}";
        }
    }

    private void CutDoors(Lining? lining)
    {
        int count = 0;
        bool pairs = _plan.Doors == BayDoors.Pair; // two leaves that part in the middle and swing out
        foreach (var c in _cells.Where(c => c.IsDoor))
        {
            double front = _edges[c.Bay], back = _edges[c.Bay + 1], width = front - back, x = c.Side * _plan.Profile[1].X, y = _plan.Profile[_plan.DoorRow].Y;
            int leaf = IsDoor(c.Bay - 1, c.Side) && !IsDoor(c.Bay + 1, c.Side) ? -1 : 1; // of two leaves the rear one goes back
            string part = c.Door = $"Door{_plan.Name}_{++count}{CarBuild.Letter(c.Side)}";
            if (_plan.Doors == BayDoors.Slide)
            {
                double way = Maths.Hypot(_plan.DoorPop, width * 0.94);
                _kit.AddNode(new(part, "Body", new(x, y, (front + back) / 2)) { Part = "door", Slide = new(new(c.Side * _plan.DoorPop / way, 0, leaf * width * 0.94 / way), way) });
            }
            else
                _kit.AddNode(new(part, "Body", new(x, y, pairs && leaf < 0 ? back + 0.02 : front - 0.02)) { Part = "door", Hinge = new(Vec3.Up, -c.Side * (pairs ? leaf * 1.45 : 1.3)) });

            _kit.Claim(c.Faces, part);
            if (_kit.Detail == 0) continue;
            var cut = _mesh.Cut(c.Faces, 0.006, lining is null ? 0.01 : 0.045, lining is null ? 0.015 : 0.045, Material.Trim, Material.Trim, lining?.TwinOf);
            _kit.Claim(cut.Fold, part);
            _kit.Claim(cut.Jamb, "Body");
            double meeting = leaf > 0 ? back : front;
            if (pairs) _kit.Claim(cut.Jamb.Where(f => f.Corners.All(v => Math.Abs(_mesh.Points[v].Z - meeting) < 0.03)), part);
        }
    }

    private bool IsDoor(int bay, int side) => bay >= 0 && bay < _bays && (_plan.Bays[bay].On(side) is BayKind.Door or BayKind.Gate);

    /// <summary>Slats over a vent.</summary>
    private void Slats(Cell c, double frame)
    {
        var (low, high) = (_plan.Profile[_plan.Windows.From], _plan.Profile[_plan.Windows.To]);
        double y0 = low.Y + frame + 0.03, y1 = high.Y - frame - 0.03, x = Math.Min(low.X, high.X) * c.Side, front = _edges[c.Bay], back = _edges[c.Bay + 1];
        int n = Math.Max(2, (int)Maths.Round((y1 - y0) / 0.14));
        for (int i = 0; i < n; i++) _kit.Box("Body", new(x - c.Side * 0.004, y0 + (i + 0.5) / n * (y1 - y0), (front + back) / 2), 0.03, 0.035, front - back - frame * 2 - 0.05, Material.Roof);
    }
}
