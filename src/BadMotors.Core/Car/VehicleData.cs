namespace BadMotors.Core;

/// <summary>What a game needs to know about a vehicle that isn't a car.</summary>
/// <param name="On">road, rail, tracks...</param>
/// <param name="Mass">An estimate, in kilograms.</param>
public sealed record VehicleData(string On, double Mass)
{
    /// <summary>Distance between the rails or the crawler tracks.</summary>
    public double? Gauge { get; init; }
    public double? Wheelbase { get; init; }
    /// <summary>How many wheelsets a train has.</summary>
    public int? Axles { get; init; }
    /// <summary>Height at which a train is hooked on.</summary>
    public double? CouplerHeight { get; init; }
    /// <summary>Which axle is driven: rear or middle.</summary>
    public string? Drive { get; init; }
    /// <summary>"wires" for something that lives on them.</summary>
    public string? Power { get; init; }
    /// <summary>The joint in the middle of a long bus: where it is and how far it bends.</summary>
    public (Vec3 At, double Max)? Joint { get; init; }
    /// <summary>False for something that has no machinery to speak of, so that nobody looks for any.</summary>
    public bool ListsJoints { get; init; } = true;
    /// <summary>Where cars stand on it, if it's made to carry them.</summary>
    public CarDeck? Hold { get; init; }
    /// <summary>For boats: how far they reach below the water, how far one that dives sinks, and how far a yacht leans in the wind, in radians.</summary>
    public double? Draught { get; init; }
    public double? Dive { get; init; }
    public double? Heel { get; init; }
    /// <summary>How high something hovers.</summary>
    public double? Float { get; init; }
}

/// <summary>What a drawing says about the vehicle it has made.</summary>
/// <param name="Data">Null for a car: that tells everything by its design.</param>
/// <param name="OpenEdges">Edges where its skin gapes. Always 0, or something is wrong.</param>
internal sealed record Drawn(VehicleData? Data, Coupling? Coupling = null, int OpenEdges = 0)
{
    /// <summary>What it offers to others, while <see cref="Coupling"/> is what it's hitched to.</summary>
    public Coupling? Offers { get; init; }
    /// <summary>Its simple shape for physics, if a box won't do.</summary>
    public Hull? Shape { get; init; }
}
