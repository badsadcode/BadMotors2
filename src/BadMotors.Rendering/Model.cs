using System.Numerics;
using System.Text.Json.Nodes;
using BadMotors.Core;

namespace BadMotors.Rendering;

/// <summary>What a surface looks like. The colour is linear, as in a GLB.</summary>
/// <param name="ClearCoat">Roughness of the lacquer on top, or below 0 for none.</param>
public readonly record struct Surface(Vector3 Colour, float Metal, float Rough, float Opacity, float ClearCoat);

/// <summary>The pictures of a painted surface, RGBA8 with the top row first: its colour, and lacquer (red), roughness (green) and metal (blue).</summary>
public sealed record ModelTexture(int Width, int Height, byte[] Colour, byte[] Finish);

/// <param name="Uvs">Places on the texture, or empty for something that has none.</param>
public sealed record ModelMesh(Surface Surface, float[] Positions, float[] Normals, float[] Uvs, int[] Indices, ModelTexture? Texture = null);

/// <summary>How a door or lid opens: by `Max` radians about `Axis`, or by `Max` metres along it.</summary>
public sealed record Opening(Vector3 Axis, float Max, bool Slides);

/// <param name="Pivot">Measured from the origin of the car.</param>
public sealed record ModelPart(string Name, string? Parent, Vector3 Pivot, Opening? Opening, IReadOnlyList<ModelMesh> Meshes);

/// <summary>What the renderer draws. It can be made from a fresh car or from a GLB, so files of the old version can be seen in the same light as ours.</summary>
public sealed class Model
{
    private readonly Dictionary<string, ModelPart> _byName;

    public IReadOnlyList<ModelPart> Parts { get; }
    /// <summary>The physics shape, if there is one.</summary>
    public ModelMesh? Hull { get; }
    /// <summary>Figures in the places for people, and boxes in the rooms for cargo. They aren't part of the car.</summary>
    public IReadOnlyList<ModelPart> People { get; private init; } = [];
    public IReadOnlyList<ModelPart> Cargo { get; private init; } = [];
    /// <summary>True for a boat: y = 0 is the surface of the water then, not the ground.</summary>
    public bool OnWater { get; private init; }
    public Vector3 Min { get; }
    public Vector3 Max { get; }
    public int Triangles => Parts.Sum(p => p.Meshes.Sum(m => m.Indices.Length / 3));

    private Model(IReadOnlyList<ModelPart> parts, ModelMesh? hull)
    {
        (Parts, Hull, _byName) = (parts, hull, parts.ToDictionary(p => p.Name));
        (Min, Max) = (new(float.MaxValue), new(float.MinValue));
        foreach (var part in parts)
            foreach (var mesh in part.Meshes)
                for (int i = 0; i < mesh.Positions.Length; i += 3)
                {
                    var p = part.Pivot + new Vector3(mesh.Positions[i], mesh.Positions[i + 1], mesh.Positions[i + 2]);
                    (Min, Max) = (Vector3.Min(Min, p), Vector3.Max(Max, p));
                }
    }

    /// <param name="paint">From <see cref="CarPaint.Of"/>. Null shows the car in its plain colours.</param>
    public static Model Of(Car car, CarPaint? paint)
    {
        var textures = paint?.Textures.ToDictionary(t => t.Key, t => new ModelTexture(t.Value.Width, t.Value.Height, WithAlpha(t.Value.Rgb), WithAlpha(t.Value.Surface))) ?? [];
        Surface Look(Material material)
        {
            var look = car.LookOf(material);
            var (r, g, b) = GlbWriter.Linear(look.Colour);
            return new(new((float)r, (float)g, (float)b), (float)look.Metal, (float)look.Rough, (float)look.Opacity, (float)(look.ClearCoat ?? -1));
        }
        return new(
            [.. car.Parts.Select(p => new ModelPart(p.Node.Name, p.Node.Parent, Float(p.Node.Pivot), OpeningOf(p.Node),
                [.. p.Primitives.Select(q => new ModelMesh(Look(q.Material), q.Positions, q.Normals, q.Uvs, [.. q.Indices.Select(i => (int)i)], textures.GetValueOrDefault(q.Material)))]))],
            new(default, car.Hull.Positions, [], [], [.. car.Hull.Indices.Select(i => (int)i)]))
        {
            People = Figures.People(car), Cargo = Figures.Cargo(car), OnWater = car.Data?.On == "water",
        };
    }

    private static Opening? OpeningOf(CarNode n) =>
        n.Hinge is { } hinge ? new(Float(hinge.Axis), (float)hinge.Max, false) : n.Slide is { } slide ? new(Float(slide.Axis), (float)slide.Max, true) : null;

    private static byte[] WithAlpha(byte[] rgb)
    {
        var rgba = new byte[rgb.Length / 3 * 4];
        for (int i = 0, j = 0; i < rgba.Length; i += 4, j += 3) (rgba[i], rgba[i + 1], rgba[i + 2], rgba[i + 3]) = (rgb[j], rgb[j + 1], rgb[j + 2], 255);
        return rgba;
    }

    public static Model Of(GlbFile file)
    {
        var textures = new Dictionary<string, ModelTexture>();
        foreach (string name in file.Materials.Keys)
            if (file.TexturesOf(name) is { } t) textures[name] = new(t.Colour.Width, t.Colour.Height, t.Colour.Pixels, t.Surface.Pixels);
        Surface Look(string material)
        {
            if (!file.Materials.TryGetValue(material, out var m)) return new(Vector3.One, 0, 1, 1, -1);
            var p = m["pbrMetallicRoughness"]!;
            float At(int i) => (float)p["baseColorFactor"]![i]!;
            float coat = m["extensions"]?["KHR_materials_clearcoat"]?["clearcoatRoughnessFactor"] is { } c ? (float)c : -1;
            return new(new(At(0), At(1), At(2)), (float)p["metallicFactor"]!, (float)p["roughnessFactor"]!, At(3), coat);
        }
        static Opening? OpeningOf(JsonNode? noor) => (string?)noor?["marker"] == "door" && noor["axis"] is JsonArray a
            ? new(new((float)a[0]!, (float)a[1]!, (float)a[2]!), (float)noor["max"]!, (string?)noor["opens"] == "slide") : null;
        const string collision = "-convcolonly";
        var hull = file.Nodes.FirstOrDefault(n => n.Name.EndsWith(collision))?.Primitives[0];
        return new(
            [.. file.Nodes.Where(n => !n.Name.EndsWith(collision)).Select(n => new ModelPart(n.Name, n.Parent, Float(n.Position), OpeningOf(n.Extras?["noor"]),
                [.. n.Primitives.Select(q => new ModelMesh(Look(q.Material), q.Positions, q.Normals, q.Uvs, q.Indices, textures.GetValueOrDefault(q.Material)))]))],
            hull is null ? null : new(default, hull.Positions, [], [], hull.Indices));
    }

    private static Vector3 Float(Vec3 v) => new((float)v.X, (float)v.Y, (float)v.Z);

    /// <summary>The box round the model with its doors open and its machinery in a pose.</summary>
    public (Vector3 Min, Vector3 Max) Bounds(float open, IReadOnlyDictionary<string, PartPose>? pose)
    {
        Vector3 min = Min, max = Max;
        foreach (var part in Parts.Where(p => p.Meshes.Count > 0))
        {
            var place = Place(part, open, pose);
            foreach (var mesh in part.Meshes)
                for (int i = 0; i < mesh.Positions.Length; i += 3)
                {
                    var p = Vector3.Transform(new Vector3(mesh.Positions[i], mesh.Positions[i + 1], mesh.Positions[i + 2]), place);
                    (min, max) = (Vector3.Min(min, p), Vector3.Max(max, p));
                }
        }
        return (min, max);
    }

    /// <summary>Where a part is when all doors and lids are open by `open`, from 0 to 1, and the machinery stands in a pose.</summary>
    public Matrix4x4 Place(ModelPart part, float open, IReadOnlyDictionary<string, PartPose>? pose = null)
    {
        var parent = part.Parent is { } name ? _byName.GetValueOrDefault(name) : null;
        var own = Matrix4x4.CreateTranslation(part.Pivot - (parent?.Pivot ?? default));
        float turn = 0, move = 0;
        var axis = part.Opening?.Axis ?? Vector3.UnitY;
        if (part.Opening is { } opening) (turn, move) = opening.Slides ? (0f, opening.Max * open) : (opening.Max * open, 0f);
        PartPose set = default;
        if (pose is not null && pose.TryGetValue(part.Name, out set) && Math.Abs(set.Turn) + Math.Abs(set.Move) > Math.Abs(turn) + Math.Abs(move)) // a lid that's a tool as well: whichever is further
            (axis, turn, move) = (Float(set.Axis), (float)set.Turn, (float)set.Move);
        if (move != 0) own = Matrix4x4.CreateTranslation(axis * move) * own;
        if (turn != 0) own = Matrix4x4.CreateFromAxisAngle(Vector3.Normalize(axis), turn) * own;
        if (set.Stretch is not 0 and not 1) own = Matrix4x4.CreateScale(1, (float)set.Stretch, 1) * own; // a rope
        return parent is null ? own : own * Place(parent, open, pose);
    }
}
