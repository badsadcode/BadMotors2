using System.Text.RegularExpressions;

namespace BadMotors.Core;

/// <summary>
/// Finds the rooms for cargo. A builder only gives a rough box; how much of it is really clear is measured here, so that a size never promises more than there is.
/// What lies in a room doesn't count: loads, containers and the car on a tow truck are passed over.
/// </summary>
internal sealed partial class Stowage
{
    [GeneratedRegex("^(cargo|container|containers|car)$")] private static partial Regex Load { get; }
    [GeneratedRegex("^(trunk|hatch|door|ramp|tailgate|luggage flap)$")] private static partial Regex WayIn { get; }
    [GeneratedRegex("^(Door_[FR][LR]|Hatch_Cabin)$")] private static partial Regex ForPeople { get; }

    private readonly IReadOnlyList<CarPart> _parts;
    private readonly Dictionary<string, CarNode> _nodes;
    private readonly (CarNode Node, Extent Box)[] _ways;
    /// <summary>The walls of each container by its name, and under "" everything that isn't a load.</summary>
    private readonly Dictionary<string, Triangle[]> _walls = [];

    private Stowage(IReadOnlyList<CarPart> parts)
    {
        _parts = parts;
        _nodes = parts.ToDictionary(p => p.Node.Name, p => p.Node);
        _ways = [.. parts.Where(p => p.Node is { Part: { } part } n && WayIn.IsMatch(part) && (n.Hinge is not null || n.Slide is not null || n.Joint is not null) && p.Primitives.Count > 0).Select(p => (p.Node, p.Extent()))];
    }

    /// <summary>All rooms of a finished car with their names, from front to back.</summary>
    public static List<CargoSpace> Measure(IReadOnlyList<CarPart> parts, IReadOnlyList<SpaceMark> marks)
    {
        if (marks.Count == 0) return [];
        var stowage = new Stowage(parts);
        var found = marks.Select(stowage.Measure).OfType<CargoSpace>().ToList();
        Shapes.SortLikeJavaScript(found, (a, b) =>
        {
            int towed = (Shapes.IsTowed(a.Parent) ? 1 : 0) - (Shapes.IsTowed(b.Parent) ? 1 : 0), row = Math.Sign(Maths.Round((b.Position.Z - a.Position.Z) * 20));
            return towed != 0 ? towed : row != 0 ? row : Math.Sign(b.Position.X - a.Position.X);
        });
        var used = new Dictionary<string, int>();
        return [.. found.Select(s =>
        {
            string end = Shapes.IsTowed(s.Parent) ? "_T" : "", name = $"Space_{char.ToUpperInvariant(s.Kind[0])}{s.Kind[1..]}";
            int count = used[name + end] = used.GetValueOrDefault(name + end) + 1;
            return s with { Name = name + (count > 1 ? $"_{count}" : "") + end };
        })];
    }

    private CargoSpace? Measure(SpaceMark mark)
    {
        var rough = new Extent(mark.Floor - new Vec3(mark.Width / 2, 0, mark.Length / 2), mark.Floor + new Vec3(mark.Width / 2, mark.Height, mark.Length / 2));
        string? container = Above(mark.Parent, n => n.Part == "container")?.Name;
        var walls = WallsOf(container);
        var (low, high) = mark.Exact ? rough : ClearRoom.Find(walls, rough);
        var size = high - low;
        if (Math.Min(size.X, Math.Min(size.Y, size.Z)) < CarBuild.SmallestSpace || size.X * size.Y * size.Z < 0.02) return null; // no room worth the name

        double x = (low.X + high.X) / 2, z = (low.Z + high.Z) / 2;
        bool HasRoof(double across, double along) => walls.Any(t => t.HeightBelow(new(x + across * size.X, 1e4, z + along * size.Z)) > high.Y - 0.05);
        bool open = mark.Open ?? new[] { (0, 0), (0.3, 0.3), (-0.3, 0.3), (0.3, -0.3), (-0.3, -0.3) }.Count(p => HasRoof(p.Item1, p.Item2)) < 3;

        return new("", mark.Parent, Shapes.Tidy(new Vec3(x, low.Y, z)), mark.Kind ?? (container is not null ? "container" : open ? "bed" : "hold"),
            Shapes.Tidy(size), Maths.Fixed(size.X * size.Y * size.Z * mark.Fill, 2), open, [.. mark.Doors is not null ? mark.Doors.Where(Opens) : DoorsNear(low, high, container)]);
    }

    private bool Opens(string door) => _ways.Any(w => w.Node.Name == door) || (door.StartsWith("Hood") && _nodes.GetValueOrDefault(door)?.Hinge is not null);

    /// <summary>Doors that touch the room, or nearly. A container has only its own.</summary>
    private IEnumerable<string> DoorsNear(Vec3 low, Vec3 high, string? container)
    {
        double near = 0.35 + (high.Z - low.Z) * 0.03;
        return _ways
            .Where(w => !ForPeople.IsMatch(w.Node.Name) && (container is not null ? w.Node.Parent == container : Above(w.Node.Name, n => n.Part == "container") is null))
            .Where(w => Enumerable.Range(0, 3).All(a => w.Box.Low[a] < high[a] + near && w.Box.High[a] > low[a] - near))
            .Select(w => w.Node.Name);
    }

    /// <summary>The first part that passes the test, starting with this one and going up to what carries it.</summary>
    private CarNode? Above(string? name, Predicate<CarNode> test)
    {
        for (; name is not null && _nodes.TryGetValue(name, out var node); name = node.Parent)
            if (test(node)) return node;
        return null;
    }

    private Triangle[] WallsOf(string? container)
    {
        if (_walls.TryGetValue(container ?? "", out var known)) return known;
        bool Counts(CarPart p) => container is not null ? Above(p.Node.Name, n => n.Name == container) is not null : Above(p.Node.Name, n => n.Part is { } part && Load.IsMatch(part)) is null;
        return _walls[container ?? ""] = [.. _parts.Where(Counts).SelectMany(p => p.Triangles())];
    }
}
