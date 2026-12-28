namespace BadMotors.Core;

/// <summary>What cutting a panel free leaves: the folded edge on the panel and the jamb on the body.</summary>
public sealed record PanelCut(List<Face> Fold, List<Face> Jamb);

/// <summary>The inside of a wall: every face with the outside face it lies behind (or null), and for each vertex outside its twin inside.</summary>
public sealed record Lining(List<(Face Face, Face? Source)> Faces, IReadOnlyDictionary<int, int> TwinOf);

/// <summary>Cutting parts out of the skin. New faces are always sewn to the old edges, so nothing can gape.</summary>
public sealed partial class Mesh
{
    /// <summary>The direction from a rim edge towards the middle of its region, along the surface.</summary>
    private Vec3 Inward(RimEdge e) => Vec3.Cross((e.NormalA + e.NormalB).Unit(), Points[e.B] - Points[e.A]).Unit();

    /// <summary>The way a rim vertex moves when both edges that meet there move inwards by `width`.</summary>
    private static Vec3 Corner(Vec3 a, Vec3 b, double width) => (a + b) * (width / Math.Max(0.5, 1 + Vec3.Dot(a, b)));

    /// <summary>
    /// Shrinks a region by `width` along its own surface and sinks it by `depth`. The strip that appears is sewn to the old rim.
    /// Returns the faces of that strip.
    /// </summary>
    public List<Face> Inset(IReadOnlyList<Face> faces, double width, double depth, Material ring, Material? wall = null, FaceTag? tag = null)
    {
        if (faces.Count == 0) return [];
        var edges = Rim(faces);
        var before = new Dictionary<int, RimEdge>();
        foreach (var e in edges) before[e.B] = e;
        var normals = SumOfNormals(faces);
        Dictionary<int, int> middle = [], low = [];
        foreach (var e in edges)
        {
            Vec3 after = Inward(e), previous = before.TryGetValue(e.A, out var p) ? Inward(p) : after;
            var moved = Points[e.A] + Corner(previous, after, width);
            middle[e.A] = width != 0 ? Loose(moved) : e.A;
            low[e.A] = depth != 0 ? Loose(moved - normals[e.A].Unit() * depth) : middle[e.A];
        }

        var made = new List<Face?>();
        tag ??= faces[0].Tag;
        foreach (var e in edges)
        {
            if (width != 0) made.Add(Add([e.A, e.B, middle[e.B], middle[e.A]], ring, tag, [e.NormalA, e.NormalB, e.NormalB, e.NormalA]));
            if (depth != 0) made.Add(Add([middle[e.A], middle[e.B], low[e.B], low[e.A]], wall ?? ring, tag));
        }

        if (depth != 0)
            foreach (var (v, n) in normals) if (!low.ContainsKey(v)) low[v] = Loose(Points[v] - n.Unit() * depth);
        foreach (var f in faces) f.Corners = [.. f.Corners.Select(v => low.GetValueOrDefault(v, v))];
        return [.. made.OfType<Face>()];
    }

    /// <summary>
    /// Cuts a region free as its own panel: a hairline gap, a folded edge on the panel and a jamb on the body.
    /// Normals stay as they were, so highlights still run straight across the gap.
    /// Where there's a lining, both edges end exactly on it instead of at a fixed depth.
    /// </summary>
    public PanelCut Cut(IReadOnlyList<Face> faces, double gap, double foldDepth, double jambDepth, Material fold, Material jamb, IReadOnlyDictionary<int, int>? lining = null)
    {
        var edges = Rim(faces);
        var before = new Dictionary<int, RimEdge>();
        foreach (var e in edges) before[e.B] = e;
        Dictionary<int, int> own = [], back = [], body = [];
        foreach (var e in edges)
        {
            bool joined = before.TryGetValue(e.A, out var p);
            Vec3 after = Inward(e), previous = joined ? Inward(p) : after;
            var moved = Points[e.A] + Corner(previous, after, gap);
            var normal = (e.NormalA + (joined ? p.NormalB : e.NormalA)).Unit();
            Vec3? wall = lining is not null && lining.TryGetValue(e.A, out int twin) ? Points[twin] - Points[e.A] : null;
            own[e.A] = Loose(moved);
            back[e.A] = Loose(moved + (wall is { } w ? w * 0.7 : normal * -foldDepth));
            body[e.A] = Loose(Points[e.A] + (wall ?? normal * -jambDepth));
        }

        List<Face?> folds = [], jambs = [];
        foreach (var e in edges)
        {
            if (foldDepth != 0) folds.Add(Add([own[e.B], own[e.A], back[e.A], back[e.B]], fold, FaceTag.Hidden));
            if (jambDepth != 0) jambs.Add(Add([e.A, e.B, body[e.B], body[e.A]], jamb, FaceTag.Hidden));
        }
        foreach (var f in faces) f.Corners = [.. f.Corners.Select(v => own.GetValueOrDefault(v, v))];
        return new([.. folds.OfType<Face>()], [.. jambs.OfType<Face>()]);
    }

    /// <summary>
    /// The inside of a wall: `faces` again, turned round and moved `depth` inwards, still welded to each other.
    /// `walls` are the sunk edges round window panes; the lining runs up to the pane along them.
    /// What's still open at the ends is closed with a flat bulkhead that stands no further forward than `front`: from anything beyond that, a shelf leads back to it.
    /// </summary>
    public Lining Line(IReadOnlyList<Face> faces, IReadOnlyList<Face> walls, double depth, Material material, double front)
    {
        var twin = new Dictionary<int, int>();
        foreach (var (v, n) in SumOfNormals(faces)) twin[v] = Loose(Points[v] - n.Unit() * depth);
        var made = new List<(Face, Face?)>();
        void Put(int[] corners, Vec3[]? normals, Face? source)
        {
            if (normals is null && AreaNormal(corners).Length < 1e-7) return;
            if (Add(corners, material, FaceTag.Hidden, normals) is { } f) made.Add((f, source));
        }

        foreach (var f in faces) Put([.. f.Corners.Reverse().Select(v => twin[v])], f.Normals?.Reverse().Select(n => -n).ToArray(), f);
        var pane = new HashSet<int>();
        foreach (var f in walls)
        {
            int a = f.Corners[0], b = f.Corners[1], lowB = f.Corners[2], lowA = f.Corners[3];
            pane.Add(lowA);
            pane.Add(lowB);
            Put([lowA, lowB, twin[b], twin[a]], null, f);
        }

        // Walk along the open edges and close every loop. Each vertex is a stack, because two loops may touch in one.
        var next = new OrderedDictionary<int, Stack<int>>();
        foreach (var e in Rim([.. made.Select(m => m.Item1)]))
        {
            if (pane.Contains(e.A) && pane.Contains(e.B)) continue;
            if (!next.TryGetValue(e.B, out var stack)) next[e.B] = stack = [];
            stack.Push(e.A);
        }
        foreach (var (start, ways) in next)
            while (ways.Count > 0)
            {
                var loop = new List<int>();
                int? v = start;
                do
                {
                    loop.Add(v.Value);
                    v = next.TryGetValue(v.Value, out var onwards) && onwards.TryPop(out int to) ? to : null;
                } while (v is not null && v != start);
                if (v == start && loop.Count >= 3) CloseLoop(loop);
            }
        return new(made, twin);

        void CloseLoop(List<int> loop)
        {
            List<int> flat = [.. loop.Select(q => Points[q].Z > front ? Loose(Points[q] with { Z = front }) : q)];
            for (int i = 0; i < loop.Count; i++)
            {
                int j = (i + 1) % loop.Count;
                if (flat[i] != loop[i] || flat[j] != loop[j]) Put([loop[i], loop[j], flat[j], flat[i]], null, null);
            }
            foreach (var triangle in FillLoop(flat)) Put(triangle, null, null);
        }
    }

    /// <summary>Triangles that fill a loop of vertices, as long as it doesn't cross itself when seen along the car.</summary>
    private List<int[]> FillLoop(List<int> loop)
    {
        double Turn(int a, int b, int c) => (Points[b].X - Points[a].X) * (Points[c].Y - Points[a].Y) - (Points[b].Y - Points[a].Y) * (Points[c].X - Points[a].X);
        double area = 0;
        for (int i = 0; i < loop.Count; i++)
        {
            Vec3 p = Points[loop[i]], q = Points[loop[(i + 1) % loop.Count]];
            area += p.X * q.Y - q.X * p.Y;
        }
        int way = area < 0 ? -1 : 1;
        List<int> left = [.. loop];
        var triangles = new List<int[]>();
        while (left.Count > 3)
        {
            // Cut off the ear with the shortest open side.
            int best = -1;
            double shortest = double.PositiveInfinity;
            for (int i = 0; i < left.Count; i++)
            {
                int a = left[(i + left.Count - 1) % left.Count], b = left[i], c = left[(i + 1) % left.Count];
                if (Turn(a, b, c) * way < 0) continue;
                if (left.Any(q => q != a && q != b && q != c && Turn(a, b, q) * way >= 0 && Turn(b, c, q) * way >= 0 && Turn(c, a, q) * way >= 0)) continue;
                double length = (Points[a] - Points[c]).Length;
                if (length < shortest) (shortest, best) = (length, i);
            }
            if (best < 0) best = 0;
            triangles.Add([left[(best + left.Count - 1) % left.Count], left[best], left[(best + 1) % left.Count]]);
            left.RemoveAt(best);
        }
        triangles.Add([.. left]);
        return triangles;
    }
}
