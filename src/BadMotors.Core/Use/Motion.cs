namespace BadMotors.Core;

/// <summary>What to do with a part to bring it from the pose it was built in to another one.</summary>
/// <param name="Turn">Radians about `Axis`.</param>
/// <param name="Move">Metres along `Axis`.</param>
/// <param name="Stretch">How many times longer it gets, for a rope that hangs down.</param>
public readonly record struct PartPose(Vec3 Axis, double Turn, double Move, double Stretch = 1);

/// <summary>
/// How the machinery on a car moves. Joints are set by somebody; the two halves of a ram follow by themselves, because they always point at each other.
/// </summary>
public sealed class Motion
{
    private readonly Dictionary<string, CarNode> _nodes;
    private readonly Dictionary<string, Spot> _rest;

    /// <summary>Where a pivot is in the side view, how far its parent has turned and how far it turns itself. Turns to the left or right don't show from the side.</summary>
    private readonly record struct Spot(Side At, double From, double Own);

    public Motion(Car car)
    {
        _nodes = car.Parts.ToDictionary(p => p.Node.Name, p => p.Node);
        _rest = Places(new Dictionary<string, double>());
    }

    /// <summary>True for a long bus and for anything with a trailer behind it.</summary>
    public bool Bends => _nodes.Values.Any(n => n.Bend is not null);

    /// <summary>What becomes of every part that's moved, when these parts are set to these angles or distances.</summary>
    /// <param name="bend">How far the vehicle bends at its joint, from -1 to 1.</param>
    public Dictionary<string, PartPose> Pose(IReadOnlyDictionary<string, double> moves, double bend = 0)
    {
        var now = Places(moves);
        var pose = new Dictionary<string, PartPose>();
        foreach (var n in _nodes.Values)
        {
            if (bend != 0 && n.Bend is { } b) pose[n.Name] = new(b.Axis, b.Share * b.Max * bend, 0);
            else if (n.Joint is { } joint) pose[n.Name] = joint.Slides ? new(joint.Axis, 0, Within(n, moves)) : new(joint.Axis, Within(n, moves), 0);
            else if (n.Aim is { } other) pose[n.Name] = new(Vec3.Right, Direction(now, n.Name, other) - Direction(_rest, n.Name, other) - now[n.Name].From, 0);
            else if (n.Hangs) pose[n.Name] = new(Vec3.Right, now[n.Name].Own, 0);
            else if (n.Reaches is { } end) pose[n.Name] = new(Vec3.Up, 0, 0, Distance(now, n.Name, end) / Distance(_rest, n.Name, end));
            else if (moves.TryGetValue(n.Name, out double amount))
                pose[n.Name] = n.Slide is { } slide ? new(slide.Axis, 0, amount) : new(n.Spin ?? n.Hinge?.Axis ?? Vec3.Right, amount, 0);
        }
        return pose;
    }

    private static double Within(CarNode n, IReadOnlyDictionary<string, double> moves) => Math.Min(n.Joint!.Max, Math.Max(n.Joint.Min, moves.GetValueOrDefault(n.Name)));

    private static double Direction(Dictionary<string, Spot> spots, string from, string to)
    {
        Side a = spots[from].At, b = spots[to].At;
        return Math.Atan2(b.Z - a.Z, b.Y - a.Y);
    }

    private static double Distance(Dictionary<string, Spot> spots, string from, string to)
    {
        Side a = spots[from].At, b = spots[to].At;
        return Maths.Hypot(b.Z - a.Z, b.Y - a.Y);
    }

    private Dictionary<string, Spot> Places(IReadOnlyDictionary<string, double> moves)
    {
        var spots = new Dictionary<string, Spot>();
        Spot Find(CarNode n)
        {
            if (spots.TryGetValue(n.Name, out var known)) return known;
            if (n.Parent is null) return spots[n.Name] = new(new(n.Pivot.Z, n.Pivot.Y), 0, 0);
            var parent = _nodes[n.Parent];
            var (at, parentFrom, parentOwn) = Find(parent);
            double from = parentFrom + parentOwn, slid = n.Joint is { Slides: true } ? Within(n, moves) : 0;
            var axis = n.Joint?.Axis ?? Vec3.Zero;
            var off = new Side(n.Pivot.Z - parent.Pivot.Z + slid * axis.Z, n.Pivot.Y - parent.Pivot.Y + slid * axis.Y).Turn(from);
            return spots[n.Name] = new(new(at.Z + off.Z, at.Y + off.Y), from, n.Hangs ? -from : n.Joint is { Slides: false, Axis.X: not 0 } ? Within(n, moves) : 0);
        }
        foreach (var n in _nodes.Values) Find(n);
        return spots;
    }

    /// <summary>
    /// The working day of a machine: where its parts are at a beat. Every part has a key position for each beat, and the last one leads back to the first.
    /// </summary>
    /// <param name="amount">From 0, at rest, to 1, hard at work.</param>
    /// <param name="closed">Lets whatever just keeps turning come round exactly at the end of the day.</param>
    public Dictionary<string, double> Work(double beat, double amount = 1, bool closed = false)
    {
        var moves = new Dictionary<string, double>();
        foreach (var n in _nodes.Values)
            if (n.Stride is { } stride) moves[n.Name] = Glide(stride, beat) * amount;
            else if (n.Cycle is { } keys)
            {
                int i = (int)Math.Floor(beat) % keys.Length;
                double t = beat % 1, soft = t * t * (3 - 2 * t);
                moves[n.Name] = (keys[i] + (keys[(i + 1) % keys.Length] - keys[i]) * soft) * amount;
            }
            else if (n.Run is { } run)
            {
                double turned = beat * (closed ? WholeTurns(run) : run);
                moves[n.Name] = amount == 1 ? turned : (turned - Maths.Round(turned / Math.PI / 2) * Math.PI * 2) * amount; // it stops the shortest way
            }
        return moves;
    }

    /// <summary>A smooth loop through all the keys (Catmull-Rom).</summary>
    private static double Glide(Stride stride, double beat)
    {
        var keys = stride.Keys;
        int n = keys.Length;
        double u = (beat / stride.Beats % 1 + 1) % 1 * n;
        int i = (int)Math.Floor(u);
        double t = u - i, a = keys[(i - 1 + n) % n], b = keys[i % n], c = keys[(i + 1) % n], d = keys[(i + 2) % n];
        return b + 0.5 * t * (c - a + t * (2 * a - 5 * b + 4 * c - d + t * (3 * (b - c) + d - a)));
    }

    private double WholeTurns(double run)
    {
        double turns = Maths.Round(run * Beats / (Math.PI * 2));
        return (turns == 0 ? Math.Sign(run) : turns) * Math.PI * 2 / Beats;
    }

    /// <summary>How many beats the working day has: as many as fit the day of every part. 0 for a car that has no work to do.</summary>
    public int Beats
    {
        get
        {
            static int Shared(int a, int b) => b == 0 ? a : Shared(b, a % b);
            if (!_nodes.Values.Any(n => n.Joint is not null)) return 0;
            int[] lengths = [.. _nodes.Values.Where(n => n.Cycle is not null || n.Stride is not null || n.Run is not null).Select(n => n.Stride?.Beats ?? n.Cycle?.Length ?? 1)];
            return lengths.Length == 0 ? 0 : lengths.Aggregate(1, (a, b) => a / Shared(a, b) * b);
        }
    }
}
