namespace BadMotors.Core;

/// <summary>How a door or lid opens: it turns round `Axis` through the pivot of its node, by at most `Max` radians.</summary>
public sealed record Hinge(Vec3 Axis, double Max);

/// <summary>How a sliding door opens: it moves along `Axis`, by at most `Max` metres.</summary>
public sealed record Slide(Vec3 Axis, double Max);

/// <summary>
/// How a part of a machine moves: about its pivot in radians, or along `Axis` in metres when it `Slides`. `Min` and `Max` count from the pose it's built in.
/// </summary>
public sealed record Joint(Vec3 Axis, double Min, double Max, bool Slides = false);

/// <summary>One stride of a leg, again and again: it takes `Beats` beats, and glides through its keys without stopping at any of them.</summary>
public sealed record Stride(int Beats, double[] Keys);

/// <summary>A joint between two halves of a long vehicle. A game gives it one angle, up to `Max` radians, and every part with a bend turns by its share of that.</summary>
public sealed record Bend(Vec3 Axis, double Share, double Max);

/// <summary>What a game needs to know about a wheel. `Axle` is 0 in front and 1 behind; `Steer` is the largest steering angle in radians.</summary>
public sealed record WheelInfo(double Radius, double Width, int Side, int Axle, double Steer);

/// <summary>The chain of a crawler track: its length, how many links it has, and the size of the wheels it runs over. For a game that wants to make it move.</summary>
public sealed record TrackInfo(double Length, int Links, double Radius, double Width);

/// <summary>A named part of the car. Faces refer to it by name.</summary>
public sealed class CarNode(string name, string? parent, Vec3 pivot)
{
    private Hinge? _hinge;
    private Slide? _slide;
    private Vec3? _spin;
    private double? _run;

    public string Name { get; private set; } = name;
    public string? Parent { get; private set; } = parent;
    /// <summary>The point it turns round, measured from the middle of the car on the ground.</summary>
    public Vec3 Pivot { get; set; } = pivot;
    /// <summary>What it is: door, hood, trunk, seat... For the game.</summary>
    public string? Part { get; init; }
    /// <summary>"head" or "tail" for a lamp.</summary>
    public string? Light { get; init; }
    public Hinge? Hinge { get => _hinge; init => _hinge = value; }
    public Slide? Slide { get => _slide; init => _slide = value; }
    /// <summary>The axis of something that can turn all the way round.</summary>
    public Vec3? Spin { get => _spin; init => _spin = value; }
    public WheelInfo? Wheel { get; init; }
    /// <summary>A flat tyre. A game must not spin it.</summary>
    public bool IsFlat { get; set; }
    public Joint? Joint { get; set; }
    /// <summary>The working day of a joint: one position for every beat, and the last leads back to the first.</summary>
    public double[]? Cycle { get; set; }
    /// <summary>For legs, in place of a <see cref="Cycle"/>.</summary>
    public Stride? Stride { get; set; }
    /// <summary>It just keeps turning while the machine works, by so many radians a beat.</summary>
    public double? Run { get => _run; init => _run = value; }
    public Bend? Bend { get; init; }
    public TrackInfo? Track { get; init; }
    /// <summary>What can be hitched here, or what this is hitched to: "fifth wheel", "kingpin", "tow ball", "ball".</summary>
    public string? Couples { get; init; }
    /// <summary>One half of a ram: the name of the other half. The two always point at each other.</summary>
    public string? Aim { get; init; }
    /// <summary>It stays upright, whatever carries it.</summary>
    public bool Hangs { get; init; }
    /// <summary>A rope: the name of the part it always reaches down to.</summary>
    public string? Reaches { get; init; }
    /// <summary>True for something that stands on the road by itself, such as a dustbin behind a lorry.</summary>
    public bool StandsAlone { get; init; }

    /// <summary>Turns every axis it moves along or about, for something that's drawn level and then set down at a slant.</summary>
    public void TurnAxes(Func<Vec3, Vec3> turn)
    {
        if (Joint is { } joint) Joint = joint with { Axis = turn(joint.Axis) };
        if (_hinge is { } hinge) _hinge = hinge with { Axis = turn(hinge.Axis) };
        if (_slide is { } slide) _slide = slide with { Axis = turn(slide.Axis) };
        if (_spin is { } spin) _spin = turn(spin);
    }

    /// <summary>Hangs it on another part.</summary>
    public void MoveTo(string parent) => Parent = parent;

    /// <summary>The same part on another parent.</summary>
    public CarNode Under(string parent)
    {
        var copy = (CarNode)MemberwiseClone();
        copy.Parent = parent;
        return copy;
    }

    /// <summary>The same part under another name and in another place, where nothing works it.</summary>
    public CarNode AtRest(string name, string parent, Vec3 pivot)
    {
        var copy = (CarNode)MemberwiseClone();
        (copy.Name, copy.Parent, copy.Pivot, copy.Joint, copy.Cycle, copy.Stride, copy._run) = (name, parent, pivot, null, null, null, null);
        return copy;
    }
}
