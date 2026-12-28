namespace BadMotors.Core;

/// <summary>Everything without the body of a car. Only the settings listed here can be changed on them.</summary>
public sealed partial record CarType
{
    private static string[] Company => ["#d7d8d4", "#23406e", "#a62a1c", "#d8a516", "#2f6b4a", "#4a4d50"];
    private const string Silver = "#c9ccce";

    /// <summary>What draws it, for everything that isn't a car.</summary>
    public string? Shape => Bones.GetValueOrDefault("shape") as string;

    private static CarType Other(string id, string label, string group, string home, string shape, string[] paints, string paint2, Dictionary<string, object> bones) =>
        new(id, label, group, null, home, With(bones, new() { ["shape"] = shape, ["paint2"] = paint2 })) { Paints = paints };

    private static CarType Semi(string id, string label, string carries, double length, double height, double wheelRadius, string[] paints, Dictionary<string, object> more) =>
        Other(id, label, "Trailers", "90s", "semitrailer", paints, Silver, With(new() { ["carries"] = carries, ["length"] = length, ["width"] = 2.55, ["height"] = height, ["wheelRadius"] = wheelRadius }, more));

    private static CarType Rail(string id, string label, string home, double length, double width, double height, double wheelRadius, string[] paints, string paint2, Dictionary<string, object> more) =>
        Other(id, label, "Rail", home, id, paints, paint2, With(new() { ["length"] = length, ["width"] = width, ["height"] = height, ["wheelRadius"] = wheelRadius }, more));

    private static CarType Cart(string id, string label, string home, double length, double width, double height, double wheelRadius, string cargo, string[] paints) =>
        new(id, label, "Carts", null, home, new() { ["shape"] = id, ["length"] = length, ["width"] = width, ["height"] = height, ["wheelRadius"] = wheelRadius, ["cargo"] = cargo }) { Paints = paints };

    private static string[] Wagons => ["#6b3524", "#4e5456", "#34523e", "#7d6a4a", "#2e3f52", "#8a3a24"];
    private const string Ivory = "#e8dfc4", Bone = "#d9d4c4";

    private static CarType[] RailVehicles() =>
    [
        Rail("tram", "City tram", "70s", 13.5, 2.4, 3.05, 0.33, ["#a3211f", "#c6a21c", "#2f6b4a", "#275a8c", "#c25a1c", "#4a4f53"], "#e8e0c6", new() { ["windows"] = 7.0, ["current"] = "pantograph", ["under"] = "boxes" }),
        Rail("oldtram", "Old tram", "60s", 9.6, 2.16, 3.2, 0.4, ["#8c1f1c", "#2d5a3d", "#24476e", "#b98a22", "#5a3a2a", "#e2dcc8"], Ivory, new() { ["windows"] = 5.0, ["current"] = "pole", ["under"] = "boxes" }),
        Rail("railbus", "Railbus", "60s", 12.4, 2.8, 3.35, 0.44, ["#9c1f1d", "#2d5a3d", "#24476e", "#c08a1e", "#5a3a2a", "#4a4f53"], Ivory, new() { ["windows"] = 6.0, ["under"] = "tanks" }),
        Rail("coach", "Passenger coach", "70s", 20.5, 2.86, 4.0, 0.46, ["#3c4a34", "#24476e", "#7a2320", "#5a3a2a", "#2d5a3d", "#4a4f53"], "#3c4a34", new() { ["windows"] = 10.0, ["under"] = "tanks" }),
        Rail("electric", "Electric locomotive", "70s", 15.9, 2.95, 3.95, 0.62, ["#2f5d46", "#9c1f1d", "#24476e", "#b5561f", "#5a3a2a", "#4a4f53"], "#d6a622", new() { ["current"] = "pantograph", ["under"] = "boxes" }),
        Rail("diesel", "Diesel locomotive", "70s", 14.2, 2.9, 4.15, 0.55, ["#b5561f", "#2f5d46", "#24476e", "#9c1f1d", "#c79a2e", "#4a4f53"], "#d9b23a", new() { ["under"] = "tanks" }),
        Rail("steam", "Steam tank engine", "60s", 9.6, 2.95, 4.1, 0.62, ["#18191a", "#1f3d2b", "#1c2f4a", "#5c1717", "#2b2d2f", "#3a4a30"], "#a3211f", []),
        Rail("boxcar", "Boxcar", "60s", 10.8, 2.75, 3.8, 0.48, Wagons, Bone, new() { ["under"] = "none" }),
        Rail("gondola", "Open wagon", "70s", 13.0, 2.9, 2.75, 0.46, Wagons, Bone, new() { ["cargo"] = "coal", ["under"] = "none" }),
        Rail("hopper", "Hopper wagon", "70s", 11.6, 2.9, 3.5, 0.46, ["#4e5456", .. Wagons], Bone, new() { ["cargo"] = "gravel", ["under"] = "none" }),
        Rail("tankcar", "Tank wagon", "70s", 12.2, 2.7, 3.95, 0.46, ["#26282a", "#8b9196", "#a3211f", "#d9d4c4", "#c79a2e", "#34523e"], "#d0791a", new() { ["under"] = "none" }),
        Rail("flatcar", "Flat wagon", "80s", 14.4, 2.7, 1.26, 0.46, Wagons, Bone, new() { ["cargo"] = "container", ["under"] = "none" }),
        Rail("handcar", "Handcar", "60s", 2.3, 1.75, 1.55, 0.25, ["#c79a2e", "#9c1f1d", "#34523e", "#4e5456", "#24476e", "#6b3524"], Bone, []),
        Rail("minecart", "Mine cart", "60s", 1.75, 1.02, 1.2, 0.17, ["#54514c", "#6b3524", "#7a5a2a", "#3d4346", "#34523e", "#8a3a24"], Bone, new() { ["cargo"] = "coal" }),
    ];

    private static CarType Bus(string id, string label, string group, string home, string shape, string[] paints, string paint2, Dictionary<string, object> bones) => Other(id, label, group, home, shape, paints, paint2, bones);

    private static CarType[] Buses() =>
    [
        Bus("citybus", "City bus", "Buses", "80s", "city", ["#a8231f", "#d9a514", "#2f6b4a", "#275a8c", "#c25a1c", "#4a4f53"], Ivory, new()
        {
            ["length"] = 11.0, ["width"] = 2.5, ["height"] = 3.06, ["wheelbase"] = 5.4, ["frontOverhang"] = 2.5, ["clearance"] = 0.36, ["wheelRadius"] = 0.48, ["windows"] = 6.0,
        }),
        Bus("bendybus", "Articulated bus", "Buses", "80s", "city", ["#a8231f", "#d9a514", "#2f6b4a", "#275a8c", "#c25a1c", "#4a4f53"], Ivory, new()
        {
            ["bendy"] = true, ["length"] = 16.5, ["width"] = 2.5, ["height"] = 3.06, ["wheelbase"] = 5.4, ["frontOverhang"] = 2.5, ["clearance"] = 0.36, ["wheelRadius"] = 0.48, ["windows"] = 6.0,
        }),
        Bus("trolleybus", "Trolleybus", "Buses", "80s", "city", ["#a8231f", "#2f6b4a", "#275a8c", "#d9a514", "#c25a1c", "#4a4f53"], Ivory, new()
        {
            ["trolley"] = true, ["length"] = 11.4, ["width"] = 2.5, ["height"] = 3.1, ["wheelbase"] = 5.6, ["frontOverhang"] = 2.55, ["clearance"] = 0.36, ["wheelRadius"] = 0.48, ["windows"] = 6.0,
        }),
        Bus("touring", "Touring coach", "Buses", "90s", "touring", ["#e4e2da", "#1f3f6b", "#7a1f22", "#c9a227", "#2f5a48", "#8d949a"], "#24476e", new()
        {
            ["sign"] = "DALEKA DROGA", ["length"] = 12.2, ["width"] = 2.55, ["height"] = 3.62, ["wheelbase"] = 6.2, ["frontOverhang"] = 2.75, ["clearance"] = 0.32, ["wheelRadius"] = 0.5, ["windows"] = 6.0,
        }),
        Bus("schoolbus", "School bus", "Buses", "90s", "school", ["#e0a010", "#d98c14", "#e4e2da", "#2f5a86", "#2f6b4a", "#a8231f"], "#17181a", new()
        {
            ["sign"] = "SCHOOL BUS", ["work"] = "Stop", ["length"] = 10.4, ["width"] = 2.44, ["height"] = 3.12, ["wheelbase"] = 6.1, ["frontOverhang"] = 0.95, ["clearance"] = 0.42, ["wheelRadius"] = 0.48, ["windows"] = 9.0,
        }),
        Bus("palace", "American motorhome", "Campers", "90s", "land", ["#e6dfcd", "#d9d4c8", "#c9b48c", "#8c979e", "#3f5a6b", "#5a2f2a"], "#7a4326", new()
        {
            ["length"] = 10.8, ["width"] = 2.52, ["height"] = 3.2, ["wheelbase"] = 6.3, ["frontOverhang"] = 1.75, ["clearance"] = 0.34, ["wheelRadius"] = 0.47, ["awning"] = "rolled",
        }),
    ];

    private static CarType[] Carts() =>
    [
        Cart("wheelbarrow", "Wheelbarrow", "80s", 1.45, 0.66, 0.68, 0.19, "sand", ["#2f6b4a", "#c25a1c", "#275a8c", "#8f1d1f", "#c79a2e", "#8b9196"]),
        Cart("handcart", "Hand cart", "60s", 2.6, 1.3, 1.1, 0.42, "crates", ["#7d5a34", "#2d5a3d", "#24476e", "#8c1f1c", "#b98a22", "#4e5456"]),
        Cart("horsecart", "Horse cart", "60s", 4.6, 1.75, 1.5, 0.62, "barrels", ["#7d5a34", "#2d5a3d", "#8c1f1c", "#24476e", "#b98a22", "#4e5456"]),
        Cart("haywagon", "Hay wagon", "60s", 5.8, 2.05, 1.95, 0.52, "hay", ["#7d5a34", "#2d5a3d", "#8c1f1c", "#24476e", "#b98a22", "#4e5456"]),
        Cart("farmtrailer", "Farm trailer", "80s", 5.2, 2.1, 1.7, 0.42, "gravel", ["#a63a1f", "#2f6b4a", "#275a8c", "#c79a2e", "#8b9196", "#5b6b4d"]),
        Cart("trolley", "Shopping trolley", "90s", 0.98, 0.56, 1.02, 0.062, "none", ["#c0281f", "#275a8c", "#2f8a4a", "#d8a516", "#d0791a", "#4a4d50"]),
    ];

    private static CarType[] Trailers() =>
    [
        Semi("boxsemi", "Box semi-trailer", "box", 14.6, 4.05, 0.5, Company, new() { ["us"] = true }),
        Semi("curtainsemi", "Curtain-side semi-trailer", "curtain", 13.6, 3.98, 0.5, Company, []),
        Semi("flatsemi", "Flatbed semi-trailer", "flat", 12.6, 2.75, 0.5, Company, new() { ["cargo"] = "container" }),
        Semi("tanksemi", "Tank semi-trailer", "tank", 11.8, 3.55, 0.5, Company, new() { ["us"] = true }),
        Semi("dumpsemi", "Tipper semi-trailer", "dump", 9.4, 2.95, 0.5, ["#c9781e", "#a62a1c", "#2f5f8a", "#4f6b46", "#d7d8d4", "#d8a516"], new() { ["cargo"] = "gravel" }),
        Semi("lowsemi", "Low loader", "low", 13.2, 1.9, 0.4, ["#d8a516", "#a62a1c", "#2f5f8a", "#4f6b46", "#c9781e", "#4a4d50"], []),
        Semi("carsemi", "Car carrier", "cars", 14.2, 3.4, 0.4, ["#a62a1c", "#23406e", "#d8a516", "#d7d8d4", "#2f6b4a", "#4a4d50"], []),
        Other("cartrailer", "Small trailer", "Trailers", "80s", "utility", ["#8b9196", "#a63a1f", "#275a8c", "#2f6b4a", "#c79a2e", "#4a4d50"], "#8b9196",
            new() { ["length"] = 3.1, ["width"] = 1.62, ["height"] = 0.92, ["wheelRadius"] = 0.28, ["cargo"] = "none" }),
        Other("caravan", "Caravan", "Trailers", "70s", "caravan", ["#c9862a", "#4f7a8c", "#a8431f", "#6f7f3c", "#8a5a3a", "#7a6a9a"], "#ece6d6",
            new() { ["length"] = 4.9, ["width"] = 1.98, ["height"] = 2.35, ["wheelRadius"] = 0.3 }),
        Other("boattrailer", "Boat on a trailer", "Trailers", "90s", "boat", ["#23406e", "#a3171b", "#2f6b4a", "#17181a", "#c98a1e", "#3f8f9c"], "#eeeae0",
            new() { ["length"] = 6.1, ["width"] = 2.0, ["height"] = 1.95, ["wheelRadius"] = 0.3 }),
        Other("carhauler", "Car trailer", "Trailers", "90s", "hauler", ["#8b9196", "#a63a1f", "#275a8c", "#17181a", "#c79a2e", "#2f6b4a"], "#8b9196",
            new() { ["length"] = 6.6, ["width"] = 2.4, ["height"] = 0.95, ["wheelRadius"] = 0.29 }),
    ];
}
