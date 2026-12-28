using System.Numerics;
using BadMotors.Core;

namespace BadMotors.Rendering;

/// <summary>
/// Things that are only shown and never exported: a plain figure in every place for a person with a disc where they get out, and a see-through box in every room for cargo.
/// </summary>
internal static class Figures
{
    private static readonly Dictionary<string, Vector3> RoleColours = new() { ["driver"] = Colour("#e8622c"), ["copilot"] = Colour("#e0a02c"), ["passenger"] = Colour("#3f8fd0"), ["crew"] = Colour("#4aa36a") };
    private static readonly Dictionary<string, Vector3> KindColours = new()
    {
        ["trunk"] = Colour("#e0a02c"), ["bed"] = Colour("#3f8fd0"), ["hold"] = Colour("#4aa36a"), ["deck"] = Colour("#8a6fd0"), ["tank"] = Colour("#c23b4e"), ["container"] = Colour("#e8622c"),
    };
    /// <summary>Whoever works a gun or a ladder.</summary>
    private static readonly Vector3 Operator = Colour("#c23b4e");

    private static Vector3 Colour(string hex)
    {
        var (r, g, b) = GlbWriter.Linear(hex);
        return new((float)r, (float)g, (float)b);
    }

    private static Vector3 Float(Vec3 v) => new((float)v.X, (float)v.Y, (float)v.Z);

    public static List<ModelPart> People(Car car)
    {
        var parts = new List<ModelPart>();
        foreach (var place in car.Places)
        {
            var look = new Surface(RoleColours.GetValueOrDefault(place.Role, Operator), 0, 0.7f, 1, -1);
            parts.Add(new(place.Name, place.Parent, Float(place.Position), null, [Person(place.Pose).Turned((float)place.Turn).ToMesh(look)]));
            var exit = Float(place.Exit);
            if (parts.Any(p => p.Parent is null && p.Pivot == exit)) continue; // neighbours get out at the same spot
            var disc = new Shape();
            disc.Limb(new(0, 0.005f, 0), new(0, 0.025f, 0), 0.25f, round: false);
            parts.Add(new(place.Name + "_Exit", null, exit, null, [disc.ToMesh(look)]));
        }
        return parts;
    }

    public static List<ModelPart> Cargo(Car car) => [.. car.Spaces.Select(s =>
    {
        var box = new Shape();
        box.Box(Float(s.Size));
        return new ModelPart(s.Name, s.Parent, Float(s.Position), null, [box.ToMesh(new(KindColours[s.Kind], 0, 0.9f, 0.4f, -1))]);
    })];

    /// <summary>A person of ordinary size, looking along +Z from the spot that carries them.</summary>
    private static Shape Person(string pose)
    {
        var body = new Shape();
        foreach (float x in new[] { 0.09f, -0.09f })
            switch (pose)
            {
                case "stand": body.Limb(new(x, 0.08f, 0), new(x, 0.86f, 0), 0.075f); break;
                case "lie": body.Limb(new(x, 0.1f, -0.05f), new(x, 0.1f, -0.78f), 0.07f); break;
                default:
                    body.Limb(new(x * 0.6f, 0.09f, 0), new(x, 0.1f, 0.42f), 0.07f);
                    body.Limb(new(x, 0.08f, 0.42f), new(x, -0.3f, 0.46f), 0.055f);
                    break;
            }
        var (hip, chest, head, thick) = pose switch
        {
            "stand" => (new Vector3(0, 1, 0), new Vector3(0, 1.36f, 0), new Vector3(0, 1.66f, 0.01f), 0.15f),
            "lie" => (new Vector3(0, 0.14f, 0.1f), new Vector3(0, 0.14f, 0.45f), new Vector3(0, 0.14f, 0.74f), 0.14f),
            _ => (new Vector3(0, 0.14f, -0.03f), new Vector3(0, 0.42f, -0.1f), new Vector3(0, 0.68f, -0.1f), 0.135f),
        };
        body.Limb(hip, chest, thick);
        body.Limb(head, head + new Vector3(0, 0.001f, 0), 0.11f);
        return body;
    }

    private sealed class Shape
    {
        private const int Around = 12, Bend = 4;
        private List<Vector3> _points = [], _normals = [];
        private readonly List<int> _indices = [];

        /// <summary>A bar between two points, with round ends or flat ones.</summary>
        public void Limb(Vector3 from, Vector3 to, float radius, bool round = true)
        {
            var along = Vector3.Normalize(to - from);
            var x = Vector3.Normalize(Vector3.Cross(MathF.Abs(along.Y) > 0.9f ? Vector3.UnitZ : Vector3.UnitY, along));
            var y = Vector3.Cross(along, x);
            // Rings from one end to the other: where, how wide, and how much their normals point along the bar.
            var rings = new List<(Vector3 Centre, float Radius, float Lean)>();
            if (round)
                foreach (var (centre, start) in new[] { (from, -Bend), (to, 0) })
                    for (int i = 0; i <= Bend; i++)
                    {
                        float a = (start + i) * MathF.PI / 2 / Bend;
                        rings.Add((centre + along * (MathF.Sin(a) * radius), MathF.Cos(a) * radius, MathF.Sin(a)));
                    }
            else rings.AddRange([(from, 0, -1), (from, radius, -1), (from, radius, 0), (to, radius, 0), (to, radius, 1), (to, 0, 1)]);
            int first = _points.Count;
            foreach (var (centre, wide, lean) in rings)
                for (int i = 0; i < Around; i++)
                {
                    float a = i * MathF.Tau / Around;
                    var way = x * MathF.Cos(a) + y * MathF.Sin(a);
                    _points.Add(centre + way * wide);
                    _normals.Add(way * MathF.Sqrt(1 - lean * lean) + along * lean);
                }
            for (int r = 0; r + 1 < rings.Count; r++)
                for (int i = 0; i < Around; i++)
                {
                    int a = first + r * Around + i, b = first + r * Around + (i + 1) % Around;
                    _indices.AddRange([a, b, b + Around, a, b + Around, a + Around]);
                }
        }

        /// <summary>A box that stands on the middle of its floor.</summary>
        public void Box(Vector3 size)
        {
            foreach (var n in new[] { Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ, -Vector3.UnitX, -Vector3.UnitY, -Vector3.UnitZ })
            {
                Vector3 u = new(MathF.Abs(n.Y), MathF.Abs(n.Z), MathF.Abs(n.X)), v = Vector3.Cross(n, u);
                int first = _points.Count;
                foreach (var (p, q) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) })
                {
                    _points.Add((n + u * p + v * q) * size / 2 + new Vector3(0, size.Y / 2, 0));
                    _normals.Add(n);
                }
                _indices.AddRange([first, first + 1, first + 2, first, first + 2, first + 3]);
            }
        }

        public Shape Turned(float angle)
        {
            var turn = Matrix4x4.CreateRotationY(angle);
            (_points, _normals) = ([.. _points.Select(p => Vector3.Transform(p, turn))], [.. _normals.Select(n => Vector3.TransformNormal(n, turn))]);
            return this;
        }

        public ModelMesh ToMesh(Surface look) => new(look, Flat(_points), Flat(_normals), [], [.. _indices]);
        private static float[] Flat(List<Vector3> list) => [.. list.SelectMany(v => new[] { v.X, v.Y, v.Z })];
    }
}
