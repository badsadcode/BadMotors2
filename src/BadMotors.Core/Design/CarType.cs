namespace BadMotors.Core;

/// <summary>
/// A kind of car. An everyday type has only bones, and wears whatever the era brings. A character, such as a muscle car or a fire engine, has a face of its own and keeps it in any era.
/// </summary>
/// <param name="Group">The heading it stands under. Like everything else it may be null, which means: the same as the type in <see cref="Like"/>.</param>
/// <param name="Kind">The everyday type a character is derived from, or null for an everyday type.</param>
/// <param name="Home">The era a character was born in, or null for an everyday type.</param>
/// <param name="Bones">Replace numbers of the plain sedan in <see cref="CarDesign"/> before the era has its say.</param>
public sealed partial record CarType(string Id, string Label, string? Group, string? Kind, string? Home, Dictionary<string, object> Bones)
{
    /// <summary>Another character this one is a variation on: what isn't given here is taken from there.</summary>
    public string? Like { get; init; }
    /// <summary>What a character keeps whatever the era says. Null for an everyday type.</summary>
    public Dictionary<string, object>? Own { get; init; }
    /// <summary>Six colours of its own, instead of those of the era.</summary>
    public string[]? Paints { get; init; }
    /// <summary>Wear and dirt it has by nature, from 0 to 100.</summary>
    public (int Condition, int Dirt)? Aged { get; init; }

    /// <summary>True for what the first version didn't have.</summary>
    public bool IsNew { get; init; }

    /// <summary>A character with nothing to change on the bones.</summary>
    private CarType(string id, string label, string? group, string? kind, string? home) : this(id, label, group, kind, home, []) { }

    /// <summary>All of them. What the old version knows comes first and in its order, because the place in this list decides the paint of those that bring no colours of their own.</summary>
    public static readonly CarType[] All = Complete([.. Everyday(), .. Characters(), .. Trailers(), .. RailVehicles(), .. Carts(), .. Buses(), .. Machines(), .. Aircraft(), .. Boats(), .. HoverAndSciFi(), .. Future()]);
    private static readonly Dictionary<string, CarType> ById = All.ToDictionary(t => t.Id);

    /// <summary>True for a car that stands on a truck frame, with a body of its own behind the cab.</summary>
    public bool IsTruck => Own?.ContainsKey("load") == true;
    public bool OnRails => Group == "Rail";
    /// <summary>True for everything with a frame of its own, from a small trailer to a tank: neither a car nor a bus, a train or a cart.</summary>
    public bool IsMachine => Shape is not null and not "land" && Group is not ("Rail" or "Carts" or "Buses");
    public int Index => Array.IndexOf(All, this);

    public static CarType Get(string id) => ById.GetValueOrDefault(id) ?? throw new FormatException($"The type \"{id}\" isn't in this version yet. There are: {string.Join(", ", All.Select(t => t.Id))}.");

    /// <summary>
    /// Before the war and in the fifties, cars had other bones and not just other clothes. In these eras an everyday type borrows the body of a character.
    /// </summary>
    public CarType In(CarEra era) => Borrowed.GetValueOrDefault((era.Id, Id)) is { } other ? Get(other) : this;

    private static readonly Dictionary<(string Era, string Type), string> Borrowed = new()
    {
        [("20s", "sedan")] = "boxsedan", [("20s", "coupe")] = "streetcoupe", [("20s", "hatchback")] = "boxsedan", [("20s", "city")] = "flivver", [("20s", "estate")] = "boxsedan",
        [("20s", "suv")] = "boxsedan", [("20s", "offroader")] = "flivver", [("20s", "pickup")] = "staketruck", [("20s", "van")] = "oldvan", [("20s", "fullsize")] = "boxsedan",
        [("30s", "sedan")] = "streamliner", [("30s", "coupe")] = "streetcoupe", [("30s", "hatchback")] = "kumpel", [("30s", "city")] = "kumpel", [("30s", "estate")] = "gangster",
        [("30s", "suv")] = "gangster", [("30s", "offroader")] = "farmpickup", [("30s", "pickup")] = "farmpickup", [("30s", "van")] = "oldvan", [("30s", "fullsize")] = "gangster",
        [("50s", "sedan")] = "jukebox", [("50s", "coupe")] = "fincruiser", [("50s", "hatchback")] = "biedronka", [("50s", "city")] = "babelek",
        [("50s", "pickup")] = "roundpickup", [("50s", "van")] = "roundvan", [("50s", "fullsize")] = "fincruiser",
    };

    private static Dictionary<string, object> With(Dictionary<string, object> all, Dictionary<string, object> own)
    {
        var result = new Dictionary<string, object>(all);
        foreach (var (key, value) in own) result[key] = value;
        return result;
    }

    /// <summary>Fills in what a variation takes from the car it's like, and what every character takes from its everyday type.</summary>
    private static CarType[] Complete(CarType[] all)
    {
        var done = new Dictionary<string, CarType>();
        foreach (var type in all)
        {
            var whole = type;
            if (type.Like is { } name)
            {
                var model = done[name];
                whole = type with
                {
                    Group = type.Group ?? model.Group, Kind = type.Kind ?? model.Kind, Home = type.Home ?? model.Home, Bones = With(model.Bones, type.Bones),
                    Own = With(model.Own ?? [], type.Own ?? []), Paints = type.Paints ?? model.Paints, Aged = type.Aged ?? model.Aged,
                };
            }
            if (whole.Kind is { } kind) whole = whole with { Bones = With(done[kind].Bones, whole.Bones) };
            if (whole.Shape is { } shape) whole = whole with { Bones = With(whole.Bones, Proportion.Of(shape).ToDictionary(p => p.Key, _ => (object)1.0)) };
            done[type.Id] = whole;
        }
        return [.. done.Values];
    }

    private static CarType[] Everyday() =>
    [
        new("sedan", "Sedan", "Everyday", null, null),
        new("coupe", "Coupe", "Everyday", null, null, new()
        {
            ["doors"] = 2, ["length"] = 4.35, ["height"] = 1.31, ["wheelbase"] = 2.5, ["pillarB"] = -0.36, ["doorLean"] = 0, ["screenRun"] = 0.68,
            ["rearRun"] = 0.78, ["rearBase"] = 0.16, ["screenBase"] = 0.6, ["roofPeak"] = 0.38, ["tumblehome"] = 0.28, ["clearance"] = 0.17,
        }),
        new("hatchback", "Hatchback", "Everyday", null, null, new()
        {
            ["length"] = 3.95, ["wheelbase"] = 2.5, ["width"] = 1.68, ["height"] = 1.42, ["frontOverhang"] = 0.77, ["screenBase"] = 0.44,
            ["shortDeck"] = true, ["rearRun"] = 0.52, ["rearBase"] = 0.51, ["beltRearY"] = 0.97, ["tailY"] = 0.95, ["pillarB"] = -0.02, ["doorLean"] = 0.1,
            ["tails"] = "tall", ["noseCorner"] = 0.18, ["tailCorner"] = 0.16, ["roofDropR"] = 0.07,
        }),
        new("city", "City car", "Everyday", null, null, new()
        {
            ["doors"] = 2, ["length"] = 3.35, ["wheelbase"] = 2.16, ["width"] = 1.52, ["height"] = 1.38, ["frontOverhang"] = 0.62, ["wheelRadius"] = 0.27,
            ["tyreWidth"] = 0.16, ["screenBase"] = 0.4, ["screenRun"] = 0.5, ["shortDeck"] = true, ["rearRun"] = 0.4, ["rearBase"] = 0.45,
            ["pillarB"] = -0.32, ["doorLean"] = 0, ["tails"] = "tall", ["noseCorner"] = 0.16, ["tailCorner"] = 0.15, ["noseY"] = 0.74, ["cowlY"] = 0.9,
            ["beltRearY"] = 0.92, ["tailY"] = 0.9, ["charY"] = 0.7, ["lampBottom"] = 0.54, ["lampTop"] = 0.67, ["tumblehome"] = 0.2, ["frontTaper"] = 0.07,
        }),
        new("estate", "Estate", "Everyday", null, null, new()
        {
            ["length"] = 4.6, ["height"] = 1.44, ["shortDeck"] = true, ["rearRun"] = 0.24, ["rearBase"] = 0.9, ["roofDropR"] = 0.05, ["beltRearY"] = 0.99,
            ["tailY"] = 0.98, ["tails"] = "tall", ["roofPeak"] = 0.5, ["doorLean"] = 0.1, ["tailCorner"] = 0.14,
        }),
        new("suv", "SUV", "Everyday", null, null, new()
        {
            ["length"] = 4.5, ["width"] = 1.88, ["height"] = 1.77, ["wheelbase"] = 2.7, ["clearance"] = 0.31, ["wheelRadius"] = 0.385, ["tyreWidth"] = 0.235,
            ["frontOverhang"] = 0.85, ["noseY"] = 0.98, ["cowlY"] = 1.12, ["beltRearY"] = 1.19, ["tailY"] = 1.16, ["charY"] = 0.97, ["lampBottom"] = 0.76,
            ["lampTop"] = 0.89, ["bumperTop"] = 0.66, ["tailLampBottom"] = 0.84, ["tailLampTop"] = 1, ["rearBumperTop"] = 0.68, ["shortDeck"] = true,
            ["rearRun"] = 0.24, ["rearBase"] = 0.82, ["screenBase"] = 0.46, ["screenRun"] = 0.52, ["tails"] = "tall", ["cladding"] = true,
            ["archSquare"] = 2.6, ["doorLean"] = 0.08, ["tumblehome"] = 0.23, ["flareFront"] = 0.022, ["flareRear"] = 0.022, ["sill"] = 0.11,
        }),
        new("offroader", "Off-roader", "Everyday", null, null, new()
        {
            ["length"] = 4.15, ["width"] = 1.76, ["height"] = 1.86, ["wheelbase"] = 2.45, ["clearance"] = 0.34, ["wheelRadius"] = 0.38,
            ["tyreWidth"] = 0.235, ["frontOverhang"] = 0.72, ["noseY"] = 1.08, ["cowlY"] = 1.17, ["beltRearY"] = 1.18, ["tailY"] = 1.17, ["hoodArc"] = 0.3,
            ["charY"] = 0.98, ["lampBottom"] = 0.8, ["lampTop"] = 0.98, ["bumperTop"] = 0.68, ["tailLampBottom"] = 0.82, ["tailLampTop"] = 1.02,
            ["rearBumperTop"] = 0.66, ["shortDeck"] = true, ["rearRun"] = 0.06, ["rearBase"] = 0.8, ["screenBase"] = 0.42, ["screenRun"] = 0.24,
            ["tails"] = "tall", ["noseBow"] = 0.03, ["tailBow"] = 0.02, ["noseCorner"] = 0.09, ["tailCorner"] = 0.09, ["noseLean"] = 0.01,
            ["noseRound"] = 0.005, ["tailLean"] = 0.015, ["frontTaper"] = 0.03, ["rearTaper"] = 0.02, ["tumblehome"] = 0.15, ["archSquare"] = 3.2,
            ["archGap"] = 0.075, ["cladding"] = true, ["roofDropF"] = 0.02, ["roofDropR"] = 0.02, ["roofPeak"] = 0.5, ["screenBow"] = 0.05,
            ["rearBow"] = 0.03, ["doorLean"] = 0.03, ["flareFront"] = 0.04, ["flareRear"] = 0.04, ["sill"] = 0.1, ["scallop"] = 0.006,
        }),
        new("pickup", "Pickup", "Everyday", null, null, new()
        {
            ["doors"] = 2, ["length"] = 5, ["width"] = 1.8, ["height"] = 1.68, ["wheelbase"] = 3, ["clearance"] = 0.28, ["wheelRadius"] = 0.36,
            ["tyreWidth"] = 0.23, ["frontOverhang"] = 0.82, ["noseY"] = 0.97, ["cowlY"] = 1.1, ["beltRearY"] = 1.12, ["tailY"] = 1.12, ["charY"] = 0.92,
            ["charRise"] = 0, ["lampBottom"] = 0.75, ["lampTop"] = 0.9, ["bumperTop"] = 0.64, ["tailLampBottom"] = 0.74, ["tailLampTop"] = 0.98,
            ["rearBumperTop"] = 0.6, ["screenBase"] = 0.52, ["screenRun"] = 0.48, ["cab"] = 1.36, ["rearRun"] = 0.12, ["tails"] = "tall",
            ["tailLean"] = 0.01, ["tailRound"] = 0, ["tailBow"] = 0.02, ["tailCorner"] = 0.09, ["rearTaper"] = 0.02, ["tumblehome"] = 0.21,
            ["archSquare"] = 2.6, ["roofDropF"] = 0.04, ["roofDropR"] = 0.04, ["roofTaper"] = 0.03, ["rearBow"] = 0.05, ["flareFront"] = 0.02,
            ["flareRear"] = 0.02, ["bed"] = 0.42,
        }),
        new("van", "Panel van", "Everyday", null, null, new()
        {
            ["length"] = 4.9, ["width"] = 1.9, ["height"] = 2.1, ["wheelbase"] = 2.95, ["clearance"] = 0.24, ["wheelRadius"] = 0.335, ["tyreWidth"] = 0.21,
            ["frontOverhang"] = 0.86, ["noseY"] = 0.98, ["cowlY"] = 1.2, ["beltRearY"] = 1.2, ["tailY"] = 1.2, ["charY"] = 0.88, ["charRise"] = 0,
            ["lampBottom"] = 0.72, ["lampTop"] = 0.88, ["bumperTop"] = 0.56, ["tailLampBottom"] = 0.8, ["tailLampTop"] = 1.1, ["rearBumperTop"] = 0.5,
            ["screenBase"] = -0.03, ["screenRun"] = 0.55, ["shortDeck"] = true, ["rearRun"] = 0.05, ["rearBase"] = 1.02, ["pillarB"] = -0.02,
            ["doorLean"] = 0, ["tails"] = "tall", ["tailLean"] = 0.01, ["tailRound"] = 0, ["tailBow"] = 0.02, ["tailCorner"] = 0.1, ["rearTaper"] = 0.03,
            ["rearBow"] = 0.03, ["tumblehome"] = 0.1, ["beltLedge"] = 0.004, ["shoulderIn"] = 0.02, ["shoulderH"] = 0.03, ["glassBow"] = 0.004,
            ["roofPeak"] = 0.55, ["roofDropF"] = 0.09, ["roofDropR"] = 0.02, ["roofTaper"] = 0.03, ["railRound"] = 0.09, ["panelVan"] = true,
            ["hoodCrown"] = 0.04, ["screenBow"] = 0.2, ["scallop"] = 0.01,
        }),
        // The big body-on-frame sedan: long flat hood, low cabin set forward, a tail that goes on for ever.
        new("fullsize", "Full-size", "Everyday", null, null, new()
        {
            ["length"] = 5.28, ["width"] = 2.04, ["height"] = 1.5, ["wheelbase"] = 2.98, ["frontOverhang"] = 0.86, ["clearance"] = 0.24,
            ["wheelRadius"] = 0.362, ["tyreWidth"] = 0.23, ["pillarB"] = -0.14, ["doorLean"] = 0.14, ["noseY"] = 0.92, ["cowlY"] = 1.04,
            ["beltRearY"] = 1.06, ["tailY"] = 1, ["hoodArc"] = 0.2, ["screenBase"] = 0.92, ["screenRun"] = 0.55, ["rearBase"] = 0.42, ["rearRun"] = 0.72,
            ["roofPeak"] = 0.45, ["charY"] = 0.85, ["charRise"] = 0, ["lampBottom"] = 0.67, ["lampTop"] = 0.82, ["bumperTop"] = 0.6,
            ["tailLampBottom"] = 0.7, ["tailLampTop"] = 0.82, ["rearBumperTop"] = 0.62, ["lampInner"] = 0.62, ["tailLampInner"] = 0.42, ["noseLean"] = 0.02,
            ["noseBow"] = 0.07, ["noseCorner"] = 0.17, ["tailCorner"] = 0.16, ["frontTaper"] = 0.05, ["rearTaper"] = 0.06, ["sillTuck"] = 0.07,
            ["tumblehome"] = 0.25, ["endLift"] = 0.09, ["archGap"] = 0.03, ["hoodPeak"] = 0.012, ["hoodCrown"] = 0.022,
        }),
    ];
}
