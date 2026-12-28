namespace BadMotors.Core;

/// <summary>
/// Finds the empty part of a box: a tiny one in the middle of it grows in small steps until it touches something on every side.
/// </summary>
internal sealed class ClearRoom
{
    private const int Steps = 12;
    /// <summary>What only touches the side of the growing box isn't in its way.</summary>
    private const double Skin = 0.004;

    /// <summary>How fast it grows across, up and along. What it touches first depends on that, so a few ways are tried and the roomiest one counts.</summary>
    private static readonly double[][] Paces = [[1, 1, 1], [1, 4, 1], [1, 1, 4], [4, 1, 1], [1, 4, 4], [1, 2, 1], [2, 2, 1], [2, 4, 1], [2, 1, 4]];

    /// <summary>Down comes last: treads and ribs on the floor would stop it from growing sideways.</summary>
    private static readonly (int Axis, int Way)[] Directions = [(0, 1), (0, -1), (2, 1), (2, -1), (1, 1), (1, -1)];

    private readonly Triangle[] _walls;
    /// <summary>The limits of each wall: low X, Y, Z and high X, Y, Z.</summary>
    private readonly double[] _limits;
    private readonly double[] _low, _high, _middle;
    private readonly double _floor;

    public static Extent Find(IEnumerable<Triangle> walls, Extent box)
    {
        Triangle[] near = [.. walls.Where(t => Enumerable.Range(0, 3).All(a => t.High(a) > box.Low[a] && t.Low(a) < box.High[a]))];
        return near.Length == 0 ? box : new ClearRoom(near, box).Largest();
    }

    private ClearRoom(Triangle[] walls, Extent box)
    {
        var middle = box.Middle;
        (_walls, _low, _high, _middle) = (walls, Numbers(box.Low), Numbers(box.High), Numbers(middle));
        _floor = walls.Select(t => t.HeightBelow(middle) ?? _low[1]).Aggregate(_low[1], Math.Max);
        _limits = [.. walls.SelectMany(t => new[] { t.Low(0), t.Low(1), t.Low(2), t.High(0), t.High(1), t.High(2) })];
    }

    private static double[] Numbers(Vec3 v) => [v.X, v.Y, v.Z];

    private Extent Largest()
    {
        Extent? best = null;
        double most = 0;
        foreach (double[] pace in Paces)
        {
            var box = Grow(pace);
            double volume = box.Size.X * box.Size.Y * box.Size.Z;
            if (best is not null && volume <= most * 1.02) continue;
            (best, most) = (box, volume);
        }
        return best!.Value;
    }

    private Extent Grow(double[] pace)
    {
        double y = Math.Min(_floor + 0.04, _middle[1]);
        double[] low = [_middle[0] - 0.01, y, _middle[2] - 0.01], high = [_middle[0] + 0.01, y + 0.01, _middle[2] + 0.01];
        var stopped = new bool[Directions.Length];
        for (int step = 0; step < Steps * 2; step++)
            for (int i = 0; i < Directions.Length; i++)
            {
                var (axis, way) = Directions[i];
                bool down = axis == 1 && way < 0;
                if (stopped[i] || (down && step < Steps)) continue;
                double[] side = way > 0 ? high : low;
                double end = way > 0 ? _high[axis] : _low[axis], stride = (_high[axis] - _low[axis]) / Steps * pace[axis];
                double to = way > 0 ? Math.Min(end, side[axis] + stride) : Math.Max(end, side[axis] - stride);
                if (Stop(low, high, axis, way, side[axis], ref to)) stopped[i] = true;
                side[axis] = to;
                if (to == end) stopped[i] = true;
            }
        return new(new(low[0], low[1], low[2]), new(high[0], high[1], high[2]));
    }

    /// <summary>Moves one side of the box from `from` towards `to`. When a wall is in the way, `to` becomes where that is.</summary>
    private bool Stop(double[] low, double[] high, int axis, int way, double from, ref double to)
    {
        int b = (axis + 1) % 3, c = (axis + 2) % 3;
        Span<double> inLow = [low[0] + Skin, low[1] + Skin, low[2] + Skin], inHigh = [high[0] - Skin, high[1] - Skin, high[2] - Skin];
        (inLow[axis], inHigh[axis]) = (low[axis], high[axis]);
        bool stopped = false;
        for (int i = 0; i < _walls.Length; i++)
        {
            int m = i * 6;
            double far = way > 0 ? to : from, near = way > 0 ? from : to;
            if (_limits[m + axis] >= far || _limits[m + 3 + axis] <= near) continue;
            if (_limits[m + b] >= inHigh[b] || _limits[m + 3 + b] <= inLow[b] || _limits[m + c] >= inHigh[c] || _limits[m + 3 + c] <= inLow[c]) continue;
            if (Reach(_walls[i], inLow, inHigh, axis, way) is not { } at || (way > 0 ? at >= to : at <= to)) continue;
            to = at;
            stopped = true;
        }
        return stopped;
    }

    /// <summary>
    /// Where a wall is first met by the side of a box that moves along an axis, or null when it's passed by. Everything beside the box and behind that side is cut off the triangle first.
    /// </summary>
    private static double? Reach(Triangle wall, ReadOnlySpan<double> low, ReadOnlySpan<double> high, int axis, int way)
    {
        Span<Vec3> shape = stackalloc Vec3[16], cut = stackalloc Vec3[16];
        (shape[0], shape[1], shape[2]) = (wall.A, wall.B, wall.C);
        int count = 3;
        for (int a = 0; a < 3 && count > 0; a++)
            for (int side = 1; side >= -1; side -= 2)
            {
                if (a == axis && side != way) continue;
                double limit = a == axis ? (way > 0 ? high[a] : low[a]) : side > 0 ? low[a] : high[a];
                int kept = 0;
                for (int i = 0; i < count; i++)
                {
                    Vec3 p = shape[i], next = shape[(i + 1) % count];
                    double u = (p[a] - limit) * side, v = (next[a] - limit) * side;
                    if (u > 0) cut[kept++] = p;
                    if (u > 0 != v > 0) cut[kept++] = Vec3.Mix(p, next, u / (u - v));
                }
                cut[..kept].CopyTo(shape);
                count = kept;
            }
        if (count == 0) return null;
        double nearest = shape[0][axis];
        for (int i = 1; i < count; i++) nearest = way > 0 ? Math.Min(nearest, shape[i][axis]) : Math.Max(nearest, shape[i][axis]);
        return nearest;
    }
}
