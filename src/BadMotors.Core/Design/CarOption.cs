namespace BadMotors.Core;

/// <summary>A setting with a fixed list of answers. Only answers that can be built are listed; the rest of the old list comes with later stages.</summary>
public sealed record CarOption(string Group, string Key, string Label, (string Id, string Label)[] Answers)
{
    public static readonly CarOption[] All =
    [
        new("Front", "lamps", "Headlamps", [("rect", "Rectangular"), ("round", "Single round"), ("twin", "Twin round"), ("popup", "Pop-up"), ("swept", "Projector"), ("slim", "Slim LED")]),
        new("Front", "grille", "Grille", [("bars", "Bars"), ("mesh", "Fine bars"), ("big", "Large"), ("slots", "Upright slots"), ("split", "Split in two"), ("none", "None"), ("band", "Full-width band")]),
        new("Front", "bumper", "Bumpers", [("bars", "Twin bars"), ("none", "None"), ("blade", "Chrome blade"), ("plastic", "Plastic"), ("body", "Body colour"), ("steel", "Steel beam")]),
        new("Front", "mouth", "Lower intakes", [("slot", "Slot"), ("none", "None")]),
        new("Front", "hood", "Hood", [("none", "Smooth"), ("spine", "Centre spine"), ("raised", "Raised centre"), ("ribs", "Twin ribs"), ("pressed", "Pressed panels"), ("dome", "Power dome"), ("creases", "Sharp creases"), ("vents", "Heat vents"), ("hinged", "Centre-hinged"), ("proud", "Above the wings")]),
        new("Front", "cowl", "Grille below the screen", [("none", "None"), ("slots", "Slots"), ("black", "Black strip")]),
        new("Front", "scoop", "Hood scoop", [("none", "None"), ("small", "Small"), ("big", "Big")]),
        new("Cabin", "top", "Roof", [("hard", "Hard"), ("canvas", "Canvas or vinyl")]),
        new("Cabin", "leather", "Seats", [("none", "Dark cloth"), ("tan", "Tan leather"), ("red", "Red leather"), ("cream", "Cream leather"), ("blue", "Blue leather")]),
        new("Cabin", "mirror", "Mirrors", [("round", "Round"), ("box", "Box"), ("pod", "Pod"), ("none", "None")]),
        new("Sides", "trim", "Trim", [("Chrome", "Chrome"), ("Trim", "Black")]),
        new("Rear", "wing", "Spoiler", [("none", "None"), ("lip", "Lip"), ("wing", "Wing")]),
        new("Rear", "spare", "Spare wheel", [("none", "None"), ("tail", "On the tail")]),
        new("Wheels", "rim", "Rims", [("hubcap", "Hubcap"), ("steel", "Steel"), ("cover", "Plastic cover"), ("five", "Five spoke"), ("ten", "Ten spoke"), ("blade", "Bladed"), ("offroad", "Off-road"), ("painted", "Body colour"), ("ringed", "Black, bright ring")]),
        new("Wheels", "tyres", "Tyres", [("road", "Road"), ("white", "White walls")]),
        new("Paint", "duo", "Second colour", [("none", "None"), ("belt", "Upper half"), ("cove", "Flanks"), ("doors", "Doors and roof"), ("wood", "Wood sides"), ("cap", "Back half of the roof"), ("wings", "Fenders or sills")]),
        new("Paint", "stripes", "Stripes", [("none", "None"), ("twin", "Twin")]),
    ];

    public static readonly IReadOnlyDictionary<string, CarOption> ByKey = All.ToDictionary(o => o.Key);
}
