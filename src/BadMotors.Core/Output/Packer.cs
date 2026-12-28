namespace BadMotors.Core;

/// <summary>The last step: sorts faces into nodes, and per node into one buffer for each material.</summary>
internal static class Packer
{
    public static Car Pack(Workshop car, CarRecipe recipe, IReadOnlyDictionary<Material, string> colours, Drawn drawn)
    {
        var mesh = car.Mesh;
        var byPart = mesh.Faces.GroupBy(f => f.Part ?? "Body").ToDictionary(g => g.Key, g => g.ToList());
        if (byPart.Keys.FirstOrDefault(k => !car.Nodes.ContainsKey(k)) is { } orphan) throw new InvalidOperationException($"There are faces for {orphan}, but no such part.");

        // A part without faces only stays when something hangs on it.
        bool near = (recipe.Lod ?? 0) == 0; // people and cargo only matter close up
        var used = new HashSet<string> { "Body" };
        foreach (string name in byPart.Keys.Concat(near ? [.. car.Places.Select(p => p.Parent), .. car.Spaces.Select(s => s.Parent)] : []))
            for (string? n = name; n is not null; n = car.Nodes[n].Parent) used.Add(n);

        var template = new Template(mesh, car.Design);
        template.FindHidden();
        CarPart[] parts = [.. car.Nodes.Values.Where(n => used.Contains(n.Name)).Select(n => new CarPart(n, Buffers(mesh, template, byPart.GetValueOrDefault(n.Name, []), n.Pivot)))];

        Vec3 min = new(double.PositiveInfinity, double.PositiveInfinity, double.PositiveInfinity), max = -min;
        foreach (var p in mesh.Faces.SelectMany(f => f.Corners).Select(v => mesh.Points[v]))
        {
            min = new(Math.Min(min.X, p.X), Math.Min(min.Y, p.Y), Math.Min(min.Z, p.Z));
            max = new(Math.Max(max.X, p.X), Math.Max(max.Y, p.Y), Math.Max(max.Z, p.Z));
        }
        // A lifted car was built with its wheels too low; here it's put on the ground.
        double lift = car.Design.Lift;
        if (lift != 0) foreach (var node in car.Nodes.Values) node.Pivot += Vec3.Up * lift;
        (min, max) = (min + Vec3.Up * lift, max + Vec3.Up * lift);
        var made = new Car(recipe, car.Design, parts, colours, min, max, car is CarBuild body ? MakeHull(body) : drawn.Shape ?? MakeBox(min, max), (car as CarBuild)?.Damage.Odd ?? [], drawn.OpenEdges) { Data = drawn.Data, Coupling = drawn.Coupling, Offers = drawn.Offers };
        return near ? Equip(made, car) : made with { Controls = ControlFinder.Find(parts, [], null) };
    }

    /// <summary>Finds out how people use the finished car: where they sit, what they load and what they work.</summary>
    private static Car Equip(Car made, Workshop car)
    {
        var up = Vec3.Up * car.Design.Lift;
        var around = new Surroundings(made.Parts);
        var places = Seating.Find(made.Parts, car.Places.Select(p => p with { At = p.At + up }), car.Design.Width, around, car.Design.Shape, made.Data?.On);
        var controls = ControlFinder.Find(made.Parts, places, around);
        return made with
        {
            Places = [.. places.Select(p => p with { Controls = [.. controls.Where(c => c.By.Contains(p.Name)).Select(c => c.Id)] })],
            Spaces = Stowage.Measure(made.Parts, [.. car.Spaces.Select(s => s with { Floor = s.Floor + up })]),
            Controls = controls,
        };
    }

    /// <summary>A buffer that's still growing. Vertices that agree to a tenth of a millimetre are shared.</summary>
    private sealed class Buffer
    {
        private readonly Dictionary<(long, long, long, long, long, long, long, long), ushort> _known = [];
        public readonly List<float> Positions = [], Normals = [], Uvs = [];
        public readonly List<ushort> Indices = [];

        public ushort Vertex(Vec3 p, Vec3 n, double u, double v)
        {
            static long Key(double x) => (long)Maths.Round(x * 1e4);
            var key = (Key(p.X), Key(p.Y), Key(p.Z), Key(n.X), Key(n.Y), Key(n.Z), Key(u), Key(v));
            if (_known.TryGetValue(key, out ushort id)) return id;
            _known[key] = id = checked((ushort)_known.Count);
            Positions.AddRange([(float)p.X, (float)p.Y, (float)p.Z]);
            Normals.AddRange([(float)n.X, (float)n.Y, (float)n.Z]);
            Uvs.AddRange([(float)u, (float)v]);
            return id;
        }
    }

    private static Primitive[] Buffers(Mesh mesh, Template template, List<Face> faces, Vec3 pivot)
    {
        var buffers = new OrderedDictionary<Material, Buffer>();
        foreach (var f in faces)
        {
            if (mesh.AreaNormal(f).Length < 1e-9) continue; // squeezed flat by a slider
            if (!buffers.TryGetValue(f.Material, out var buffer)) buffers[f.Material] = buffer = new();
            var (flat, view) = template.PlaceOf(f);
            bool hidden = template.IsHidden(f);
            Vec3[] p = [.. f.Corners.Select(v => mesh.Points[v])];
            ushort[] ids = [.. p.Select((point, i) =>
            {
                var normal = f.Normals is { } n && Vec3.Dot(n[i], n[i]) > 0.25 ? n[i] : flat;
                var (u, v) = template.Uv(point, view, hidden);
                return buffer.Vertex(point - pivot, normal, u, 1 - v);
            })];
            // Quads are split along the shorter diagonal: rounder corners, no dents.
            if (ids.Length == 4 && (p[1] - p[3]).Length < (p[0] - p[2]).Length - 1e-6) buffer.Indices.AddRange([ids[0], ids[1], ids[3], ids[1], ids[2], ids[3]]);
            else for (int i = 1; i + 1 < ids.Length; i++) buffer.Indices.AddRange([ids[0], ids[i], ids[i + 1]]);
        }
        return [.. buffers.Select(b => new Primitive(b.Key, [.. b.Value.Positions], [.. b.Value.Normals], [.. b.Value.Uvs], [.. b.Value.Indices]))];
    }

    private static Hull MakeBox(Vec3 min, Vec3 max)
    {
        double low = Math.Max(0, min.Y);
        double[] points = [.. new[] { low, max.Y }.SelectMany(y => new[] { min.X, y, max.Z, max.X, y, max.Z, max.X, y, min.Z, min.X, y, min.Z })];
        return new([.. points.Select(v => (float)v)], [0, 1, 5, 0, 5, 4, 1, 2, 6, 1, 6, 5, 2, 3, 7, 2, 7, 6, 3, 0, 4, 3, 4, 7, 0, 3, 2, 0, 2, 1, 4, 5, 6, 4, 6, 7]);
    }

    /// <summary>Three rectangles on top of each other: the floor, the widest part of the body, and the roof.</summary>
    private static Hull MakeHull(CarBuild car)
    {
        var (d, z) = (car.Design, car.Skin.Places);
        double half = Math.Max(d.Width, d.LoadW ?? 0) / 2, belt = Math.Max(d.CowlY, d.BeltRearY);
        static double[] Ring(double x, double y, double back, double front) => [-x, y, front, x, y, front, x, y, back, -x, y, back];
        double[] points =
        [
            .. Ring(half * 0.94, d.Clearance, z.Tail + 0.08, z.Nose - 0.08),
            .. Ring(half, belt * 0.8, z.Tail, z.Nose),
            .. Ring(d.LoadW is not null ? half * 0.9 : d.Width / 2 - d.Tumblehome, d.Height, Math.Min(z.RoofRear, z.RoofFront - 0.3), z.RoofFront),
        ];
        var indices = new List<int>();
        for (int ring = 0; ring < 2; ring++)
            for (int i = 0; i < 4; i++)
            {
                int a = ring * 4 + i, b = ring * 4 + (i + 1) % 4;
                indices.AddRange([a, b, b + 4, a, b + 4, a + 4]);
            }
        indices.AddRange([0, 3, 2, 0, 2, 1, 8, 9, 10, 8, 10, 11]);
        return new([.. points.Select(v => (float)v)], [.. indices.Select(i => (ushort)i)]);
    }
}
