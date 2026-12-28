namespace BadMotors.Core;

/// <summary>
/// A place for one person: at the top of the cushion for somebody who sits or lies, on the floor for somebody who stands.
/// </summary>
/// <param name="Parent">The part it moves along with.</param>
/// <param name="Position">Measured from the middle of the car on the ground, like the pivot of a part.</param>
/// <param name="Role">driver, passenger, operator...</param>
/// <param name="Pose">sit, lie, stand, or ride for astride a motorbike.</param>
/// <param name="Turn">Which way the person looks: 0 is ahead, and it counts in radians about Y.</param>
/// <param name="Door">The door to get in and out, or null when nothing opens.</param>
/// <param name="Exit">A spot outside that door where somebody can stand.</param>
/// <param name="Controls">What's worked from here, see <see cref="Control"/>.</param>
public sealed record Place(string Name, string Parent, Vec3 Position, string Role, string Pose, double Turn, string? Door, Vec3 Exit, IReadOnlyList<string> Controls);

/// <summary>Room for things: a trunk, a bed, a tank. All of it is really empty.</summary>
/// <param name="Position">The middle of its floor.</param>
/// <param name="Kind">trunk, hold, bed, deck, tank or container.</param>
/// <param name="Size">Width, height and length.</param>
/// <param name="Volume">In cubic metres. A round tank holds less than its box.</param>
/// <param name="Open">True when nothing covers it.</param>
/// <param name="Doors">Everything that has to open to reach it.</param>
public sealed record CargoSpace(string Name, string Parent, Vec3 Position, string Kind, Vec3 Size, double Volume, bool Open, IReadOnlyList<string> Doors);

/// <summary>A place that a builder notes down while it draws a bed or a bench. <see cref="Seating"/> makes a <see cref="Place"/> of it.</summary>
internal sealed record PlaceMark(string Parent, Vec3 At, string Role = "passenger", string Pose = "sit", double Turn = 0, string? Door = null)
{
    /// <summary>Nothing opens here, however near the next door is.</summary>
    public bool NoDoor { get; init; }
    /// <summary>The spot where somebody gets out, if it isn't to be looked for.</summary>
    public Vec3? Exit { get; init; }
}

/// <summary>A rough box that a builder notes down for cargo. <see cref="Stowage"/> measures how much of it is really clear.</summary>
/// <param name="Floor">The middle of its floor.</param>
internal sealed record SpaceMark(string Parent, Vec3 Floor, double Width, double Height, double Length)
{
    /// <summary>What it is, when that can't be seen from its surroundings.</summary>
    public string? Kind { get; init; }
    /// <summary>What may lead into it, or null to look for doors nearby.</summary>
    public string[]? Doors { get; init; }
    /// <summary>Whether it's open at the top, or null to look for a roof.</summary>
    public bool? Open { get; init; }
    /// <summary>Takes the box as it is, without measuring.</summary>
    public bool Exact { get; init; }
    /// <summary>How much of the box a round tank fills.</summary>
    public double Fill { get; init; } = 1;
}
