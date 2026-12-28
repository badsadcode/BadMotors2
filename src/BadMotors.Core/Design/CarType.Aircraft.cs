namespace BadMotors.Core;

/// <summary>Everything that flies. Its width is the span of the wings; the body has a width of its own.</summary>
public sealed partial record CarType
{
    private static CarType Flyer(string id, string label, string home, string shape, double length, double width, double height, double wheelRadius, string[] paints, string paint2, Dictionary<string, object> more) =>
        Other(id, label, "Aircraft", home, shape, paints, paint2, With(new() { ["work"] = "Fly", ["frame"] = "paint2", ["length"] = length, ["width"] = width, ["height"] = height, ["wheelRadius"] = wheelRadius }, more));

    private static CarType[] Aircraft() =>
    [
        Flyer("propplane", "Light aircraft", "70s", "plane", 8.2, 10.9, 2.7, 0.2, ["#a8231f", "#275a8c", "#2f6b4a", "#c25a1c", "#1f2f4a", "#c79a2e"], "#ece8da",
            new() { ["wheelbase"] = 1.68, ["body"] = 1.12, ["chord"] = 1.55 }),
        Flyer("helicopter", "Helicopter", "80s", "helicopter", 11.0, 2.05, 3.7, 0.3, ["#c25a1c", "#275a8c", "#a8231f", "#2f6b4a", "#4b5036", "#d9a514"], "#ece8da",
            new() { ["wheelbase"] = 2.9, ["rotor"] = 11.8 }),
        Flyer("rescuecopter", "Rescue helicopter", "90s", "helicopter", 11.0, 2.05, 3.7, 0.3, ["#c8241c", "#d9a514", "#d8551a", "#275a8c", "#2f8a4a", "#d7dadb"], "#f2f0e8",
            new() { ["rescue"] = true, ["sign"] = "RESCUE", ["wheelbase"] = 2.9, ["rotor"] = 11.8 }),
        Flyer("waterbomber", "Water bomber", "80s", "waterbomber", 19.8, 28.0, 8.9, 0.5, ["#e0b01a", "#c8241c", "#d8551a", "#d7dadb", "#275a8c", "#2f6b4a"], "#b8201a",
            new() { ["body"] = 2.6, ["chord"] = 3.3 }),
        Flyer("cropduster", "Crop duster", "80s", "cropduster", 9.3, 12.6, 3.1, 0.36, ["#e0b01a", "#a8231f", "#2f6b4a", "#275a8c", "#c25a1c", "#d7dadb"], "#24476e",
            new() { ["body"] = 1.06, ["chord"] = 1.9 }),
        Flyer("bizjet", "Business jet", "2000s", "bizjet", 14.8, 14.5, 4.7, 0.3, ["#1f2f4a", "#8c1f1c", "#2f3a40", "#2d5a3d", "#a07a3a", "#275a8c"], "#f0eee6",
            new() { ["body"] = 1.9, ["chord"] = 2.75 }),
        Flyer("airliner", "Airliner", "2000s", "airliner", 31.7, 29.2, 9.6, 0.5, ["#275a8c", "#a8231f", "#2f6b4a", "#c25a1c", "#5a2f6b", "#c79a2e"], "#f0eee6",
            new() { ["body"] = 3.4, ["chord"] = 6.0 }),
        Flyer("warbird", "Propeller fighter", "40s", "warbird", 9.15, 11.2, 3.4, 0.34, ["#4b5036", "#5b6670", "#8a7a58", "#8b9196", "#2f3f52", "#6a6243"], "#a9b0b0",
            new() { ["matte"] = true, ["body"] = 0.94, ["chord"] = 2.5 }),
        Flyer("fighter", "Jet fighter", "80s", "fighter", 14.6, 9.4, 4.6, 0.34, ["#6b767d", "#4b5036", "#8a7a58", "#3f4a55", "#5a5a3c", "#9aa3a6"], "#aab2b4",
            new() { ["matte"] = true, ["body"] = 1.44, ["chord"] = 5.3 }),
        Flyer("gunship", "Attack helicopter", "80s", "gunship", 13.4, 4.4, 3.9, 0.36, ["#4b5036", "#5a5a3c", "#8a7a58", "#43483f", "#6b767d", "#2f3230"], "#7d8468",
            new() { ["matte"] = true, ["body"] = 1.36, ["rotor"] = 12.6 }),
        Flyer("airlifter", "Cargo plane", "70s", "airlifter", 34.8, 40.0, 11.6, 0.66, ["#5b6670", "#4b5036", "#8a7a58", "#8b9196", "#5a5a3c", "#d7dadb"], "#8d9798",
            new() { ["matte"] = true, ["body"] = 4.3, ["chord"] = 5.0 }),
        Flyer("heavylift", "Heavy-lift helicopter", "70s", "heavylift", 16.4, 4.1, 5.75, 0.36, ["#4b5036", "#5a5a3c", "#8a7a58", "#5b6670", "#c8241c", "#d7dadb"], "#3b3f2c",
            new() { ["matte"] = true, ["body"] = 3.2, ["rotor"] = 15.4 }),
    ];
}
