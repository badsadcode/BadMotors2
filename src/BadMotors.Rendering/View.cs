using System.Numerics;
using BadMotors.Core;

namespace BadMotors.Rendering;

public enum ViewMode { Shaded, Triangles, Shape }

/// <summary>One picture: from where, how large and what to show.</summary>
public sealed record View(int Width, int Height, Vector3 Eye, Vector3 Target)
{
    public const float Angle = 0.5f;

    public uint Framebuffer { get; init; }
    public ViewMode Mode { get; init; }
    /// <summary>How far doors and lids are open, from 0 to 1.</summary>
    public float Open { get; init; }
    /// <summary>Where the machinery stands, from <see cref="Motion"/>. Null for the way it was built.</summary>
    public IReadOnlyDictionary<string, PartPose>? Pose { get; init; }
    /// <summary>How the whole vehicle rocks, dives or hovers.</summary>
    public Floating? Floating { get; init; }
    public bool Collision { get; init; }
    /// <summary>Shows who sits where and gets out where, and what room there is for cargo.</summary>
    public bool People { get; init; }
    public bool Cargo { get; init; }
    public Vector3 Background { get; init; } = new(0.30f, 0.315f, 0.33f);

    public Matrix4x4 Camera => Matrix4x4.CreateLookAt(Eye, Target, MathF.Abs(Eye.X - Target.X) + MathF.Abs(Eye.Z - Target.Z) < 1e-3f ? Vector3.UnitZ : Vector3.UnitY);
    /// <summary>Moves everything along with <see cref="Floating"/>.</summary>
    internal Matrix4x4 Drift => Floating is { } f ? Matrix4x4.CreateRotationZ((float)f.Roll) * Matrix4x4.CreateRotationX((float)f.Pitch) * Matrix4x4.CreateTranslation(0, (float)f.Rise, 0) : Matrix4x4.Identity;
    public Matrix4x4 Projection => Matrix4x4.CreatePerspectiveFieldOfView(Angle, Width / (float)Math.Max(1, Height), Math.Clamp(Vector3.Distance(Eye, Target) * 0.03f, 0.01f, 0.5f), MathF.Max(400, Vector3.Distance(Eye, Target) * 4));

    /// <summary>Unit vector from the car to the eye. Yaw 0 looks at the nose, a quarter turn at the car's left.</summary>
    public static Vector3 Way(float yaw, float pitch) => new(MathF.Sin(yaw) * MathF.Cos(pitch), MathF.Sin(pitch), MathF.Cos(yaw) * MathF.Cos(pitch));

    /// <summary>A small picture for a tile in the app.</summary>
    public static View Portrait(Model model)
    {
        var (yaw, pitch) = Cameras.Get("quarter");
        return Of(model.Min, model.Max, 240, 130, yaw, pitch, 0.72f) with { Background = new(0.149f, 0.173f, 0.2f) };
    }

    /// <summary>Far enough away to see everything in a box.</summary>
    public static View Of(Vector3 min, Vector3 max, int width, int height, float yaw, float pitch, float room = 1.08f)
    {
        Vector3 middle = (min + max) / 2, way = Way(yaw, pitch);
        Vector3 right = new(MathF.Cos(yaw), 0, -MathF.Sin(yaw)), up = Vector3.Cross(way, right);
        float tall = MathF.Tan(Angle / 2), wide = tall * width / height, far = 0;
        for (int i = 0; i < 8; i++)
        {
            var p = new Vector3((i & 1) == 0 ? min.X : max.X, (i & 2) == 0 ? min.Y : max.Y, (i & 4) == 0 ? min.Z : max.Z) - middle;
            far = MathF.Max(far, Vector3.Dot(p, way) + MathF.Max(MathF.Abs(Vector3.Dot(p, right)) / wide, MathF.Abs(Vector3.Dot(p, up)) / tall) * room);
        }
        return new(width, height, middle + way * far, middle);
    }
}

/// <summary>Ready-made viewpoints, for the buttons of the app and the pictures of the command line.</summary>
public static class Cameras
{
    public static readonly IReadOnlyDictionary<string, (float Yaw, float Pitch)> All = new Dictionary<string, (float, float)>
    {
        ["quarter"] = (0.7f, 0.24f), ["front"] = (0, 0.08f), ["side"] = (MathF.PI / 2, 0.06f), ["rear"] = (2.45f, 0.28f), ["top"] = (MathF.PI / 2, 1.5f),
    };

    public static (float Yaw, float Pitch) Get(string name) =>
        All.TryGetValue(name, out var view) ? view : throw new FormatException($"There's no view \"{name}\". There are: {string.Join(", ", All.Keys)}.");
}

public readonly record struct FrameStats(int Triangles, int DrawCalls);
