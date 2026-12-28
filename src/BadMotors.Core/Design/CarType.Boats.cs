namespace BadMotors.Core;

/// <summary>Everything that floats, from a motorboat to a container ship. Their height is counted from the water to the masthead.</summary>
public sealed partial record CarType
{
    /// <summary>True for a real boat. A hovercraft only looks like one.</summary>
    public bool OnWater => Bones.ContainsKey("draught");

    private static CarType Boat(string id, string label, string home, string work, double length, double width, double height, double draught, string[] paints, string paint2, Dictionary<string, object> more) =>
        Other(id, label, "Boats", home, id, paints, paint2, With(new() { ["work"] = work, ["length"] = length, ["width"] = width, ["height"] = height, ["draught"] = draught }, more));

    /// <summary>One that has a name, but no number on its bow.</summary>
    private static Dictionary<string, object> Named(string name) => new() { ["sign"] = name, ["numbered"] = false };

    private static CarType[] Boats() =>
    [
        Boat("motorboat", "Motorboat", "90s", "Sail", 7.2, 2.5, 2.45, 0.62, ["#1f3f6b", "#a3171b", "#17181a", "#2f6b4a", "#3f8f9c", "#c98a1e"], "#f0eee6",
            new() { ["frame"] = "paint2" }),
        Boat("cutter", "Fishing cutter", "70s", "Sail", 17.0, 5.2, 9.0, 2.1, ["#1f5a86", "#2d6a4a", "#8c2a1e", "#22282c", "#c25a1c", "#3f8f9c"], "#ece8da",
            new() { ["sign"] = "MEWA" }),
        Boat("tug", "Harbour tug", "80s", "Sail", 26.0, 9.2, 13.0, 3.4, ["#a8281c", "#1f2f4a", "#22282c", "#2d6a4a", "#c7741c", "#1f5a86"], "#ece8da",
            new() { ["sign"] = "BORSUK" }),
        Boat("ferry", "Car ferry", "90s", "Sail", 46.0, 13.0, 16.5, 2.6, ["#1f4f7a", "#2d6a4a", "#a8281c", "#1f2f4a", "#c7741c", "#3f8f9c"], "#f0eee6",
            new(Named("JAKOŚ BĘDZIE")) { ["broadside"] = true }),
        Boat("pirate", "Pirate ship", "20s", "Sail", 34.0, 8.0, 27.0, 2.9, ["#5c1f1a", "#1c1b1d", "#1f3b34", "#22324a", "#5a3a20", "#4a2340"], "#a87a2c",
            new(Named("ZŁY POMYSŁ")) { ["matte"] = true }),
        Boat("longship", "Viking longship", "20s", "Row", 24.0, 5.0, 11.5, 0.95, ["#9c2a22", "#24486e", "#2f5a3c", "#b8791e", "#3a2f2a", "#6e2f4e"], "#d8c9a0",
            new(Named("TYLKO POPATRZEĆ")) { ["matte"] = true }),
        Boat("cog", "Baltic cog", "20s", "Sail", 23.5, 7.4, 20.0, 2.2, ["#8f2620", "#1f4468", "#2d5b42", "#b98420", "#5a3a20", "#4b4f52"], "#d8c9a0",
            new(Named("ŚLEDŹ I SPÓŁKA")) { ["matte"] = true }),
        Boat("submarine", "Submarine", "60s", "Dive", 34.0, 4.3, 6.6, 3.2, ["#2c3438", "#d9a514", "#1f3f5a", "#3d4a3c", "#17191b", "#8c2a1e"], "#d8d6cc",
            new(Named("GŁĘBOKI SENS")) { ["tower"] = true, ["frame"] = "paint", ["matte"] = true }),
        Boat("containership", "Container ship", "90s", "Unload", 150.0, 23.0, 34.0, 8.0, ["#1d3a5c", "#8c2420", "#1f5a4a", "#23272b", "#b8581c", "#3f7f96"], "#ebe8dc",
            new(Named("NIE MIEŚCI SIĘ")) { ["banner"] = true }),
        Boat("yacht", "Sailing yacht", "90s", "Sail", 12.2, 3.8, 17.5, 2.0, ["#1f3a5f", "#a3171b", "#1f5a4a", "#17181a", "#c9741c", "#3f8f9c"], "#f0eee6", Named("NIE WIEJE")),
        Boat("trawler", "Stern trawler", "80s", "Haul", 36.0, 9.6, 17.5, 4.2, ["#1f4f7a", "#a8281c", "#2d6a4a", "#c25a1c", "#22282c", "#3f8f9c"], "#ece8da",
            new() { ["sign"] = "GRUBA RYBA" }),
        Boat("pusher", "River pusher", "80s", "Sail", 19.0, 8.2, 8.9, 1.6, ["#1f5a86", "#a8281c", "#2d6a4a", "#c7741c", "#23272b", "#3f7f96"], "#ece8da",
            new(Named("BEZ POŚPIECHU")) { ["push"] = "barge", ["freight"] = "coal" }),
        Boat("barge", "River barge", "80s", "Hatches", 40.0, 9.0, 2.4, 1.9, ["#2d5a3d", "#1f4f7a", "#23272b", "#b06a1e", "#7a2e22", "#4b5a60"], "#8f9a9c",
            new(Named("NIE PCHAJ SIĘ")) { ["freight"] = "sand" }),
    ];
}
