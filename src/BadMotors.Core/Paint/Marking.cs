namespace BadMotors.Core;

/// <summary>
/// One layer of paint on top of the car's own: a sign, a stripe or a disc. Places are given as (a, b): on the flanks a is z and b is y, on top z and x, on nose and tail x and y.
/// </summary>
/// <param name="Box">Everything it paints lies in here.</param>
/// <param name="Ink">#rrggbb, or "auto": dark on a bright car and pale on a dark one.</param>
/// <param name="At">Distance in metres to the edge of the paint, negative inside it, from a place and the side of the car (1 left, -1 right).</param>
internal sealed record Marking(Chart Chart, (double A0, double A1, double B0, double B1) Box, string Ink, Func<double, double, int, double> At)
{
    public static Marking Rectangle(Chart chart, double a0, double a1, double b0, double b1, string ink) =>
        new(chart, (a0, a1, b0, b1), ink, (a, b, _) => Math.Max(Math.Max(a0 - a, a - a1), Math.Max(b0 - b, b - b1)));

    public static Marking Disc(Chart chart, double a, double b, double radius, string ink) =>
        new(chart, (a - radius, a + radius, b - radius, b + radius), ink, (x, y, _) => Maths.Hypot(x - a, y - b) - radius);

    /// <summary>Text round a middle. It reads the right way round on both flanks, on the nose and on the tail; on top you read it from behind the car.</summary>
    public static Marking Sign(Chart chart, string text, double a, double b, double height, string ink)
    {
        var letters = new Lettering(text);
        double width = letters.Width * height;
        if (chart == Chart.Top)
            return new(chart, (a - height / 2, a + height / 2, b - width / 2, b + width / 2), ink, (x, y, _) => letters.DistanceAt((b + width / 2 - y) / height, (x - a + height / 2) / height) * height);
        double accents = text.ToUpperInvariant().Any(c => "ĄĆĘŃÓŚŹŻ".Contains(c)) ? height * 0.4 : 0;
        return new(chart, (a - width / 2, a + width / 2, b - height / 2 - accents, b + height / 2 + accents), ink, (x, y, side) =>
        {
            int way = chart switch { Chart.Side => -side, Chart.Rear => -1, _ => 1 };
            return letters.DistanceAt(((x - a) * way + width / 2) / height, (y - b + height / 2) / height) * height;
        });
    }
}
