namespace BadMotors.Core;

/// <summary>A small sign-painter's alphabet. Letters are strokes, so a text can be painted at any size.</summary>
internal sealed class Lettering
{
    /// <summary>Strokes on a grid of 4 x 6: "xy xy xy" is one line, "/" lifts the brush, and "_" is one below the line.</summary>
    private static readonly Dictionary<char, string> Strokes = new()
    {
        ['A'] = "00 05 16 36 45 40/03 43", ['B'] = "00 06 36 45 44 33 42 41 30 00/03 33", ['C'] = "45 36 16 05 01 10 30 41", ['D'] = "00 06 26 44 42 20 00",
        ['E'] = "40 00 06 46/03 33", ['F'] = "00 06 46/03 33", ['G'] = "45 36 16 05 01 10 30 41 43 23", ['H'] = "00 06/40 46/03 43", ['I'] = "00 06",
        ['J'] = "46 41 30 10 01", ['K'] = "00 06/46 03 40", ['L'] = "06 00 40", ['M'] = "00 06 23 46 40", ['N'] = "00 06 40 46", ['O'] = "10 30 41 45 36 16 05 01 10",
        ['P'] = "00 06 36 45 44 33 03", ['Q'] = "10 30 41 45 36 16 05 01 10/22 40", ['R'] = "00 06 36 45 44 33 03/23 40", ['S'] = "45 36 16 05 04 13 33 42 41 30 10 01",
        ['T'] = "06 46/26 20", ['U'] = "06 01 10 30 41 46", ['V'] = "06 20 46", ['W'] = "06 10 23 30 46", ['X'] = "00 46/06 40", ['Y'] = "06 23 46/23 20", ['Z'] = "06 46 00 40",
        ['0'] = "10 30 41 45 36 16 05 01 10", ['1'] = "04 26 20", ['2'] = "05 16 36 45 44 00 40", ['3'] = "05 16 36 45 44 33 13/33 42 41 30 10 01", ['4'] = "30 36 02 42",
        ['5'] = "46 06 03 33 42 41 30 10 01", ['6'] = "45 36 16 05 01 10 30 41 42 33 03", ['7'] = "06 46 10", ['8'] = "13 04 05 16 36 45 44 33 13 02 01 10 30 41 42 33",
        ['9'] = "01 10 30 41 45 36 16 05 04 13 43", ['-'] = "13 33", ['.'] = "00 00", ['&'] = "40 04 05 16 26 35 34 01 10 20 42", ['/'] = "00 46", ['\''] = "06 05",
        ['!'] = "06 02/00 00", ['+'] = "13 33/24 22",
    };
    /// <summary>Polish letters: another one with a stroke more.</summary>
    private static readonly (char Letter, char Like, string More)[] Accents =
    [
        ('Ą', 'A', "40 3_ 4_"), ('Ć', 'C', "27 38"), ('Ę', 'E', "40 3_ 4_"), ('Ł', 'L', "02 24"), ('Ń', 'N', "27 38"), ('Ó', 'O', "27 38"), ('Ś', 'S', "27 38"), ('Ź', 'Z', "27 38"), ('Ż', 'Z', "27 27"),
    ];
    private const double Gap = 1.75, Fat = 0.56, Unit = 1 / (6 + Fat * 2);

    private readonly record struct Line(double X0, double Y0, double X1, double Y1);
    private sealed record Glyph(Line[] Lines, double Width);
    private readonly record struct Placed(double From, double To, double At, Line[] Lines);

    private static readonly Dictionary<char, Glyph> Glyphs = Strokes
        .Concat(Accents.Select(a => KeyValuePair.Create(a.Letter, Strokes[a.Like] + "/" + a.More)))
        .ToDictionary(s => s.Key, s => Read(s.Value));

    private readonly List<Placed> _letters = [];
    /// <summary>Width of the whole text when its capitals are 1 high.</summary>
    public double Width { get; }

    public Lettering(string text)
    {
        double x = Fat;
        foreach (char c in Legible(text, 40))
        {
            if (c == ' ') { x += 2.6; continue; }
            var glyph = Glyphs[c];
            _letters.Add(new(x - Fat, x + glyph.Width + Fat, x, glyph.Lines));
            x += glyph.Width + Gap;
        }
        Width = Math.Max(0, x - Gap + Fat) * Unit;
    }

    private static Glyph Read(string strokes)
    {
        var lines = new List<Line>();
        foreach (string stroke in strokes.Split('/'))
        {
            (double X, double Y)[] points = [.. stroke.Split(' ').Select(q => ((double)(q[0] - '0'), q[1] == '_' ? -1.0 : q[1] - '0'))];
            for (int i = 1; i < points.Length; i++) lines.Add(new(points[i - 1].X, points[i - 1].Y, points[i].X, points[i].Y));
        }
        return new([.. lines], lines.Max(l => Math.Max(l.X0, l.X1)));
    }

    /// <summary>Only what the brush can paint, in capitals.</summary>
    public static string Legible(string? text, int longest = 18)
    {
        string known = string.Concat((text ?? "").ToUpperInvariant().Where(c => c == ' ' || Glyphs.ContainsKey(c)));
        string tidy = string.Join(' ', known.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        return tidy[..Math.Min(longest, tidy.Length)];
    }

    /// <summary>Distance to the edge of the paint, negative inside it, for text whose capitals are 1 high. `x` counts from the left, `y` from the foot.</summary>
    public double DistanceAt(double x, double y)
    {
        (x, y) = (x / Unit, y / Unit - Fat);
        double best = 9;
        foreach (var letter in _letters)
        {
            if (x < letter.From - 1 || x > letter.To + 1) continue;
            foreach (var l in letter.Lines)
            {
                double dx = l.X1 - l.X0, dy = l.Y1 - l.Y0, square = dx * dx + dy * dy;
                double t = square != 0 ? Math.Max(0, Math.Min(1, ((x - letter.At - l.X0) * dx + (y - l.Y0) * dy) / square)) : 0;
                best = Math.Min(best, Maths.Hypot(x - letter.At - l.X0 - dx * t, y - l.Y0 - dy * t) - Fat);
            }
        }
        return best * Unit;
    }
}
