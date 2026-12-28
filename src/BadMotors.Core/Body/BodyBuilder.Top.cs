namespace BadMotors.Core;

/// <summary>Everything above the band: the house with its glass, the roof, the hood and the deck.</summary>
internal sealed partial class BodyBuilder
{
    private double _roofFront, _roofRear, _roofTop;
    private Vec3[][] _house = [], _hood = [], _deck = [], _roof = [], _screen = [], _rear = [];

    /// <summary>A roof falls away in an arc, or in two planes on a folded car.</summary>
    private double Pitch(double t) => _shape.Folded ? Math.Abs(t) : t * t;

    private double RoofY(double z) => z > _roofTop
        ? _d.Height - _d.RoofDropF * Pitch((z - _roofTop) / (_roofFront - _roofTop))
        : _d.Height - _d.RoofDropR * Pitch((z - _roofTop) / (_roofRear - _roofTop));

    private double RoofX(double z) => (_d.Width / 2 - _d.Tumblehome) * (1 - _d.RoofTaper * Pitch((z - Maths.Lerp(_roofFront, _roofRear, 0.4)) / (_roofFront - _roofRear)));

    private void MakeHouse()
    {
        double front = _shape.ScreenFoot, rear = _shape.RearFoot;
        // The two screens may lean as they like, but they must leave a roof between them.
        double fit = Math.Min(1, Math.Max(0.1, front - rear - 0.55) / Math.Max(0.01, _d.ScreenRun + _d.RearRun));
        _roofFront = front - _d.ScreenRun * fit;
        _roofRear = Math.Max(rear + _d.RearRun * fit, -_shape.HalfLength + 0.02);
        _roofTop = Maths.Lerp(_roofFront, _roofRear, _d.RoofPeak);

        // The top corner of the front door stays under the roof.
        double pillarTop = Maths.Clamp(_places[_columns.MiddlePillar].Z - _d.PillarLean,
            Math.Min(_roofRear + 0.13, Maths.Lerp(_roofRear, _roofFront, 0.4)), Math.Max(_roofFront - 0.14, Maths.Lerp(_roofRear, _roofFront, 0.6)));
        double pillarFoot = ShoulderZ(_columns.MiddlePillar), rearFoot = ShoulderZ(_columns.RearPillar);
        double RoofZ(int column)
        {
            double t = ShoulderZ(column);
            return t > pillarFoot
                ? Maths.Lerp(_roofFront, pillarTop, (front - t) / (front - pillarFoot))
                : Maths.Lerp(pillarTop, _roofRear, Maths.Clamp((pillarFoot - t) / (pillarFoot - rearFoot), 0, 1));
        }

        _house = [.. Enumerable.Range(_columns.Screen, _columns.RearPillar - _columns.Screen + 1).Select(c =>
        {
            var shoulder = _band[c][6];
            double z = RoofZ(c), x = RoofX(z), y = RoofY(z) - _d.RoofCrown;
            Vec3 bottom = new(shoulder.X - _d.BeltLedge, shoulder.Y + 0.02, shoulder.Z);
            Vec3 top = new(x, y - _d.RailRound, Maths.Lerp(z, shoulder.Z, 0.05));
            var middle = Vec3.Mix(bottom, top, 0.52) + new Vec3(_d.GlassBow, 0, 0);
            return new[] { shoulder, bottom, middle, top, new(x - _d.RailRound * 0.9, y, z) };
        })];
    }

    private void MakeLids()
    {
        var c = _columns;
        int across = c.NoseCorner; // cells from the middle of the car to its side, the same at both ends
        bool folded = _shape.Folded;
        double Crown(double u) => folded ? Math.Min(1, (1 - u) / 0.5) : 1 - u * u;

        Vec3[] nose = [.. Enumerable.Range(0, across + 1).Select(i => _band[i][6])], tail = [.. Enumerable.Range(0, across + 1).Select(i => _band[c.Last - i][6])];
        double[] shareNose = [.. nose.Select(p => p.X / nose[across].X)], shareTail = [.. tail.Select(p => p.X / tail[across].X)];

        // An edge that runs across the car from its middle to a corner of the house.
        Vec3[] Across(Vec3 corner, double[] share, double bow, double high) => [.. share.Select((u, i) => i == across ? corner
            : new Vec3(corner.X * u, corner.Y + high * Crown(u), corner.Z + bow * (folded ? 1 - u : Crown(u))))];
        Vec3[] first = _house[0], last = _house[^1];
        var cowl = Across(first[0], shareNose, _d.ScreenBow, _d.HoodCrown);
        var header = Across(first[4], shareNose, _d.ScreenBow * 0.45, _d.RoofCrown);
        // On hatches the foot of the rear screen follows the tail and leaves only a slim ledge.
        double rearBow = _d.ShortDeck ? Math.Min(-0.01, tail[0].Z + 0.05 - last[0].Z) : _d.IsPickup ? 0 : -_d.RearBow * 0.8;
        var deckEdge = Across(last[0], shareTail, rearBow, _d.DeckCrown);
        var rearHeader = Across(last[4], shareTail, -_d.RearBow * 0.6, _d.RoofCrown);

        Func<double, double> edge = _shape.UpperEdge;
        double front = _shape.ScreenFoot, half = _shape.HalfLength;
        double sag = edge(Maths.Lerp(half, front, 0.5)) - Maths.Lerp(edge(half), edge(front), 0.5);
        double Ridge(double u, double v) => Math.Sin(Math.PI * Maths.Clamp(v, 0, 1))
            * (_d.HoodPeak * Maths.Smooth(0.5, 0.78, u) * (1 - Maths.Smooth(0.86, 1, u)) + _d.HoodDome * (1 - Maths.Smooth(0.2, 0.55, u)));
        _hood = Fill(nose, cowl, shareNose, shareNose, [.. _band[across..(c.Screen + 1)].Select(p => p[6])],
            _shape.Leans ? Follow(nose[0], cowl[0], _d.HoodCrown * 0.6) : Arc(nose[0], cowl[0], sag + _d.HoodCrown * 0.6), Ridge);
        _deck = Fill(deckEdge, tail, shareTail, shareTail, [.. _band[c.RearPillar..(c.TailCorner + 1)].Select(p => p[6])],
            _shape.Leans ? Follow(deckEdge[0], tail[0], _d.DeckCrown * 0.5) : Arc(deckEdge[0], tail[0], _d.DeckCrown * 0.5));
        _roof = Fill(header, rearHeader, shareNose, shareTail, [.. _house.Select(p => p[4])], v =>
        {
            double z = Maths.Clamp(Maths.Lerp(_roofFront, _roofRear, v), Math.Min(_roofFront, _roofRear), Math.Max(_roofFront, _roofRear));
            return new(0, RoofY(z), Maths.Lerp(header[0].Z, rearHeader[0].Z, v));
        });
        _screen = Fill(cowl, header, shareNose, shareNose, first, Bulge(cowl[0], header[0], _d.ScreenCurve, 1));
        _rear = Fill(deckEdge, rearHeader, shareTail, shareTail, last, Bulge(deckEdge[0], rearHeader[0], _d.ScreenCurve * 0.7, -1));
    }

    private static Func<double, Vec3> Arc(Vec3 a, Vec3 b, double lift) => v => Vec3.Mix(a, b, v) + new Vec3(0, lift * 4 * v * (1 - v), 0);

    /// <summary>The middle of a lid on a round car: it follows the car's own side line, so the lid can't sink behind its own front edge.</summary>
    private Func<double, Vec3> Follow(Vec3 a, Vec3 b, double lift)
    {
        double Off(Vec3 q) => q.Y - _shape.UpperEdge(q.Z);
        return v =>
        {
            var p = Vec3.Mix(a, b, v);
            return p with { Y = _shape.UpperEdge(p.Z) + Maths.Lerp(Off(a), Off(b), v) + lift * 4 * v * (1 - v) };
        };
    }

    /// <summary>The middle line of a curved screen.</summary>
    private static Func<double, Vec3> Bulge(Vec3 a, Vec3 b, double outwards, int way) => v => Vec3.Mix(a, b, v) + new Vec3(0, outwards * 1.5 * v * (1 - v), way * outwards * 4 * v * (1 - v));

    /// <summary>
    /// Fills four shared edges with a grid. The first index runs from the middle of the car to its side, the second along the car. The edges come back untouched.
    /// `start` and `end` are the edges across the car with the share of the width of each of their points; `middle` is the line in the middle of the car.
    /// </summary>
    private static Vec3[][] Fill(Vec3[] start, Vec3[] end, double[] startShare, double[] endShare, Vec3[] side, Func<double, Vec3> middle, Func<double, double, double>? bulge = null)
    {
        int across = start.Length - 1, along = side.Length - 1;
        var distance = new double[along + 1];
        for (int j = 1; j <= along; j++) distance[j] = distance[j - 1] + (side[j] - side[j - 1]).Length;
        var grid = new Vec3[across + 1][];
        for (int i = 0; i <= across; i++)
        {
            grid[i] = new Vec3[along + 1];
            for (int j = 0; j <= along; j++)
            {
                if (j == 0) { grid[i][j] = start[i]; continue; }
                if (j == along) { grid[i][j] = end[i]; continue; }
                if (i == across) { grid[i][j] = side[j]; continue; }
                double v = distance[j] / distance[along], u = Maths.Lerp(startShare[i], endShare[i], v);
                var corners = (start[0] * (1 - u) + start[across] * u) * (1 - v) + (end[0] * (1 - u) + end[across] * u) * v;
                var p = start[i] * (1 - v) + end[i] * v + (middle(v) * (1 - u) + side[j] * u) - corners;
                grid[i][j] = new(i == 0 ? 0 : p.X, p.Y + (bulge?.Invoke(u, v) ?? 0), p.Z);
            }
        }
        return grid;
    }
}
