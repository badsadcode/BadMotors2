namespace BadMotors.Core;

/// <summary>
/// What's pressed into a hood: raised sections, ribs, creases, vents, and the air grille at the foot of the windscreen.
/// Everything is a thin sheet laid over the hood's own grid, with its edges sunk a little into the metal, so nothing can gape and a hood of any shape will do.
/// Along the hood, places are given from 0 at the nose to 1 at the screen; across it in metres from the middle.
/// </summary>
internal sealed class HoodPressing
{
    /// <summary>Height of an edge that disappears into the metal.</summary>
    private const double Sunk = -0.003;

    /// <summary>One line across the hood.</summary>
    private sealed class Line(Vec3[] points)
    {
        /// <summary>Distance from the middle of each column of the grid.</summary>
        public double Edge(int column) => points[column].X;
        public double Outermost => points[^1].X;

        /// <summary>The column in which a point lies.</summary>
        public int Column(double x)
        {
            int i = 0;
            while (i < points.Length - 2 && points[i + 1].X < Math.Abs(x)) i++;
            return i;
        }

        public Vec3 At(double x)
        {
            int i = Column(x);
            return Vec3.Mix(points[i], points[i + 1], (Math.Abs(x) - points[i].X) / Math.Max(1e-6, points[i + 1].X - points[i].X)) with { X = x };
        }
    }

    /// <summary>A place along the hood, and how much of the full height the sheet has there.</summary>
    private readonly record struct Stop(double Place, double Height);

    /// <summary>A cross section: (metres from the middle, metres above the hood) from left to right. It depends on how far along the sheet it is.</summary>
    private delegate List<(double X, double Y)> Section(double along, Line line);

    private readonly CarBuild _car;
    private readonly Vec3[][] _hood;
    private readonly double _length;
    /// <summary>Half the width of the hood in its middle, up to its last column.</summary>
    private readonly double _half;
    /// <summary>Where the pressing ends, so that the grille below the screen has room.</summary>
    private readonly double _end;

    public static void Press(CarBuild car)
    {
        if (car.Detail.Parts == 0) return;
        double length = car.Skin.Hood[0][0].Z - car.Skin.Hood[0][^1].Z;
        if (length < 0.5) return; // too short to press anything into it
        var press = new HoodPressing(car, length);
        press.Style();
        press.Cowl();
    }

    private HoodPressing(CarBuild car, double length)
    {
        (_car, _hood, _length) = (car, car.Skin.Hood, length);
        _half = LineAt(0.5).Edge(_hood.Length - 2);
        _end = car.Design.Cowl == "none" ? 0.965 : 0.87;
    }

    private bool HasStripes => _car.Design.Stripes == "twin";

    private Line LineAt(double place)
    {
        int n = _hood[0].Length - 1, j = Math.Min(n - 1, (int)Math.Floor(place * n));
        return new([.. _hood.Select(c => Vec3.Mix(c[j], c[j + 1], place * n - j))]);
    }

    private double Metres(double m) => m / _length;

    /// <summary>Rises out of the metal at `from` and sinks back at `to`, over the given number of metres.</summary>
    private Stop[] Rise(double from, double to, double front, double? back = null) => [new(from, 0), new(from + Metres(front), 1), new(to - Metres(back ?? front), 1), new(to, 0)];

    /// <summary>With stripes on, a wide section ends just outside them: crossing them would leave a ragged edge.</summary>
    private double Wide(double width, Line line) => HasStripes ? line.Edge(2) + 0.025 : width;

    /// <summary>A whole section from its half, given from the middle outwards.</summary>
    private static List<(double, double)> Both(params (double X, double Y)[] half) => [.. half.Skip(1).Reverse().Select(p => (-p.X, p.Y)), .. half];

    /// <summary>A flat rib of a given half width beside the middle, with soft edges.</summary>
    private static List<(double, double)> Rib(double x, double half, double height, double soft) => [(x - half - soft, Sunk), (x - half, height), (x + half, height), (x + half + soft, Sunk)];

    private void Style()
    {
        switch (_car.Design.Hood)
        {
            case "spine":
                Sheet(Rise(0.02, _end, 0.12, 0.1), (t, _) => { double w = Maths.Lerp(0.05, 0.13, t); return Both((0, 0.026), (w * 0.4, 0.021), (w, Sunk)); }, smooth: 30);
                break;
            case "raised":
                Sheet(Rise(0.06, _end, 0.045), (t, line) => { double w = Wide(_half * Maths.Lerp(0.34, 0.5, t), line); return Both((0, 0.026), (w, 0.021), (w + 0.024, Sunk)); });
                break;
            case "proud": // the whole lid stands above the wings
                Sheet(Rise(0.004, _end, 0.018, 0.03), (t, line) => { double w = Math.Max(0.2, line.Outermost - Maths.Lerp(0.2, 0.15, t)); return Both((0, 0.06), (w - 0.03, 0.054), (w, 0.034), (w + 0.004, Sunk)); }, smooth: 26);
                break;
            case "ribs":
                foreach (int side in new[] { -1, 1 }) Sheet(Rise(0.1, _end - 0.03, 0.05), (_, _) => Rib(side * _half * 0.36, 0.02, 0.02, 0.014));
                break;
            case "pressed":
                foreach (double x in new[] { -0.6, -0.2, 0.2, 0.6 }) Sheet(Rise(0.14, _end - 0.03, 0.05), (_, _) => Rib(x * _half, _half * 0.085, 0.021, 0.016));
                break;
            case "dome":
                Sheet(Rise(0.1, _end, 0.24, 0.1), (t, line) => { double w = Wide(_half * Maths.Lerp(0.2, 0.36, t), line); return Both((0, 0.042), (w * 0.7, 0.038), (w, 0.028), (w + 0.045, Sunk)); }, smooth: 32);
                break;
            case "creases":
                Sheet(Rise(0.03, _end, 0.1, 0.06), (t, line) => { double w = Wide(_half * Maths.Lerp(0.36, 0.74, t), line); return Both((0, 0.013), (w - 0.09, 0.01), (w, 0.036), (w + 0.035, Sunk)); }, smooth: 12);
                break;
            case "hinged":
                Sheet(Rise(0.01, 0.985, 0.03), (_, _) => Both((0, 0.013), (0.02, Sunk)), smooth: 50, part: _car.HoodInHalves ? "Body" : "Hood");
                FlankLouvres();
                break;
            case "vents":
                Vents();
                break;
        }
    }

    private void Vents()
    {
        Sheet(Rise(0.05, _end, 0.1, 0.06), (t, _) => { double w = _half * Maths.Lerp(0.1, 0.2, t); return Both((0, 0.02), (w, 0.016), (w + 0.03, Sunk)); });
        const double from = 0.36, to = 0.74;
        double half = _half * 0.17;
        int count = _car.Detail.Parts > 1 ? 5 : 3;
        double step = (to - from) / count;
        foreach (int side in new[] { -1, 1 })
        {
            Sheet(Rise(from - Metres(0.02), to + Metres(0.02), 0.006), (t, _) => Rib(side * _half * Maths.Lerp(0.46, 0.54, t), half + 0.012, 0.005, 0.004), Material.Trim);
            for (int i = 0; i < count; i++)
            {
                double place = from + i * step, x = side * _half * Maths.Lerp(0.46, 0.54, (i + 0.5) / count);
                Sheet([new(place, 0), new(place + step * 0.72, 1), new(place + step * 0.76, 0)], (_, _) => Rib(x, half, 0.022, 0.004), striped: false);
            }
        }
    }

    /// <summary>Louvres down the sides of a hood that opens in the middle.</summary>
    private void FlankLouvres()
    {
        var (skin, x) = (_car.Skin, _car.Columns);
        bool fine = _car.Detail.Parts > 1;
        double back = _hood[0][^1].Z, width = Math.Min(0.19, _length * 0.17);
        foreach (int side in CarBuild.BothSides)
            foreach (int group in new[] { 0, 1 })
                foreach (double row in fine ? new[] { 4.22, 4.48, 4.74 } : [4.35, 4.65])
                {
                    double z = back + 0.2 + width * 0.5 + group * (width + 0.05);
                    var q = skin.BandAt(ColumnAt(x.NoseEnd, x.Screen, row, z), row, side);
                    Vec3 ahead = Vec3.Cross(Vec3.Up, q.Normal).Unit(), up = Vec3.Cross(q.Normal, ahead).Unit();
                    void Put(double outwards, double higher, double w, double h, double depth, Material material, double taper)
                    {
                        var box = _car.Mesh.Box(q.Point + q.Normal * outwards + up * higher, w, h, depth, material, 0, taper, new(ahead, up, q.Normal));
                        var hidden = box.Where(f => Vec3.Dot(_car.Mesh.FlatNormal(f), q.Normal) < -0.7).ToHashSet(); // what lies against the flank is never seen
                        _car.Mesh.Faces.RemoveAll(hidden.Contains);
                        CarBuild.Claim(box.Where(f => !hidden.Contains(f)), "Body");
                    }
                    if (fine) Put(0.003, -0.013, width * 0.94, 0.012, 0.012, Material.Trim, 1);
                    Put(0.006, 0.004, width, 0.03, 0.026, Material.Paint, 0.86);
                }
    }

    /// <summary>The column that passes a place along the car at a given row. Columns lean, so every row has its own answer.</summary>
    private double ColumnAt(double from, double to, double row, double z)
    {
        for (int i = 0; i < 20; i++)
        {
            double middle = (from + to) / 2;
            if (_car.Skin.BandAt(middle, row).Point.Z > z) from = middle; else to = middle;
        }
        return (from + to) / 2;
    }

    /// <summary>The grille at the foot of the windscreen.</summary>
    private void Cowl()
    {
        if (_car.Design.Cowl == "black")
            Sheet(Rise(0.905, 0.985, 0.006), (_, _) => Both((0, 0.006), (_half * 0.42, 0.006), (_half * 0.84, 0.006), (_half * 0.84 + 0.005, Sunk)), Material.Trim);
        if (_car.Design.Cowl != "slots") return;
        foreach (int side in new[] { -1, 1 })
        {
            if (_car.Detail.Parts < 2)
            {
                Sheet(Rise(0.905, 0.965, 0.006), (_, _) => Rib(side * _half * 0.45, _half * 0.24, 0.006, 0.004), Material.Trim);
                continue;
            }
            for (int i = 0; i < 8; i++)
            {
                double x = side * _half * Maths.Lerp(0.22, 0.68, i / 7.0);
                Sheet(Rise(0.905, 0.965, 0.006), (_, _) => [(x - 0.012, 0.005), (x + 0.012, 0.005)], Material.Trim, smooth: 0); // no sides: at 5 mm nobody can tell, and there are sixteen
            }
        }
    }

    /// <summary>One sheet. Rows of the hood's own grid are added between the stops, so the sheet bends where the hood bends.</summary>
    private void Sheet(Stop[] stops, Section section, Material material = Material.Paint, double smooth = 24, bool striped = true, string part = "Hood")
    {
        var mesh = _car.Mesh;
        double first = stops[0].Place, last = stops[^1].Place;
        int n = _hood[0].Length - 1;
        var all = stops.ToList();
        for (int j = 1; j < n; j++)
        {
            double v = (double)j / n;
            int k = Array.FindIndex(stops, s => s.Place > v);
            if (k < 1 || stops.Any(s => Math.Abs(s.Place - v) < 0.025)) continue;
            Stop a = stops[k - 1], b = stops[k];
            all.Add(new(v, Maths.Lerp(a.Height, b.Height, (v - a.Place) / (b.Place - a.Place))));
        }
        var rows = all.OrderBy(s => s.Place).Select(s =>
        {
            var line = LineAt(s.Place);
            return (Line: line, s.Height, Points: section((s.Place - first) / (last - first), line));
        }).ToList();

        if (HasStripes && material == Material.Paint && striped) // the edge of a stripe needs an edge in the sheet as well
            foreach (int column in new[] { 1, 2 })
                foreach (int side in new[] { -1, 1 })
                {
                    int k = Enumerable.Range(0, rows[0].Points.Count).FirstOrDefault(i => i > 0 && rows.All(r =>
                        r.Points[i - 1].X < side * r.Line.Edge(column) - 0.004 && r.Points[i].X > side * r.Line.Edge(column) + 0.004), -1);
                    if (k < 0) continue;
                    foreach (var (line, _, points) in rows)
                    {
                        double x = side * line.Edge(column);
                        var (a, b) = (points[k - 1], points[k]);
                        points.Insert(k, (x, Maths.Lerp(a.Y, b.Y, (x - a.X) / (b.X - a.X))));
                    }
                }

        int[][] ids = [.. rows.Select(r => r.Points.Select(p => mesh.Loose(r.Line.At(p.X) + new Vec3(0, Maths.Lerp(Sunk, p.Y, r.Height), 0))).ToArray())];
        var made = new List<Face>();
        for (int i = 0; i + 1 < rows.Count; i++)
            for (int k = 0; k + 1 < rows[i].Points.Count; k++)
            {
                double x = (rows[i].Points[k].X + rows[i].Points[k + 1].X + rows[i + 1].Points[k].X + rows[i + 1].Points[k + 1].X) / 4;
                var tag = new FaceTag(Patch.Hood, striped ? rows[i].Line.Column(x) : -1, i, x < 0 ? -1 : 1, Chart.Top);
                if (mesh.Add([ids[i][k], ids[i + 1][k], ids[i + 1][k + 1], ids[i][k + 1]], material, tag) is { } f) made.Add(f);
            }
        if (made.Sum(f => mesh.AreaNormal(f).Y) < 0) made.ForEach(f => f.Flip());

        // The four corners are rounded off, or each would flash as a small bright triangle.
        var soft = new HashSet<(int, int)>();
        int end = ids.Length - 1, right = ids[0].Length - 1;
        foreach (var (e, i) in new[] { (0, 1), (end, end - 1) })
            foreach (var (outer, inner) in new[] { (0, 1), (right, right - 1) })
                foreach (var (a, b) in new[] { (ids[e][inner], ids[i][inner]), (ids[i][outer], ids[i][inner]) })
                {
                    soft.Add((a, b));
                    soft.Add((b, a));
                }
        mesh.Shade(made, smooth, alwaysSoft: (a, b) => soft.Contains((a, b)));
        CarBuild.Claim(made, part);
    }
}
