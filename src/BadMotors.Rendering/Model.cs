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

/// <param name="Pivot">Measured from the origin of the car.</param>
public sealed record ModelPart(string Name, string? Parent, Vector3 Pivot, Vector3 HingeAxis, float HingeMax, IReadOnlyList<ModelMesh> Meshes);

/// <summary>What the renderer draws. It can be made from a fresh car or from a GLB, so files of the old version can be seen in the same light as ours.</summary>
public sealed class Model
{
    private readonly Dictionary<string, ModelPart> _byName;

    public IReadOnlyList<ModelPart> Parts { get; }
    /// <summary>The physics shape, if there is one.</summary>
    public ModelMesh? Hull { get; }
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
            [.. car.Parts.Select(p => new ModelPart(p.Node.Name, p.Node.Parent, Float(p.Node.Pivot), Float(p.Node.Hinge?.Axis ?? Vec3.Zero), (float)(p.Node.Hinge?.Max ?? 0),
                [.. p.Primitives.Select(q => new ModelMesh(Look(q.Material), q.Positions, q.Normals, q.Uvs, [.. q.Indices.Select(i => (int)i)], textures.GetValueOrDefault(q.Material)))]))],
            new(default, car.Hull.Positions, [], [], [.. car.Hull.Indices.Select(i => (int)i)]));
    }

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
        static Vector3 Axis(JsonNode? noor) => noor?["axis"] is JsonArray a ? new((float)a[0]!, (float)a[1]!, (float)a[2]!) : default;
        const string collision = "-convcolonly";
        var hull = file.Nodes.FirstOrDefault(n => n.Name.EndsWith(collision))?.Primitives[0];
        return new(
            [.. file.Nodes.Where(n => !n.Name.EndsWith(collision)).Select(n => new ModelPart(n.Name, n.Parent, Float(n.Position), Axis(n.Extras?["noor"]), (float?)n.Extras?["noor"]?["max"] ?? 0,
                [.. n.Primitives.Select(q => new ModelMesh(Look(q.Material), q.Positions, q.Normals, q.Uvs, q.Indices, textures.GetValueOrDefault(q.Material)))]))],
            hull is null ? null : new(default, hull.Positions, [], [], hull.Indices));
    }

    private static Vector3 Float(Vec3 v) => new((float)v.X, (float)v.Y, (float)v.Z);

    /// <summary>Where a part is when everything with a hinge is open by `open`, from 0 to 1.</summary>
    public Matrix4x4 Place(ModelPart part, float open)
    {
        var parent = part.Parent is { } name ? _byName.GetValueOrDefault(name) : null;
        var own = Matrix4x4.CreateTranslation(part.Pivot - (parent?.Pivot ?? default));
        if (part.HingeMax != 0 && open > 0) own = Matrix4x4.CreateFromAxisAngle(Vector3.Normalize(part.HingeAxis), part.HingeMax * open) * own;
        return parent is null ? own : own * Place(parent, open);
    }
}
