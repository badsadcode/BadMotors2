using System.Text.Json;
using System.Text.Json.Nodes;

namespace BadMotors.Core;

/// <summary>
/// Compares two GLB files of the same car, usually one from the old version and one from this one. Order counts: nodes, materials per node, vertices and triangles all have to be the same.
/// Left out on purpose, because they come with a later stage: the places for seats and cargo (nodes Place_* and Space_*) and their numbers in the vehicle data.
/// </summary>
public static class GlbCheck
{
    /// <summary>Largest differences that count as equal: metres, length of a normal, share of the template, and any other number.</summary>
    private const double PositionTolerance = 1e-5, NormalTolerance = 1e-3, UvTolerance = 1e-5, NumberTolerance = 1e-6;

    /// <param name="Problems">What's different, one line for each. Empty means the cars are the same.</param>
    /// <param name="Mirrored">Meshes in which some triangles are on the other side of the car, see <see cref="IsMirrored"/>.</param>
    public sealed record Result(List<string> Problems, List<string> Mirrored)
    {
        public bool Same => Problems.Count == 0;
    }

    public static Result Compare(GlbFile old, GlbFile mine)
    {
        var mirrored = new List<string>();
        var problems = new List<string>();
        GlbFile.Node[] a = [.. old.Nodes.Where(n => !IsLater(n.Name))], b = [.. mine.Nodes.Where(n => !IsLater(n.Name))];
        if (!a.Select(n => n.Name).SequenceEqual(b.Select(n => n.Name)))
        {
            string[] missing = [.. a.Select(n => n.Name).Except(b.Select(n => n.Name))], extra = [.. b.Select(n => n.Name).Except(a.Select(n => n.Name))];
            problems.Add($"nodes: missing [{string.Join(", ", missing)}], too many [{string.Join(", ", extra)}]{(missing.Length + extra.Length == 0 ? ", only the order differs" : "")}");
        }
        foreach (var n in a)
            if (b.FirstOrDefault(m => m.Name == n.Name) is { } m) CompareNode(n, m, problems, mirrored);

        CompareJson("vehicle", WithoutLater(old.Vehicle), WithoutLater(mine.Vehicle), problems);
        CompareJson("recipe", old.Recipe, mine.Recipe, problems);
        foreach (string name in old.Materials.Keys.Union(mine.Materials.Keys))
            CompareJson("material " + name, old.Materials.GetValueOrDefault(name), mine.Materials.GetValueOrDefault(name), problems);
        if ((old.Animations?.Count ?? 0) != (mine.Animations?.Count ?? 0)) problems.Add("animations: the numbers differ");
        return new(problems, mirrored);
    }

    private static bool IsLater(string node) => node.StartsWith("Place_") || node.StartsWith("Space_");

    private static JsonNode WithoutLater(JsonNode vehicle)
    {
        var copy = vehicle.DeepClone().AsObject();
        copy.Remove("seats");
        copy.Remove("spaces");
        return copy;
    }

    private static void CompareNode(GlbFile.Node a, GlbFile.Node b, List<string> problems, List<string> mirrored)
    {
        if (a.Parent != b.Parent) problems.Add($"{a.Name}: hangs on {b.Parent} instead of {a.Parent}");
        if (!((a.Position - b.Position).Length <= PositionTolerance)) problems.Add($"{a.Name}: its pivot is {(a.Position - b.Position).Length * 1000:F3} mm off");
        CompareJson(a.Name, a.Extras, b.Extras, problems);
        string[] materials = [.. a.Primitives.Select(p => p.Material)], others = [.. b.Primitives.Select(p => p.Material)];
        if (!materials.SequenceEqual(others))
        {
            problems.Add($"{a.Name}: materials [{string.Join(", ", others)}] instead of [{string.Join(", ", materials)}]");
            return;
        }
        foreach (var (p, q) in a.Primitives.Zip(b.Primitives))
        {
            string name = $"{a.Name}/{p.Material}";
            if (p.Positions.Length != q.Positions.Length || p.Indices.Length != q.Indices.Length)
            {
                problems.Add($"{name}: {q.Positions.Length / 3} points and {q.Indices.Length / 3} triangles instead of {p.Positions.Length / 3} and {p.Indices.Length / 3}");
                continue;
            }
            var found = new List<string>();
            int wrong = p.Indices.Zip(q.Indices).Count(i => i.First != i.Second);
            if (wrong > 0) found.Add($"{name}: {wrong} of {p.Indices.Length} indices differ");
            CompareNumbers($"{name} positions", p.Positions, q.Positions, PositionTolerance, found);
            CompareNumbers($"{name} normals", p.Normals, q.Normals, NormalTolerance, found);
            CompareNumbers($"{name} template", p.Uvs, q.Uvs, UvTolerance, found);
            if (found.Count > 0 && name == "Body/Interior" && IsMirrored(p, q)) mirrored.Add(name); else problems.AddRange(found);
        }
    }

    private readonly record struct Corner(Vec3 Position, Vec3 Normal);

    /// <summary>
    /// The bulkhead of the cabin is filled by cutting off the shortest triangle again and again. On a symmetrical car the same triangle on the left and on the right is equally short,
    /// and the last binary digit decides which one goes first. Both answers are equally good. So two meshes also count as the same when every triangle that only one of them has
    /// is the exact mirror image of one that only the other has.
    /// </summary>
    private static bool IsMirrored(GlbFile.Primitive a, GlbFile.Primitive b)
    {
        List<Corner[]> left = Triangles(a), right = Triangles(b);
        left.RemoveAll(t => RemoveFirst(right, u => AreSame(t, u)));
        // Seen in a mirror a triangle goes round the other way.
        left.RemoveAll(t => RemoveFirst(right, u => AreSame([.. t.Reverse().Select(c => new Corner(c.Position.OnSide(-1), c.Normal.OnSide(-1)))], u)));
        return left.Count == 0 && right.Count == 0;
    }

    private static bool RemoveFirst(List<Corner[]> list, Predicate<Corner[]> which)
    {
        int i = list.FindIndex(which);
        if (i >= 0) list.RemoveAt(i);
        return i >= 0;
    }

    private static List<Corner[]> Triangles(GlbFile.Primitive p) => [.. p.Indices.Chunk(3).Select(t => t.Select(i => new Corner(At(p.Positions, i), At(p.Normals, i))).ToArray())];

    private static Vec3 At(float[] values, int i) => new(values[i * 3], values[i * 3 + 1], values[i * 3 + 2]);

    /// <summary>Two triangles are the same whichever corner they start with.</summary>
    private static bool AreSame(Corner[] a, Corner[] b) => Enumerable.Range(0, 3).Any(start => Enumerable.Range(0, 3).All(i =>
    {
        Corner p = a[i], q = b[(i + start) % 3];
        return (p.Position - q.Position).Length <= 2 * PositionTolerance && (p.Normal - q.Normal).Length <= 2 * NormalTolerance;
    }));

    private static void CompareNumbers(string what, float[] a, float[] b, double tolerance, List<string> problems)
    {
        if (a.Length != b.Length) { problems.Add($"{what}: {b.Length} numbers instead of {a.Length}"); return; }
        double worst = 0;
        int count = 0;
        for (int i = 0; i < a.Length; i++)
        {
            double off = Math.Abs((double)a[i] - b[i]);
            if (off <= tolerance) continue; // written like this, NaN counts as different
            count++;
            worst = Math.Max(worst, off);
        }
        if (count > 0) problems.Add($"{what}: {count} of {a.Length} numbers differ, by up to {worst:G3}");
    }

    private static void CompareJson(string where, JsonNode? a, JsonNode? b, List<string> problems)
    {
        switch (a, b)
        {
            case (null, null): return;
            case (JsonObject x, JsonObject y):
                foreach (string key in x.Select(p => p.Key).Union(y.Select(p => p.Key))) CompareJson($"{where}.{key}", x[key], y[key], problems);
                return;
            case (JsonArray x, JsonArray y) when x.Count == y.Count:
                for (int i = 0; i < x.Count; i++) CompareJson($"{where}[{i}]", x[i], y[i], problems);
                return;
            case (JsonValue x, JsonValue y) when x.GetValueKind() == JsonValueKind.Number && y.GetValueKind() == JsonValueKind.Number:
                if (!(Math.Abs(x.GetValue<double>() - y.GetValue<double>()) <= NumberTolerance)) problems.Add($"{where}: {y} instead of {x}");
                return;
            default:
                if (!JsonNode.DeepEquals(a, b)) problems.Add($"{where}: {b?.ToJsonString() ?? "nothing"} instead of {a?.ToJsonString() ?? "nothing"}");
                return;
        }
    }
}
