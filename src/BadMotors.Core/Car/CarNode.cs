namespace BadMotors.Core;

/// <summary>How a door or lid opens: it turns round `Axis` through the pivot of its node, by at most `Max` radians.</summary>
public sealed record Hinge(Vec3 Axis, double Max);

/// <summary>What a game needs to know about a wheel. `Axle` is 0 in front and 1 behind; `Steer` is the largest steering angle in radians.</summary>
public sealed record WheelInfo(double Radius, double Width, int Side, int Axle, double Steer);

/// <summary>A named part of the car. Faces refer to it by name.</summary>
public sealed class CarNode(string name, string? parent, Vec3 pivot)
{
    public string Name { get; } = name;
    public string? Parent { get; } = parent;
    /// <summary>The point it turns round, measured from the middle of the car on the ground.</summary>
    public Vec3 Pivot { get; set; } = pivot;
    /// <summary>What it is: door, hood, trunk, seat... For the game.</summary>
    public string? Part { get; init; }
    /// <summary>"head" or "tail" for a lamp.</summary>
    public string? Light { get; init; }
    public Hinge? Hinge { get; init; }
    public WheelInfo? Wheel { get; init; }
}
