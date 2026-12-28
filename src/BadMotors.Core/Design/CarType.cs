namespace BadMotors.Core;

/// <summary>A kind of car: its bones. `Bones` replace numbers of the plain sedan in <see cref="CarDesign"/>.</summary>
/// <param name="PaintIndex">Which of the six paints of an era this type wears when the seed is 0.</param>
public sealed record CarType(string Id, string Label, int PaintIndex, Dictionary<string, object> Bones)
{
    /// <summary>The other types follow in stage two, see docs/porting-plan.md.</summary>
    public static readonly CarType[] All =
    [
        new("sedan", "Sedan", 0, []),
    ];

    public static CarType Get(string id) => All.FirstOrDefault(t => t.Id == id) ?? throw new FormatException($"The type \"{id}\" isn't in this version yet. There are: {string.Join(", ", All.Select(t => t.Id))}.");
}
