namespace BadMotors.Core;

/// <summary>How a door or lid opens: it turns round `Axis` through the pivot of its node, by at most `Max` radians.</summary>
public sealed record Hinge(Vec3 Axis, double Max);

/// <summary>How a sliding door opens: it moves along `Axis`, by at most `Max` metres.</summary>
public sealed record Slide(Vec3 Axis, double Max);

/// <summary>
/// How a part of a machine moves: about its pivot in radians, or along `Axis` in metres when it `Slides`. `Min` and `Max` count from the pose it's built in.
/// </summary>
public sealed record Joint(Vec3 Axis, double Min, double Max, bool Slides = false);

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
    public Slide? Slide { get; init; }
    /// <summary>The axis of something that can turn all the way round.</summary>
    public Vec3? Spin { get; init; }
    public WheelInfo? Wheel { get; init; }
    /// <summary>A flat tyre. A game must not spin it.</summary>
    public bool IsFlat { get; set; }
    public Joint? Joint { get; init; }
    /// <summary>The working day of a joint: one position for every beat, and the last leads back to the first.</summary>
    public double[]? Cycle { get; init; }
    /// <summary>One half of a ram: the name of the other half. The two always point at each other.</summary>
    public string? Aim { get; init; }
    /// <summary>True for something that stands on the road by itself, such as a dustbin behind a lorry.</summary>
    public bool StandsAlone { get; init; }
}
