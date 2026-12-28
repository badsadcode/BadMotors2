namespace BadMotors.Core;

/// <summary>How one part moves during an animation, in the terms of glTF: for every moment a quaternion, a place beside its parent or a scale. Null when that never changes.</summary>
public sealed record AnimationTrack(string Node, float[]? Rotations, float[]? Translations, float[]? Scales);

/// <summary>
/// A movement that a game can play without any code of ours: the rams already follow. There's one for each control, and "Work", the car's whole working day.
/// </summary>
/// <param name="Times">The moments in seconds.</param>
public sealed record Animation(string Name, bool Loops, float[] Times, IReadOnlyList<AnimationTrack> Tracks)
{
    /// <summary>Beats of the working day in a second, moments in a beat, and moments from one end of a control to the other.</summary>
    public const double Tempo = 0.9;
    private const int PerBeat = 8, PerStroke = 12;

    public static List<Animation> Of(Car car)
    {
        var motion = new Motion(car);
        var list = new List<Animation>();
        void Film(string name, bool loops, IEnumerable<double> times, Func<int, IReadOnlyDictionary<string, double>> at)
        {
            float[] moments = [.. times.Select(t => (float)t)];
            var tracks = Follow(car, [.. moments.Select((_, i) => motion.Pose(at(i)))]);
            if (tracks.Count > 0) list.Add(new(name, loops, moments, tracks));
        }

        foreach (var c in car.Controls)
        {
            IReadOnlyDictionary<string, double> Moved(double value) => c.Moved(value).ToDictionary(m => m.Node, m => m.Amount);
            if (c.Kind == ControlKind.Spin)
            {
                int n = 8 * (int)c.Parts.Max(p => Math.Abs(p.High));
                Film(c.Id, true, Enumerable.Range(0, n + 1).Select(i => (double)i / n), i => Moved((double)i / n * Math.PI * 2));
            }
            else
            {
                int from = c.FromBothSides ? -1 : 0;
                Film(c.Id, false, Enumerable.Range(0, (1 - from) * PerStroke + 1).Select(i => (double)i / PerStroke), i => Moved(from + (double)i / PerStroke));
            }
        }
        if (motion.Beats is > 0 and int beats)
            Film("Work", true, Enumerable.Range(0, beats * PerBeat + 1).Select(i => (double)i / PerBeat / Tempo), i => motion.Work((double)i / PerBeat, closed: true));
        return list;
    }

    /// <summary>Only the parts that really move.</summary>
    private static List<AnimationTrack> Follow(Car car, Dictionary<string, PartPose>[] shots)
    {
        var pivots = car.Parts.ToDictionary(p => p.Node.Name, p => p.Node.Pivot);
        var tracks = new List<AnimationTrack>();
        foreach (var part in car.Parts)
        {
            var n = part.Node;
            PartPose[] all = [.. shots.Select(s => s.TryGetValue(n.Name, out var pose) ? pose : new PartPose(Vec3.Up, 0, 0))];
            var home = n.Pivot - (n.Parent is null ? Vec3.Zero : pivots[n.Parent]);
            float[]? rotations = all.Any(p => Math.Abs(p.Turn) > 1e-5) ? Rotations(all) : null;
            float[]? translations = all.Any(p => Math.Abs(p.Move) > 1e-5)
                ? [.. all.Select(p => home + p.Axis * p.Move).SelectMany(v => new[] { (float)v.X, (float)v.Y, (float)v.Z })] : null;
            float[]? scales = all.Any(p => Math.Abs(p.Stretch - 1) > 1e-5) ? [.. all.SelectMany(p => new[] { 1, (float)p.Stretch, 1 })] : null;
            if (rotations is not null || translations is not null || scales is not null) tracks.Add(new(n.Name, rotations, translations, scales));
        }
        return tracks;
    }

    private static float[] Rotations(PartPose[] poses)
    {
        var values = new List<float>();
        double[]? last = null;
        foreach (var p in poses)
        {
            double s = Math.Sin(p.Turn / 2) / p.Axis.Length;
            double[] q = [p.Axis.X * s, p.Axis.Y * s, p.Axis.Z * s, Math.Cos(p.Turn / 2)];
            if (last is not null && q.Zip(last).Sum(v => v.First * v.Second) < 0) q = [.. q.Select(v => -v)]; // the same turn, but the short way round from the last one
            values.AddRange(q.Select(v => (float)v));
            last = q;
        }
        return [.. values];
    }
}
