using System.Globalization;

namespace BadMotors.Core;

/// <summary>Small sums used everywhere. Where JavaScript does something in its own way, it's done that way here, so results stay comparable with the old version.</summary>
public static class Maths
{
    public static double Lerp(double a, double b, double t) => a + (b - a) * t;

    /// <summary>Unlike Math.Clamp this accepts a low limit above the high one: the low one wins.</summary>
    public static double Clamp(double x, double low, double high) => Math.Max(low, Math.Min(high, x));

    /// <summary>0 below a, 1 above b, and a soft S between them.</summary>
    public static double Smooth(double a, double b, double x)
    {
        double t = Clamp((x - a) / (b - a), 0, 1);
        return t * t * (3 - 2 * t);
    }

    /// <summary>JavaScript's Math.round: halves always go up, also below zero.</summary>
    public static double Round(double x) => Math.Floor(x + 0.5);

    /// <summary>JavaScript's toFixed, as a number. What lies exactly halfway goes away from zero, which .NET leaves open.</summary>
    public static double Fixed(double x, int decimals)
    {
        double power = Math.Pow(10, decimals), scaled = x * power;
        bool halfway = Math.Abs(scaled - Math.Truncate(scaled)) == 0.5 && Math.FusedMultiplyAdd(x, power, -scaled) == 0;
        if (halfway) return (Math.Truncate(scaled) + Math.CopySign(1, scaled)) / power;
        return double.Parse(x.ToString("F" + decimals, CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
    }

    /// <summary>Length of a vector, summed the way V8 does it. The last digit sometimes decides which of two equal triangles is cut first.</summary>
    public static double Hypot(double x, double y, double z = 0)
    {
        double max = Math.Max(Math.Abs(x), Math.Max(Math.Abs(y), Math.Abs(z)));
        if (max == 0) return 0;
        double sum = 0, lost = 0;
        foreach (double value in (ReadOnlySpan<double>)[x, y, z])
        {
            double n = value / max, term = n * n - lost, next = sum + term;
            lost = next - sum - term;
            sum = next;
        }
        return Math.Sqrt(sum) * max;
    }

    /// <summary>The value at x on a line through the points (xs, ys). Beyond the ends it stays level.</summary>
    public static double AlongLine(IReadOnlyList<double> xs, IReadOnlyList<double> ys, double x)
    {
        if (x <= xs[0]) return ys[0];
        for (int i = 1; i < xs.Count; i++)
            if (x <= xs[i]) return Lerp(ys[i - 1], ys[i], (x - xs[i - 1]) / Math.Max(1e-6, xs[i] - xs[i - 1]));
        return ys[^1];
    }
}
