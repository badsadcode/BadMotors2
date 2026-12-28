namespace BadMotors.Core;

/// <summary>Whatever hovers, and what doesn't exist yet.</summary>
public sealed partial record CarType
{
    private static CarType[] HoverAndSciFi()
    {
        CarType Make(string id, string label, string group, string home, string work, double length, double width, double height, string[] paints, string paint2, Dictionary<string, object>? more = null) =>
            Other(id, label, group, home, id, paints, paint2, With(new() { ["work"] = work, ["length"] = length, ["width"] = width, ["height"] = height }, more ?? []));
        return
        [
            Make("hovercraft", "Small hovercraft", "Boats", "90s", "Hover", 4.3, 2.2, 1.95, ["#c7371c", "#1f5a86", "#e0a516", "#2d6a4a", "#23272b", "#3f8f9c"], "#f0eee6"),
            Make("lander", "Landing hovercraft", "Military", "80s", "Hover", 26.5, 14.2, 7.4, ["#5b6166", "#4b5036", "#6b7378", "#8a7a58", "#43483f", "#4a5a66"], "#33383b", new() { ["matte"] = true }),
            Make("hovercar", "Hover car", "Sci-fi", "modern", "Hover", 4.7, 2.05, 1.16, ["#2b3f8c", "#c8341c", "#d9dcdc", "#23272b", "#d99a16", "#3f8f7c"], "#23272b"),
            Make("rover", "Moon rover", "Sci-fi", "modern", "Explore", 6.4, 3.6, 3.7, ["#e6e3da", "#d9d6cc", "#c9ccce", "#d9a23a", "#c25a1c", "#8fa3ad"], "#c25a1c", new() { ["wheelRadius"] = 0.6 }),
            Make("walker", "Walker", "Sci-fi", "modern", "Walk", 3.4, 3.5, 4.6, ["#5b6166", "#4b5036", "#8a7a58", "#6b7378", "#7a3b28", "#43483f"], "#33383b", new() { ["matte"] = true }),
            Make("dropship", "Dropship", "Sci-fi", "modern", "Fly", 13.0, 9.4, 4.4, ["#4b5036", "#5b6166", "#6b7378", "#8a7a58", "#3f4a52", "#43483f"], "#33383b", new() { ["numbered"] = false, ["matte"] = true, ["arms"] = "guns", ["payload"] = "none", ["thrusters"] = "four", ["tailShape"] = "twin", ["fittings"] = "full" }),
        ];
    }

    /// <summary>What only this version has.</summary>
    private static CarType[] Future()
    {
        CarType Make(string id, string label, string work, double length, double width, double height, string[] paints, string paint2, Dictionary<string, object> more) =>
            Other(id, label, "Sci-fi", "modern", id, paints, paint2, With(new() { ["work"] = work, ["length"] = length, ["width"] = width, ["height"] = height, ["fittings"] = "full" }, more)) with { IsNew = true };
        string[] army = ["#5b6166", "#4b5036", "#8a7a58", "#6b7378", "#3f4a52", "#7a3b28"], bright = ["#c8341c", "#2b3f8c", "#d99a16", "#3f8f7c", "#d9dcdc", "#6b3f8c"], space = ["#e6e3da", "#c9ccce", "#8fa3ad", "#d9a23a", "#5b6166", "#7f95a8"];
        return
        [
            Make("hovertank", "Hover tank", "Aim", 7.2, 3.8, 2.6, army, "#33383b", new() { ["matte"] = true, ["numbered"] = false, ["arms"] = "guns" }),
            Make("speeder", "Hover bike", "Hover", 3.1, 0.95, 1.2, bright, "#23272b", new() { ["numbered"] = false, ["arms"] = "none" }),
            Make("buggy", "Moon buggy", "Explore", 3.5, 2.3, 2.1, space, "#c25a1c", new() { ["numbered"] = false, ["wheelRadius"] = 0.45, ["payload"] = "crates" }),
            Make("orehauler", "Ore hauler", "Unload", 15.0, 5.6, 5.8, ["#d99a16", "#c25a1c", "#e6e3da", "#5b6166", "#2f6b4a", "#a8231f"], "#2f3234", new() { ["wheelRadius"] = 1.0, ["payload"] = "ore" }),
            Make("strider", "Cargo strider", "Walk", 4.8, 3.2, 3.9, army, "#33383b", new() { ["matte"] = true, ["payload"] = "crates", ["arms"] = "none" }),
            Make("starfighter", "Star fighter", "Fly", 11.5, 9.0, 3.3, ["#c9ccce", "#5b6166", "#8c2a22", "#2b3f8c", "#d9a23a", "#3f4a52"], "#8c2a22", new() { ["wingShape"] = "swept", ["thrusters"] = "two", ["arms"] = "guns" }),
            Make("shuttle", "Orbital shuttle", "Fly", 19.0, 12.0, 6.4, ["#e6e3da", "#d9dcdc", "#c9ccce", "#8fa3ad", "#e0b01a", "#c25a1c"], "#23272b", new() { ["payload"] = "containers", ["tailShape"] = "single", ["thrusters"] = "four", ["arms"] = "none" }),
            Make("freighter", "Star freighter", "Fly", 34.0, 13.0, 9.0, ["#8b9196", "#d99a16", "#5b6166", "#7a3b28", "#3f5f7a", "#e6e3da"], "#33383b", new() { ["payload"] = "containers", ["thrusters"] = "four", ["arms"] = "none" }),
            Make("drone", "Cargo drone", "Fly", 3.4, 3.4, 1.5, bright, "#23272b", new() { ["numbered"] = false, ["payload"] = "crates", ["thrusters"] = "four" }),
        ];
    }
}
