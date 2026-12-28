namespace BadMotors.Core;

/// <summary>Curves through a handful of (x, y) knots. A design line is one of these: height against the place along the car.</summary>
public static class Curves
{
    /// <summary>A flowing curve that never swings beyond its knots.</summary>
    public static Func<double, double> Flowing(params (double X, double Y)[] knots)
    {
        var sorted = knots.OrderBy(k => k.X).ToArray();
        var k = sorted.Where((q, i) => i == 0 || q.X - sorted[i - 1].X > 1e-4).ToArray();
        int n = k.Length;
        double[] slope = [.. Enumerable.Range(0, n - 1).Select(i => (k[i + 1].Y - k[i].Y) / (k[i + 1].X - k[i].X))];
        double[] tangent = [.. Enumerable.Range(0, n).Select(i =>
            i == 0 ? slope[0] : i == n - 1 ? slope[n - 2]
            : slope[i - 1] * slope[i] <= 0 ? 0 : 2 * slope[i - 1] * slope[i] / (slope[i - 1] + slope[i]))];
        return x =>
        {
            if (x <= k[0].X) return k[0].Y;
            if (x >= k[n - 1].X) return k[n - 1].Y;
            int i = 0;
            while (x > k[i + 1].X) i++;
            double h = k[i + 1].X - k[i].X, t = (x - k[i].X) / h, t2 = t * t, t3 = t2 * t;
            return (2 * t3 - 3 * t2 + 1) * k[i].Y + (t3 - 2 * t2 + t) * h * tangent[i] + (3 * t2 - 2 * t3) * k[i + 1].Y + (t3 - t2) * h * tangent[i + 1];
        };
    }

    /// <summary>The same knots joined by straight lines, for bodies folded from flat sheet.</summary>
    public static Func<double, double> Folded(params (double X, double Y)[] knots)
    {
        var sorted = knots.OrderBy(k => k.X).ToArray();
        double[] xs = [.. sorted.Select(k => k.X)], ys = [.. sorted.Select(k => k.Y)];
        return x => Maths.AlongLine(xs, ys, x);
    }
}
