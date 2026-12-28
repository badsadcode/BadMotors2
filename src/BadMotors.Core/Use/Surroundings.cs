namespace BadMotors.Core;

/// <summary>The ground round a car, for finding a spot where somebody can stand.</summary>
internal sealed class Surroundings(IReadOnlyList<CarPart> parts)
{
    /// <summary>Half the width of a person.</summary>
    private const double Person = 0.25;

    private readonly record struct Footprint(double X0, double X1, double Z0, double Z1);

    /// <summary>What's in the way of a person, for each height of the ground.</summary>
    private readonly Dictionary<double, List<Footprint>> _walls = [];

    /// <summary>Steps to try, the shortest walk first. A step aside counts a tenth more than one away from the car.</summary>
    internal static readonly List<(double Out, double Aside)> Steps = MakeSteps();

    private static List<(double, double)> MakeSteps()
    {
        var steps = new List<(double Out, double Aside)>();
        for (int i = 0; i < 41; i++)
            for (int j = 0; j < 31; j++) steps.Add((i * 0.15, (j - 15) * 0.3));
        Shapes.SortLikeJavaScript(steps, (a, b) => Math.Sign(a.Out + Math.Abs(a.Aside) * 1.1 - b.Out - Math.Abs(b.Aside) * 1.1));
        return steps;
    }

    /// <summary>The nearest free spot to `from`, going away from the car along X and Z.</summary>
    public Vec3 Walk(Vec3 from, double x, double z)
    {
        foreach (var (away, aside) in Steps)
        {
            var spot = new Vec3(from.X + x * away + z * aside, from.Y, from.Z + z * away + x * aside);
            if (IsClear(spot)) return spot;
        }
        return from;
    }

    private bool IsClear(Vec3 p)
    {
        if (!_walls.TryGetValue(p.Y, out var walls)) _walls[p.Y] = walls = WallsAbove(p.Y);
        foreach (var w in walls)
            if (w.X0 < p.X + Person && w.X1 > p.X - Person && w.Z0 < p.Z + Person && w.Z1 > p.Z - Person) return false;
        return true;
    }

    /// <summary>Whatever lies between the shins and the head of somebody on this ground.</summary>
    private List<Footprint> WallsAbove(double ground) =>
        [.. parts.SelectMany(p => p.Triangles()).Where(t => t.High(1) > ground + 0.3 && t.Low(1) < ground + 1.7).Select(t => new Footprint(t.Low(0), t.High(0), t.Low(2), t.High(2)))];
}
