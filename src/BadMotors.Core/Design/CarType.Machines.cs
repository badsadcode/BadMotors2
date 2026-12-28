namespace BadMotors.Core;

/// <summary>Machines and army vehicles.</summary>
public sealed partial record CarType
{
    private const string Dark = "#2f3234", Olive = "#3b3f2c";

    private static CarType Machine(string id, string label, string group, string home, double length, double width, double height, double wheelbase, double wheelRadius, string[] paints, string paint2, Dictionary<string, object> more) =>
        Other(id, label, group, home, more.TryGetValue("shape", out object? shape) ? (string)shape : id, paints, paint2, With(new() { ["length"] = length, ["width"] = width, ["height"] = height, ["wheelbase"] = wheelbase, ["wheelRadius"] = wheelRadius }, more));

    /// <summary>Something that aims, in dull green, grey or sand.</summary>
    private static CarType Army(string id, string label, string home, double length, double width, double height, double wheelbase, double wheelRadius, Dictionary<string, object> more, string sixth = "#5b6166") =>
        Machine(id, label, "Military", home, length, width, height, wheelbase, wheelRadius, ["#4b5036", "#5a5a3c", "#8a7a58", "#43483f", "#6a6243", sixth], Olive, new(more) { ["work"] = "Aim", ["matte"] = true });

    private static CarType[] Machines() =>
    [
        Machine("excavator", "Excavator", "Construction", "80s", 8.6, 2.8, 3.0, 3.4, 0.42, ["#d99a16", "#c25a1c", "#d8c21a", "#a8231f", "#2f6b4a", "#8b9196"], Dark,
            new() { ["clearance"] = 0.45, ["shoe"] = 0.6, ["arm"] = 2.75, ["bucket"] = 1.15 }),
        Machine("dozer", "Bulldozer", "Construction", "80s", 5.4, 2.5, 3.1, 2.6, 0.45, ["#d6a11a", "#c25a1c", "#d8c21a", "#a8231f", "#2f6b4a", "#8b9196"], Dark,
            new() { ["clearance"] = 0.42, ["shoe"] = 0.54, ["blade"] = 3.3 }),
        Machine("loader", "Wheel loader", "Construction", "80s", 7.2, 2.5, 3.3, 2.95, 0.74, ["#d99a16", "#c25a1c", "#d8c21a", "#a8231f", "#2f6b4a", "#8b9196"], Dark,
            new() { ["clearance"] = 0.46, ["bucket"] = 2.6 }),
        Machine("steamroller", "Steamroller", "Construction", "40s", 5.0, 2.1, 3.15, 2.9, 0.8, ["#2d5a3d", "#1f2224", "#5c1717", "#24476e", "#6b3524", "#4a4f53"], "#9c1f1d",
            new() { ["frame"] = "paint2" }),
        Machine("crane", "Crawler crane", "Construction", "80s", 9.8, 3.2, 3.1, 3.8, 0.44, ["#a8231f", "#d99a16", "#275a8c", "#c25a1c", "#2f6b4a", "#8b9196"], Dark,
            new() { ["clearance"] = 0.48, ["shoe"] = 0.66 }),
        Machine("forklift", "Forklift", "Construction", "80s", 3.4, 1.15, 2.1, 1.45, 0.32, ["#c25a1c", "#d99a16", "#a8231f", "#2f6b4a", "#275a8c", "#8b9196"], "#26292b",
            new() { ["clearance"] = 0.12, ["mast"] = 2.1, ["cargo"] = "crates" }),
        Machine("tractor", "Tractor", "Farm", "70s", 5.0, 2.05, 2.6, 2.3, 0.78, ["#a8231f", "#2f6b4a", "#c25a1c", "#275a8c", "#d8a516", "#8b9196"], Dark, []),
        Machine("backhoe", "Backhoe loader", "Construction", "80s", 7.1, 2.3, 2.75, 2.45, 0.72, ["#d99a16", "#d8c21a", "#c25a1c", "#a8231f", "#2f6b4a", "#8b9196"], Dark,
            new() { ["arm"] = 1.75, ["bucket"] = 2.3 }),
        Army("tank", "Battle tank", "80s", 9.0, 3.3, 2.35, 4.3, 0.44, new() { ["clearance"] = 0.45, ["shoe"] = 0.56 }),
        Army("carrier", "Eight-wheeled carrier", "80s", 7.4, 2.8, 2.35, 4.4, 0.54, new() { ["clearance"] = 0.46 }, "#d9dbd6"),
        Machine("motorbike", "Motorbike", "Two wheels", "60s", 2.1, 0.76, 1.06, 1.38, 0.32, ["#8c1f1c", "#1f2224", "#24476e", "#2d5a3d", "#b98a22", "#d9d4c4"], "#d9d4c4",
            new() { ["work"] = "Steer" }),
        Machine("sidecar", "Motorbike and sidecar", "Two wheels", "60s", 2.1, 1.68, 1.06, 1.42, 0.33, ["#4b5036", "#1f2224", "#8c1f1c", "#24476e", "#2d5a3d", "#d9d4c4"], "#d9d4c4",
            new() { ["shape"] = "motorbike", ["work"] = "Steer", ["sidecar"] = true }),
        Army("scout", "Scout car", "70s", 5.7, 2.35, 2.3, 3.1, 0.56, new() { ["clearance"] = 0.42 }),
        Army("mrap", "Mine-proof truck", "modern", 6.3, 2.5, 3.05, 3.75, 0.6, new() { ["clearance"] = 0.72 }),
        Army("apc", "Tracked troop carrier", "70s", 5.2, 2.7, 2.4, 3.1, 0.38, new() { ["clearance"] = 0.42, ["shoe"] = 0.4 }),
        Army("howitzer", "Self-propelled gun", "80s", 9.8, 3.2, 3.0, 4.6, 0.42, new() { ["clearance"] = 0.44, ["shoe"] = 0.44 }),
        Army("halftrack", "Half-track", "40s", 6.2, 2.15, 2.25, 3.5, 0.45, new() { ["shoe"] = 0.32 }),
    ];
}
