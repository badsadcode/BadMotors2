using System.Buffers.Binary;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace BadMotors.Core;

/// <summary>
/// Writes a car as binary glTF 2.0: metres, +Y up, nose along +Z, origin on the ground in the middle of the car.
/// Everything a game needs to drive it is in the extras of the nodes (`extras.noor`) and in `asset.extras.vehicle`.
/// </summary>
public sealed class GlbWriter
{
    private const int Float = 5126, UnsignedShort = 5123, VertexBuffer = 34962, IndexBuffer = 34963;
    private static readonly JsonSerializerOptions Plain = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private readonly Car _car;
    private readonly MemoryStream _data = new();
    private readonly CarPaint? _paint;
    private readonly JsonArray _textures = [], _images = [];
    private readonly JsonArray _views = [], _accessors = [], _materials = [], _meshes = [], _nodes = [], _animations = [];
    private readonly Dictionary<Material, int> _materialIndex = [];

    private GlbWriter(Car car, CarPaint? paint) => (_car, _paint) = (car, paint);

    /// <param name="name">Name of the root node. Usually the name of the file.</param>
    public static byte[] Write(Car car, string name) => new GlbWriter(car, CarPaint.Of(car)).Write(name);

    /// <summary>What a game needs to know about the vehicle as a whole: the same as in `asset.extras.vehicle`.</summary>
    public static JsonObject Describe(Car car) => new GlbWriter(car, null).VehicleData();

    /// <summary>A name that says what's in the file, such as sedan_80s_0.</summary>
    public static string DefaultName(CarRecipe recipe) => $"{recipe.Type}_{recipe.Era}_{(recipe.Seed ?? 0).ToString(CultureInfo.InvariantCulture)}";

    private byte[] Write(string name)
    {
        var index = new Dictionary<string, int>();
        foreach (var part in _car.Parts) AddPart(part, index);
        foreach (var place in _car.Places) AddMarker(place.Name, place.Parent, place.Position, Extras(place), index, place.Turn);
        foreach (var space in _car.Spaces) AddMarker(space.Name, space.Parent, space.Position, Extras(space), index);
        if ((_car.Recipe.Lod ?? 0) == 0) AddCollision(index["Body"]);
        AddAnimations(index);
        _nodes.Add(new JsonObject { ["name"] = name, ["children"] = new JsonArray(index["Body"]) });

        var json = new JsonObject
        {
            ["asset"] = new JsonObject
            {
                ["version"] = "2.0", ["generator"] = "BadMotors 0.1",
                ["extras"] = new JsonObject { ["vehicle"] = VehicleData(), ["recipe"] = JsonNode.Parse(_car.Recipe.ToJson(false)) },
            },
            ["extensionsUsed"] = new JsonArray("KHR_materials_clearcoat"),
            ["scene"] = 0, ["scenes"] = new JsonArray(new JsonObject { ["nodes"] = new JsonArray(_nodes.Count - 1) }),
            ["nodes"] = _nodes, ["meshes"] = _meshes, ["materials"] = _materials,
            ["accessors"] = _accessors, ["bufferViews"] = _views,
            ["buffers"] = new JsonArray(new JsonObject { ["byteLength"] = _data.Length }),
        };
        if (_animations.Count > 0) json["animations"] = _animations;
        if (_images.Count > 0)
        {
            const int linear = 9729, smoothFromAfar = 9987, noRepeat = 33071;
            (json["textures"], json["images"]) = (_textures, _images);
            json["samplers"] = new JsonArray(new JsonObject { ["magFilter"] = linear, ["minFilter"] = smoothFromAfar, ["wrapS"] = noRepeat, ["wrapT"] = noRepeat });
        }
        return Assemble(JsonSerializer.SerializeToUtf8Bytes(json, Plain), _data.ToArray());
    }

    /// <summary>A GLB is a header and two blocks: the JSON, padded with spaces, and the data. Both have to end on a multiple of four.</summary>
    private static byte[] Assemble(byte[] json, byte[] data)
    {
        int padded = (json.Length + 3) / 4 * 4;
        var file = new byte[12 + 8 + padded + 8 + data.Length];
        void Put(int at, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(at), value);
        Put(0, 0x46546c67); // "glTF"
        Put(4, 2);
        Put(8, (uint)file.Length);
        Put(12, (uint)padded);
        Put(16, 0x4e4f534a); // "JSON"
        file.AsSpan(20, padded).Fill((byte)' ');
        json.CopyTo(file, 20);
        Put(20 + padded, (uint)data.Length);
        Put(24 + padded, 0x004e4942); // "BIN"
        data.CopyTo(file, 28 + padded);
        return file;
    }

    // ---------------------------------------------------------------- nodes

    private void AddPart(CarPart part, Dictionary<string, int> index)
    {
        var n = part.Node;
        var node = new JsonObject { ["name"] = n.Name };
        var from = n.Parent is null ? Vec3.Zero : _car.Parts.First(p => p.Node.Name == n.Parent).Node.Pivot;
        var move = n.Pivot - from;
        if (Math.Abs(move.X) > 1e-9 || Math.Abs(move.Y) > 1e-9 || Math.Abs(move.Z) > 1e-9) node["translation"] = Triple(move);
        if (part.Primitives.Count > 0)
        {
            _meshes.Add(new JsonObject { ["name"] = n.Name, ["primitives"] = new JsonArray([.. part.Primitives.Select(AddPrimitive)]) });
            node["mesh"] = _meshes.Count - 1;
        }
        if (Extras(n) is { Count: > 0 } extras) node["extras"] = new JsonObject { ["noor"] = extras };
        index[n.Name] = _nodes.Count;
        if (n.Parent is not null) AddChild(index[n.Parent], _nodes.Count);
        _nodes.Add(node);
    }

    /// <summary>A node without a shape: somebody's place, or room for cargo.</summary>
    /// <param name="turn">Radians about Y.</param>
    private void AddMarker(string name, string parent, Vec3 position, JsonObject extras, Dictionary<string, int> index, double turn = 0)
    {
        var node = new JsonObject { ["name"] = name, ["translation"] = Triple(position - _car.Parts.First(p => p.Node.Name == parent).Node.Pivot) };
        if (turn != 0) node["rotation"] = new JsonArray(0, Maths.Fixed(Math.Sin(turn / 2), 6), 0, Maths.Fixed(Math.Cos(turn / 2), 6));
        node["extras"] = new JsonObject { ["noor"] = extras };
        AddChild(index[parent], _nodes.Count);
        _nodes.Add(node);
    }

    private static JsonArray Names(IEnumerable<string> names) => new([.. names.Select(n => JsonValue.Create(n))]);

    private static JsonObject Extras(Place p)
    {
        var x = new JsonObject { ["part"] = "place", ["marker"] = "seat", ["role"] = p.Role, ["pose"] = p.Pose };
        if (p.Door is not null) x["door"] = p.Door;
        x["exit"] = Triple(p.Exit);
        if (p.Controls.Count > 0) x["controls"] = Names(p.Controls);
        return x;
    }

    private static JsonObject Extras(CargoSpace s)
    {
        var x = new JsonObject { ["part"] = "cargo space", ["marker"] = "cargo", ["kind"] = s.Kind, ["size"] = Triple(s.Size), ["volume"] = s.Volume };
        if (s.Open) x["open"] = true;
        if (s.Doors.Count > 0) x["doors"] = Names(s.Doors);
        return x;
    }

    private static JsonObject Describe(Control c)
    {
        var nodes = new JsonObject();
        foreach (var p in c.Parts) nodes[p.Node] = c.Kind == ControlKind.Spin ? p.High : new JsonArray(p.Low, p.High);
        var x = new JsonObject { ["id"] = c.Id, ["use"] = c.Use, ["kind"] = c.Kind.ToString().ToLowerInvariant(), ["nodes"] = nodes };
        if (c.TurnsFreely) x["free"] = true;
        if (c.Kind != ControlKind.Spin) x["range"] = new JsonArray(c.FromBothSides ? -1 : 0, 1);
        if (c.By.Count > 0) x["by"] = Names(c.By);
        if (c.At is { } at) x["at"] = Triple(at);
        return x;
    }

    private void AddAnimations(Dictionary<string, int> index)
    {
        foreach (var a in Animation.Of(_car))
        {
            int times = AddNumbers(a.Times, "SCALAR", 1, null, bounds: true);
            JsonArray samplers = [], channels = [];
            void Track(string node, string path, float[]? values, string type, int size)
            {
                if (values is null) return;
                samplers.Add(new JsonObject { ["input"] = times, ["output"] = AddNumbers(values, type, size, null) });
                channels.Add(new JsonObject { ["sampler"] = samplers.Count - 1, ["target"] = new JsonObject { ["node"] = index[node], ["path"] = path } });
            }
            foreach (var t in a.Tracks)
            {
                Track(t.Node, "rotation", t.Rotations, "VEC4", 4);
                Track(t.Node, "translation", t.Translations, "VEC3", 3);
                Track(t.Node, "scale", t.Scales, "VEC3", 3);
            }
            _animations.Add(new JsonObject { ["name"] = a.Name, ["samplers"] = samplers, ["channels"] = channels, ["extras"] = new JsonObject { ["noor"] = new JsonObject { ["loop"] = a.Loops } } });
        }
    }

    private void AddChild(int parent, int child)
    {
        var node = _nodes[parent]!.AsObject();
        if (node["children"] is not JsonArray children) node["children"] = children = [];
        children.Add(child);
    }

    private static JsonArray Triple(Vec3 v) => new(v.X, v.Y, v.Z);

    private static JsonObject Extras(CarNode n)
    {
        var x = new JsonObject();
        if (n.Part is not null) x["part"] = n.Part;
        if (n.Hinge is { } hinge)
        {
            x["marker"] = "door";
            x["opens"] = "hinge";
            x["axis"] = Triple(hinge.Axis);
            x["max"] = hinge.Max;
        }
        if (n.Slide is { } slide)
        {
            x["marker"] = "door";
            x["opens"] = "slide";
            x["axis"] = Triple(slide.Axis);
            x["max"] = slide.Max;
        }
        if (n.Spin is { } spin)
        {
            x["marker"] = "spin";
            x["axis"] = Triple(spin);
        }
        if (n.Joint is { } joint)
        {
            x["marker"] = "joint";
            if (joint.Slides) x["slide"] = true;
            x["axis"] = Triple(joint.Axis);
            x["min"] = joint.Min;
            x["max"] = joint.Max;
        }
        if (n.Aim is not null)
        {
            x["marker"] = "aim";
            x["at"] = n.Aim;
        }
        if (n.Hangs) x["marker"] = "hang";
        if (n.Reaches is not null)
        {
            x["marker"] = "stretch";
            x["at"] = n.Reaches;
        }
        if (n.Track is { } track) x["track"] = new JsonObject { ["length"] = track.Length, ["links"] = track.Links, ["radius"] = track.Radius, ["width"] = track.Width };
        if (n.Bend is { } bend)
        {
            x["marker"] = "bend";
            x["axis"] = Triple(bend.Axis);
            x["share"] = bend.Share;
            x["max"] = bend.Max;
        }
        if (n.Wheel is { } wheel)
        {
            x["marker"] = "vehicle.wheel";
            x["id"] = n.Name.ToLowerInvariant().Replace("wheel", "w");
            x["radius"] = wheel.Radius;
            x["width"] = wheel.Width;
            x["side"] = wheel.Side > 0 ? "left" : "right";
            x["axle"] = wheel.Axle;
            x["steer"] = wheel.Steer;
            if (n.IsFlat) x["flat"] = true;
        }
        if (n.Couples is not null)
        {
            x["marker"] = "coupling";
            x["couples"] = n.Couples;
        }
        if (n.Light is not null)
        {
            x["part"] = "light";
            x["role"] = n.Light;
        }
        return x;
    }

    /// <summary>The physics shape. Godot recognises it by the end of its name.</summary>
    private void AddCollision(int body)
    {
        var hull = _car.Hull;
        _meshes.Add(new JsonObject
        {
            ["name"] = "Collision",
            ["primitives"] = new JsonArray(new JsonObject { ["attributes"] = new JsonObject { ["POSITION"] = AddVectors(hull.Positions, 3, bounds: true) }, ["indices"] = AddIndices(hull.Indices) }),
        });
        AddChild(body, _nodes.Count);
        _nodes.Add(new JsonObject { ["name"] = "Body-convcolonly", ["mesh"] = _meshes.Count - 1, ["extras"] = new JsonObject { ["noor"] = new JsonObject { ["collision"] = "convex" } } });
    }

    private JsonObject VehicleData()
    {
        var data = _car.Data is { } own ? Describe(own) : DescribeCar();
        if ((_car.Offers ?? _car.Coupling) is { } coupling) data["coupling"] = new JsonObject { ["type"] = coupling.Type, ["at"] = Triple(coupling.At) };
        if (_car.Places.Count > 0) data["seats"] = _car.Places.Count;
        if (_car.Spaces.Count > 0) data["spaces"] = _car.Spaces.Count;
        if (_car.Controls.Count > 0) data["controls"] = new JsonArray([.. _car.Controls.Select(Describe)]);
        return data;
    }

    private string[] Joints => [.. _car.Parts.Where(p => p.Node.Joint is not null).Select(p => p.Node.Name)]; // what moves on its own, in the order it hangs together

    private JsonObject Describe(VehicleData v)
    {
        var d = _car.Design;
        var data = new JsonObject
        {
            ["v"] = 1, ["class"] = d.Type, ["on"] = v.On, ["mass"] = v.Mass,
            ["size"] = new JsonArray(Maths.Fixed(d.Width, 3), Maths.Fixed(d.Height, 3), Maths.Fixed(d.Length, 3)),
            ["note"] = "mass is an estimate from size; tune per game",
        };
        if (v.ListsJoints) data["joints"] = Names(Joints);
        if (v.Axles is { } axles) data["axles"] = axles;
        if (v.CouplerHeight is { } hook) data["coupler_height"] = hook;
        if (v.Drive is not null) data["drive"] = v.Drive;
        if (v.Power is not null) data["power"] = v.Power;
        if (v.Joint is { } joint) data["joint"] = new JsonObject { ["at"] = Triple(joint.At), ["axis"] = Triple(Vec3.Up), ["max"] = joint.Max };
        if (v.Gauge is { } gauge) data["gauge"] = gauge;
        if (v.Wheelbase is { } wheelbase) data["wheelbase"] = Maths.Fixed(wheelbase, 3);
        if (v.Draught is { } draught) data["draught"] = draught;
        if (v.Dive is { } dive) data["dive"] = dive;
        if (v.Float is { } height) data["float"] = height;
        if (v.Heel is { } heel) data["heel"] = heel;
        if (v.Hold is { } deck)
        {
            var hold = new JsonObject { ["floor"] = deck.Floor, ["width"] = deck.Width, ["front"] = deck.Front, ["rear"] = deck.Rear };
            if (deck.Height is { } clear) hold["height"] = clear;
            if (deck.Upper is { } upper) hold["upper"] = upper;
            data["hold"] = hold;
        }
        return data;
    }

    private JsonObject DescribeCar()
    {
        var d = _car.Design;
        string[] joints = Joints;
        string drive = _car.Drive;
        double heavy = d.RearEngine ? 0.58 : drive == "front" ? 0.42 : 0.47; // share of the wheelbase between the front axle and the centre of mass
        var data = new JsonObject
        {
            ["v"] = 1, ["class"] = d.Type, ["era"] = d.Era, ["purpose"] = d.Purpose, ["mass"] = _car.Mass,
            ["center_of_mass"] = new JsonArray(0, Maths.Fixed(d.Clearance + d.Lift * 0.8 + d.Height * 0.2, 3), Maths.Fixed(d.Length / 2 - d.FrontOverhang - d.Wheelbase * heavy, 3)),
            ["drive"] = drive,
            ["wheelbase"] = Maths.Fixed(d.Wheelbase, 3),
            ["size"] = new JsonArray(Maths.Fixed(_car.FullWidth, 3), Maths.Fixed(d.Height + d.Lift, 3), Maths.Fixed(d.Length, 3)),
            ["note"] = "mass and centre of mass are estimates from size; tune per game",
        };
        if (joints.Length > 0) data["joints"] = Names(joints);
        return data;
    }

    // ---------------------------------------------------------------- materials

    private int MaterialIndex(Material material)
    {
        if (_materialIndex.TryGetValue(material, out int known)) return known;
        var look = _car.LookOf(material);
        var (r, g, b) = Linear(look.Colour);
        var json = new JsonObject
        {
            ["name"] = material.ToString(),
            ["pbrMetallicRoughness"] = new JsonObject { ["baseColorFactor"] = new JsonArray(r, g, b, look.Opacity), ["metallicFactor"] = look.Metal, ["roughnessFactor"] = look.Rough },
        };
        if (look.Opacity < 1) json["alphaMode"] = "BLEND";
        if (look.Glow is { } glow)
        {
            var (gr, gg, gb) = Linear(glow);
            json["extras"] = new JsonObject { ["noor"] = new JsonObject { ["emissive_on"] = new JsonArray(gr, gg, gb) } };
        }
        if (look.ClearCoat is { } coat) json["extensions"] = new JsonObject { ["KHR_materials_clearcoat"] = new JsonObject { ["clearcoatFactor"] = 1, ["clearcoatRoughnessFactor"] = coat } };
        if (_paint?.Textures.GetValueOrDefault(material) is { } texture) AddTextures(json, material.ToString(), texture, look);
        _materials.Add(json);
        return _materialIndex[material] = _materials.Count - 1;
    }

    /// <summary>One picture for the colour, and one for lacquer (red), roughness (green) and metal (blue). The plain numbers then only multiply them.</summary>
    private void AddTextures(JsonObject material, string name, PaintTexture texture, MaterialLook look)
    {
        int Add(byte[] pixels, string label)
        {
            _images.Add(new JsonObject { ["name"] = $"{name}_{label}", ["mimeType"] = "image/png", ["bufferView"] = AddView(Png.Write(texture.Width, texture.Height, pixels, 3)) });
            _textures.Add(new JsonObject { ["source"] = _images.Count - 1, ["sampler"] = 0 });
            return _textures.Count - 1;
        }
        int surface = Add(texture.Surface, "coat_rough_metal"), colour = Add(texture.Rgb, "colour");
        var pbr = material["pbrMetallicRoughness"]!;
        pbr["baseColorFactor"] = new JsonArray(1, 1, 1, look.Opacity);
        (pbr["metallicFactor"], pbr["roughnessFactor"]) = (1, 1);
        pbr["baseColorTexture"] = new JsonObject { ["index"] = colour };
        pbr["metallicRoughnessTexture"] = new JsonObject { ["index"] = surface };
        if (look.ClearCoat is not null) material["extensions"]!["KHR_materials_clearcoat"]!["clearcoatTexture"] = new JsonObject { ["index"] = surface };
    }

    /// <summary>#rrggbb as light intensities from 0 to 1.</summary>
    public static (double R, double G, double B) Linear(string colour)
    {
        double One(int at)
        {
            double c = int.Parse(colour.AsSpan(at, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255.0;
            return Maths.Fixed(c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4), 5);
        }
        return (One(1), One(3), One(5));
    }

    // ---------------------------------------------------------------- buffers

    private JsonObject AddPrimitive(Primitive p) => new()
    {
        ["attributes"] = new JsonObject { ["POSITION"] = AddVectors(p.Positions, 3, bounds: true), ["NORMAL"] = AddVectors(p.Normals, 3), ["TEXCOORD_0"] = AddVectors(p.Uvs, 2) },
        ["indices"] = AddIndices(p.Indices), ["material"] = MaterialIndex(p.Material),
    };

    private int AddIndices(ushort[] indices) => AddAccessor(new() { ["bufferView"] = AddView(MemoryMarshal.AsBytes<ushort>(indices), IndexBuffer), ["componentType"] = UnsignedShort, ["count"] = indices.Length, ["type"] = "SCALAR" });

    private int AddVectors(float[] values, int size, bool bounds = false) => AddNumbers(values, "VEC" + size, size, VertexBuffer, bounds);

    /// <param name="target">What the graphics card uses it for, or nothing for an animation.</param>
    private int AddNumbers(float[] values, string type, int size, int? target, bool bounds = false)
    {
        var accessor = new JsonObject { ["bufferView"] = AddView(MemoryMarshal.AsBytes<float>(values), target), ["componentType"] = Float, ["count"] = values.Length / size, ["type"] = type };
        if (bounds)
        {
            // As doubles, because a float written with few digits may round to just inside the shape.
            double[] Ends(Func<IEnumerable<float>, float> pick) => [.. Enumerable.Range(0, size).Select(a => (double)pick(values.Where((_, i) => i % size == a)))];
            accessor["min"] = new JsonArray([.. Ends(v => v.Min()).Select(v => (JsonNode)v)]);
            accessor["max"] = new JsonArray([.. Ends(v => v.Max()).Select(v => (JsonNode)v)]);
        }
        return AddAccessor(accessor);
    }

    private int AddAccessor(JsonObject accessor)
    {
        _accessors.Add(accessor);
        return _accessors.Count - 1;
    }

    /// <param name="target">What the graphics card uses it for, or nothing for a picture or an animation.</param>
    private int AddView(ReadOnlySpan<byte> bytes, int? target = null)
    {
        var view = new JsonObject { ["buffer"] = 0, ["byteOffset"] = _data.Length, ["byteLength"] = bytes.Length };
        if (target is not null) view["target"] = target;
        _views.Add(view);
        _data.Write(bytes);
        while (_data.Length % 4 != 0) _data.WriteByte(0);
        return _views.Count - 1;
    }
}
