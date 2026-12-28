namespace BadMotors.Core;

/// <summary>The last steps: blowing the skin up for round cars, turning the grids into faces, and closing the car from below.</summary>
internal sealed partial class BodyBuilder
{
    /// <summary>
    /// `Round` turns the finished skin into something blown up rather than folded: barrel flanks, a plan that closes in towards the ends and higher up,
    /// a nose and a tail that curve away from their middle. A point moves by where it is and nothing else, so patches keep sharing their edges,
    /// and everything cut out of the skin later comes along. The wheel openings stay round.
    /// </summary>
    private Vec3 Warp(Vec3 p)
    {
        double q = _d.Round, low = _d.Clearance, hub = _d.WheelRadius, half = _shape.HalfLength, z = Math.Abs(p.Z);
        int way = p.Z > 0 ? 1 : -1;
        double axle = way > 0 ? _shape.FrontAxle : -_shape.RearAxle, r = (way > 0 ? _shape.FrontArch : _shape.RearArch) + _shape.Lip;

        double belt = Maths.Lerp(_d.CowlY, _d.BeltRearY, 0.5), fattest = Maths.Lerp(low, belt, 0.45);
        double u = p.Y > fattest ? (p.Y - fattest) / (_d.Height - fattest) : (fattest - p.Y) / (fattest - low);
        double high = Maths.Smooth(hub + r * 0.55, hub + r * 1.25, p.Y), rise = (p.Y - hub) / r;
        double from = _d.Fender is not null ? axle : rise <= 0 ? axle + r : rise < 1 ? axle + r * Math.Sqrt(1 - rise * rise) : axle - r * 0.9 * Maths.Smooth(1, 2, rise);
        double end = Maths.Clamp((z - from) / Math.Max(0.05, half - from), 0, 1), near = Maths.Clamp((z - half * 0.25) / (half * 0.75), 0, 1);
        double waist = p.Y > fattest ? 1 - q * 0.05 * u * u : 1 - q * 0.075 * u * u;
        double plan = 1 - q * Math.Pow(near, 2.4) * Maths.Lerp(0.05, 0.2, high);
        double across = p.X / (_d.Width / 2);
        return new(p.X * waist * plan, p.Y, p.Z - way * q * Math.Min(0.3, (half - from) * 0.36) * (across * across) * (end * end));
    }

    private void RoundOff()
    {
        if (_d.Round == 0) return;
        foreach (var grid in new[] { _band, _house, _hood, _deck, _roof, _screen, _rear })
            for (int i = 0; i < grid.Length; i++) grid[i] = [.. grid[i].Select(Warp)];
    }

    /// <summary>If a round or folded flank still doubles back somewhere, its columns are pulled straight there, a little at a time, for as long as that helps.</summary>
    private void Untangle()
    {
        (double Area, List<(int, int)> Where) Crossed()
        {
            double area = 0;
            var where = new OrderedDictionary<(int, int), bool>();
            for (int c = _columns.NoseEnd; c < _columns.TailEnd; c++)
                for (int r = 0; r < 6; r++)
                {
                    Vec3[] q = [_band[c][r], _band[c + 1][r], _band[c + 1][r + 1], _band[c][r + 1]];
                    foreach (var (a, b, e) in new[] { (q[0], q[1], q[2]), (q[0], q[2], q[3]) })
                    {
                        double turned = (b.Z - a.Z) * (e.Y - a.Y) - (e.Z - a.Z) * (b.Y - a.Y);
                        if (turned <= -1e-7) continue;
                        area += turned + 1e-7;
                        foreach (int i in new[] { c, c + 1 })
                            foreach (int j in new[] { r, r + 1 })
                                if (j is > 1 and < 6) where[(i, j)] = true;
                    }
                }
            return (area, [.. where.Keys]);
        }
        double[][] Remember() => [.. _band.Select(c => c.Select(p => p.Z).ToArray())];

        var now = Crossed();
        double best = now.Area;
        var kept = Remember();
        for (int round = 0; round < 40 && now.Where.Count > 0; round++)
        {
            foreach (var (i, j) in now.Where)
            {
                Vec3 below = _band[i][j - 1], p = _band[i][j], above = _band[i][j + 1];
                double straight = Maths.Lerp(below.Z, above.Z, Maths.Clamp((p.Y - below.Y) / Math.Max(1e-4, above.Y - below.Y), 0, 1));
                _band[i][j] = p with { Z = Maths.Lerp(p.Z, straight, 0.25) };
            }
            now = Crossed();
            if (now.Area < best) (best, kept) = (now.Area, Remember());
        }
        if (now.Where.Count > 0 && now.Area > best)
            for (int i = 0; i < _band.Length; i++)
                for (int j = 0; j < Rows; j++) _band[i][j] = _band[i][j] with { Z = kept[i][j] };
    }

    // ---------------------------------------------------------------- faces

    private List<Face> MakeFaces()
    {
        var skin = new List<Face>();
        void Grid(Patch patch, Vec3[][] grid, Func<int, Chart> chart, Func<Vec3, Vec3> outward)
        {
            var quads = new List<(int I, int J, Vec3[] Corners)>();
            for (int i = 0; i + 1 < grid.Length; i++)
                for (int j = 0; j + 1 < grid[i].Length; j++) quads.Add((i, j, [grid[i][j], grid[i + 1][j], grid[i + 1][j + 1], grid[i][j + 1]]));
            // One test decides for the whole patch which way round its faces go.
            double facing = quads.Sum(q => Vec3.Dot(Vec3.Cross(q.Corners[2] - q.Corners[0], q.Corners[3] - q.Corners[1]), outward(q.Corners[0])));
            foreach (var (i, j, corners) in quads)
                foreach (int side in new[] { 1, -1 })
                {
                    int[] v = [.. corners.Select(p => _mesh.Weld(p.OnSide(side)))];
                    if (facing < 0 == side > 0) Array.Reverse(v);
                    if (_mesh.Add(v, Material.Paint, new(patch, i, j, side, chart(i))) is { } f) skin.Add(f);
                }
        }
        int corner = _detail.Corner / 2;
        Grid(Patch.Band, _band, i => i < 4 + corner ? Chart.Front : i >= _columns.TailCorner ? Chart.Rear : Chart.Side, Outward);
        Grid(Patch.Hood, _hood, _ => Chart.Top, _ => Vec3.Up);
        Grid(Patch.Deck, _deck, _ => Chart.Top, _ => Vec3.Up);
        Grid(Patch.Roof, _roof, _ => Chart.Top, _ => Vec3.Up);
        Grid(Patch.Screen, _screen, _ => Chart.Top, _ => new(0, 0.5, 1));
        Grid(Patch.Rear, _rear, _ => Chart.Rear, _ => new(0, 0.5, -1));
        Grid(Patch.Side, _house, _ => Chart.Side, _ => Vec3.Right);

        HashSet<(int, int)> hard = [], soft = [];
        void Mark(HashSet<(int, int)> set, Vec3 a, Vec3 b)
        {
            foreach (int side in new[] { 1, -1 })
            {
                int v = _mesh.Weld(a.OnSide(side)), w = _mesh.Weld(b.OnSide(side));
                set.Add((v, w));
                set.Add((w, v));
            }
        }
        if (_d.CharSharp || _shape.Folded) // a crisp character line along the flanks
            for (int c = _columns.NoseEnd; c < _columns.TailEnd; c++) Mark(hard, _band[c][4], _band[c + 1][4]);
        if (!_shape.Folded) // round corners stay round: the edges between columns never crease
            foreach (var column in _band)
                for (int r = 0; r + 1 < Rows; r++) Mark(soft, column[r], column[r + 1]);
        _mesh.Shade(skin, _d.Crease, (a, b) => hard.Contains((a, b)), (a, b) => soft.Contains((a, b)));
        return skin;
    }

    /// <summary>Wheel wells and floor, hanging from the bottom edge of the band.</summary>
    private (double HalfWidth, double Y) MakeUnderbody()
    {
        double wall = Math.Min(_d.Width / 2 - _d.TyreWidth - 0.12, _d.Width * 0.36), floor = _d.Clearance + 0.03;
        int from = _columns.NoseEnd, to = _columns.TailEnd;
        Vec3[][] strips = [.. _band[from..(to + 1)].Select(c => new Vec3[] { c[0], new(wall, Math.Max(c[0].Y, floor), c[0].Z), new(wall, floor, c[0].Z), new(0, floor, c[0].Z) })];

        // Black faces, turned towards whoever can see them.
        void Under(Vec3[] corners, int side, Vec3 towards, int column)
        {
            var f = _mesh.Add([.. corners.Select(p => _mesh.Weld(p.OnSide(side)))], Material.Underbody, new(Patch.Under, column, 0, side, Chart.Under));
            if (f is not null && Vec3.Dot(_mesh.AreaNormal(f), towards.OnSide(side)) < 0) f.Flip();
        }
        foreach (int side in new[] { 1, -1 })
        {
            for (int k = 0; k + 1 < strips.Length; k++)
                for (int r = 0; r < 3; r++)
                {
                    Vec3 a = strips[k][r], b = strips[k + 1][r];
                    double axle = Math.Abs(a.Z - _shape.FrontAxle) < Math.Abs(a.Z - _shape.RearAxle) ? _shape.FrontAxle : _shape.RearAxle;
                    bool overWheel = _places[from + k].Axle is not null && _places[from + k + 1].Axle is not null;
                    var towards = r == 0 && overWheel ? new Vec3(0, _d.WheelRadius - (a.Y + b.Y) / 2, axle - (a.Z + b.Z) / 2) : r == 1 ? Vec3.Right : -Vec3.Up;
                    Under([a, b, strips[k + 1][r + 1], strips[k][r + 1]], side, towards, from + k);
                }
            foreach (var (start, end, root) in new[] { (0, from, from), (to, _columns.Last, to) })
                for (int c = start; c < end; c++)
                {
                    var rootPoint = _band[root][0];
                    Vec3 OnFloor(Vec3 p) => new(p.X * (wall / rootPoint.X), floor, rootPoint.Z);
                    Under([_band[c][0], _band[c + 1][0], OnFloor(_band[c + 1][0]), OnFloor(_band[c][0])], side, -Vec3.Up, c);
                }
        }
        return (wall, floor);
    }
}
