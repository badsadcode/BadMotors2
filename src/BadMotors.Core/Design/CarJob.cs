namespace BadMotors.Core;

/// <summary>What a car does for a living. Most jobs bolt something on and change the paint.</summary>
public sealed record CarJob(string Id, string Label)
{
    public static readonly CarJob[] All =
    [
        new("civilian", "Civilian"), new("taxi", "Taxi"), new("police", "Police"), new("rescue", "Rescue"),
        new("expedition", "Expedition"), new("rally", "Rally"), new("military", "Military"), new("wasteland", "Wasteland"),
    ];

    public static CarJob Get(string id) => All.FirstOrDefault(j => j.Id == id) ?? throw new FormatException($"Unknown job \"{id}\". There are: {string.Join(", ", All.Select(j => j.Id))}.");
}
