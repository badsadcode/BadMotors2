using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;

namespace BadMotors.Core;

/// <summary>A GLB read back from disk, as far as BadMotors writes them. Used to check files and to look at those of the old version.</summary>
public sealed class GlbFile
{
    /// <summary>A mesh with one material, as it is in the file.</summary>
    public sealed record Primitive(string Material, float[] Positions, float[] Normals, float[] Uvs, int[] Indices);

    /// <param name="Parent">Name of the node above it, or null for the root.</param>
    /// <param name="Position">Measured from the origin of the file, not from the parent.</param>
    /// <param name="Rotation">A quaternion, or null when it isn't turned.</param>
    public sealed record Node(string Name, string? Parent, Vec3 Position, JsonNode? Rotation, JsonNode? Extras, IReadOnlyList<Primitive> Primitives);

    /// <param name="Tracks">The values of each channel, by node and what changes: "Boom rotation".</param>
    public sealed record Animation(string Name, bool Loops, float[] Times, IReadOnlyList<(string What, float[] Values)> Tracks);

    private readonly JsonNode _json;
    private readonly byte[] _data;

    /// <summary>In the order of the file.</summary>
    public IReadOnlyList<Node> Nodes { get; }
    public IReadOnlyDictionary<string, JsonNode> Materials { get; }
    public JsonNode Vehicle => _json["asset"]!["extras"]!["vehicle"]!;
    public JsonNode Recipe => _json["asset"]!["extras"]!["recipe"]!;
    public IReadOnlyList<Animation> Animations { get; }

    public GlbFile(byte[] file)
    {
        if (file.Length < 28 || BinaryPrimitives.ReadUInt32LittleEndian(file) != 0x46546c67) throw new FormatException("This isn't a GLB file.");
        int length = (int)BinaryPrimitives.ReadUInt32LittleEndian(file.AsSpan(12));
        _json = JsonNode.Parse(file.AsSpan(20, length))!;
        _data = file[(28 + length)..];
        Materials = _json["materials"]!.AsArray().ToDictionary(m => (string)m!["name"]!, m => m!);
        Nodes = ReadNodes();
        Animations = [.. (_json["animations"]?.AsArray() ?? []).Select(a => ReadAnimation(a!))];
    }

    /// <summary>The two pictures of a painted material: its colour, and its lacquer, roughness and metal. Null for a material without.</summary>
    public (Image Colour, Image Surface)? TexturesOf(string material)
    {
        var pbr = Materials.GetValueOrDefault(material)?["pbrMetallicRoughness"];
        return pbr?["baseColorTexture"] is { } colour && pbr["metallicRoughnessTexture"] is { } surface ? (ReadPicture(colour), ReadPicture(surface)) : null;
    }

    private Image ReadPicture(JsonNode texture)
    {
        int image = (int)_json["textures"]![(int)texture["index"]!]!["source"]!;
        return Png.Read(View((int)_json["images"]![image]!["bufferView"]!).ToArray());
    }

    private Node[] ReadNodes()
    {
        var nodes = _json["nodes"]!.AsArray();
        var parent = new int?[nodes.Count];
        for (int i = 0; i < nodes.Count; i++)
            foreach (var child in nodes[i]!["children"]?.AsArray() ?? []) parent[(int)child!] = i;
        Vec3 Place(int i)
        {
            var own = nodes[i]!["translation"] is JsonArray t ? new Vec3((double)t[0]!, (double)t[1]!, (double)t[2]!) : Vec3.Zero;
            return parent[i] is { } p ? Place(p) + own : own;
        }
        return [.. nodes.Select((n, i) => new Node((string)n!["name"]!, parent[i] is { } p ? (string)nodes[p]!["name"]! : null, Place(i), n["rotation"], n["extras"],
            n["mesh"] is { } mesh ? [.. _json["meshes"]![(int)mesh]!["primitives"]!.AsArray().Select(q => ReadPrimitive(q!))] : []))];
    }

    private Primitive ReadPrimitive(JsonNode p)
    {
        float[] Vectors(string name) => p["attributes"]![name] is { } accessor ? MemoryMarshal.Cast<byte, float>(Bytes((int)accessor)).ToArray() : [];
        string material = p["material"] is { } m ? (string)_json["materials"]![(int)m]!["name"]! : "";
        return new(material, Vectors("POSITION"), Vectors("NORMAL"), Vectors("TEXCOORD_0"), [.. MemoryMarshal.Cast<byte, ushort>(Bytes((int)p["indices"]!)).ToArray().Select(i => (int)i)]);
    }

    private Animation ReadAnimation(JsonNode a)
    {
        float[] Values(JsonNode accessor) => MemoryMarshal.Cast<byte, float>(Bytes((int)accessor)).ToArray();
        var samplers = a["samplers"]!.AsArray();
        return new((string)a["name"]!, (bool)a["extras"]!["noor"]!["loop"]!, Values(samplers[0]!["input"]!),
            [.. a["channels"]!.AsArray().Select(c => ($"{Nodes[(int)c!["target"]!["node"]!].Name} {c["target"]!["path"]}", Values(samplers[(int)c["sampler"]!]!["output"]!)))]);
    }

    private ReadOnlySpan<byte> Bytes(int accessor) => View((int)_json["accessors"]![accessor]!["bufferView"]!);

    private ReadOnlySpan<byte> View(int index)
    {
        var view = _json["bufferViews"]![index]!;
        return _data.AsSpan((int)view["byteOffset"]!, (int)view["byteLength"]!);
    }
}
