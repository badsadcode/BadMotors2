namespace BadMotors.Core;

/// <summary>A setting with a fixed list of answers.</summary>
public sealed record CarOption(string Group, string Key, string Label, (string Id, string Label)[] Answers)
{
    /// <summary>What the first version didn't have.</summary>
    public bool IsNew { get; init; }

    public static readonly CarOption[] All =
    [
        new("Front", "lamps", "Headlamps", [("rect", "Rectangular"), ("round", "Single round"), ("pods", "On pods"), ("hooded", "Hooded"), ("twin", "Twin round"), ("popup", "Pop-up"), ("swept", "Projector"), ("slim", "Slim LED"), ("quads", "Row of squares"), ("claws", "Claws")]),
        new("Front", "grille", "Grille", [("bars", "Bars"), ("mesh", "Fine bars"), ("big", "Large"), ("slots", "Upright slots"), ("split", "Split in two"), ("slats", "Painted slats"), ("none", "None"), ("band", "Full-width band"), ("horseshoe", "Horseshoe"), ("nostrils", "Nostrils"), ("temple", "Temple"), ("crate", "Egg crate"), ("gate", "Three thick bars")]),
        new("Front", "bumper", "Bumpers", [("bars", "Twin bars"), ("none", "None"), ("blade", "Chrome blade"), ("plastic", "Plastic"), ("body", "Body colour"), ("steel", "Steel beam")]),
        new("Front", "mouth", "Lower intakes", [("slot", "Slot"), ("corners", "Corner intakes"), ("none", "None")]),
        new("Front", "hood", "Hood", [("none", "Smooth"), ("spine", "Centre spine"), ("raised", "Raised centre"), ("ribs", "Twin ribs"), ("pressed", "Pressed panels"), ("dome", "Power dome"), ("creases", "Sharp creases"), ("vents", "Heat vents"), ("hinged", "Centre-hinged"), ("proud", "Above the wings")]),
        new("Front", "cowl", "Grille below the screen", [("none", "None"), ("slots", "Slots"), ("black", "Black strip")]),
        new("Front", "scoop", "Hood scoop", [("none", "None"), ("small", "Small"), ("big", "Big")]),
        new("Front", "front", "Cab front", [("none", "Plain"), ("ribs", "Pressed ribs"), ("panel", "Black panel"), ("tall", "Tall grille"), ("guard", "Bar guard")]),
        new("Front", "visor", "Sun visor", [("none", "None"), ("visor", "Sun visor")]),
        new("Front", "bull", "Bull bar", [("none", "None"), ("bar", "Bull bar")]),
        new("Cabin", "top", "Roof", [("hard", "Hard"), ("canvas", "Canvas or vinyl"), ("open", "Open"), ("targa", "Targa")]),
        new("Cabin", "cover", "Behind the seats", [("none", "Nothing"), ("lid", "Painted lid"), ("cloth", "Folded roof"), ("humps", "Two humps")]),
        new("Cabin", "doorFit", "Doors", [("fit", "Wide enough for people"), ("drawn", "As first drawn")]) { IsNew = true },
        new("Cabin", "leather", "Seats", [("none", "Dark cloth"), ("tan", "Tan leather"), ("red", "Red leather"), ("cream", "Cream leather"), ("blue", "Blue leather")]),
        new("Cabin", "mirror", "Mirrors", [("round", "Round"), ("box", "Box"), ("pod", "Pod"), ("none", "None")]),
        new("Cabin", "rack", "Roof rack", [("none", "None"), ("rails", "Rails"), ("basket", "Basket")]),
        new("Cabin", "topper", "On the roof", [("none", "None"), ("speaker", "Loudspeaker"), ("beacons", "Amber beacons"), ("deflector", "Wind deflector"), ("harpoon", "Harpoon gun"), ("loot", "Everything we own")]),
        new("Cabin", "poptop", "Camper roof", [("none", "Plain"), ("pop", "Pop-up roof"), ("high", "High roof")]),
        new("Cabin", "awning", "Awning", [("none", "None"), ("rolled", "Rolled up"), ("out", "Out")]),
        new("Sides", "trim", "Trim", [("Chrome", "Chrome"), ("Trim", "Black")]),
        new("Sides", "spear", "Side spear", [("none", "None"), ("spear", "Chrome spear")]),
        new("Sides", "skirts", "Rear wheels", [("none", "None"), ("covers", "Covered")]),
        new("Sides", "steps", "Side steps", [("none", "None"), ("boards", "Side steps")]),
        new("Rear", "wing", "Spoiler", [("none", "None"), ("lip", "Lip"), ("wing", "Wing")]),
        new("Rear", "spare", "Spare wheel", [("none", "None"), ("tail", "On the tail"), ("fender", "In the fenders")]),
        new("Rear", "tow", "Behind it", [("none", "Nothing"), ("ball", "Tow ball only"), ("trailer", "Small trailer"), ("caravan", "Caravan"), ("boat", "Boat"), ("hauler", "Car trailer")]),
        new("Truck", "load", "Body", [("planks", "Drop sides"), ("express", "Steel box"), ("canvas", "Canvas"), ("flat", "Flat deck"), ("box", "Box"), ("tank", "Tank"), ("dump", "Tipper"), ("mixer", "Concrete mixer"), ("crane", "Crane"), ("press", "Refuse press"), ("ladder", "Fire ladder"), ("rockets", "Rocket launcher"), ("home", "Motorhome"), ("fifth", "Truck tractor"), ("slide", "Sliding car bed")]),
        new("Truck", "trailer", "Trailer", [("none", "None"), ("box", "Box"), ("curtain", "Curtain sides"), ("flat", "Flatbed"), ("tank", "Tank"), ("dump", "Tipper"), ("low", "Low loader"), ("cars", "Car carrier")]),
        new("Truck", "cargo", "Cargo", [("none", "Empty"), ("gravel", "Gravel"), ("sand", "Sand"), ("coal", "Coal"), ("logs", "Logs"), ("crates", "Crates"), ("barrels", "Barrels"), ("hay", "Hay"), ("container", "Container")]),
        new("Truck", "aboard", "Car on the bed", [("none", "Empty"), ("hatchback", "Hatchback"), ("maluch", "Maluch"), ("bryza", "Roadster"), ("muscle", "Muscle car")]),
        new("Truck", "fuel", "Fuel tanks", [("none", "None"), ("box", "One, square"), ("round", "One, round"), ("twin", "Two, round")]),
        new("Truck", "stack", "Exhaust", [("none", "Under the tail"), ("one", "One stack"), ("twin", "Two stacks")]),
        new("Truck", "gear", "Behind the cab", [("none", "Nothing"), ("spare", "Spare wheel"), ("cans", "Jerrycans"), ("both", "Wheel and can")]),
        new("Truck", "locker", "Lockers", [("none", "None"), ("one", "One side"), ("both", "Both sides")]),
        new("Rear", "camper", "On the bed", [("none", "Nothing"), ("canopy", "Canopy"), ("cabin", "Camper")]),
        new("Rail", "current", "Current collector", [("none", "None"), ("pantograph", "Pantograph"), ("pole", "Trolley pole")]),
        new("Rail", "under", "Under the floor", [("none", "Plain"), ("boxes", "Equipment boxes"), ("tanks", "Tanks and boxes")]),
        new("River", "push", "In front of it", [("none", "Nothing"), ("barge", "A barge")]),
        new("River", "freight", "In the hold", [("none", "Empty"), ("coal", "Coal"), ("sand", "Sand"), ("gravel", "Gravel"), ("covered", "Under covers")]),
        new("Wheels", "rim", "Rims", [("artillery", "Wooden spokes"), ("wire", "Wire spokes"), ("hubcap", "Hubcap"), ("steel", "Steel"), ("cover", "Plastic cover"), ("five", "Five spoke"), ("ten", "Ten spoke"), ("blade", "Bladed"), ("offroad", "Off-road"), ("painted", "Body colour"), ("ringed", "Black, bright ring")]),
        new("Wheels", "tyres", "Tyres", [("road", "Road"), ("white", "White walls"), ("mud", "Mud blocks"), ("tractor", "Tractor bars")]),
        new("Paint", "livery", "Markings", [("auto", "From the job"), ("plain", "None"), ("company", "Company name"), ("stripes", "Flank stripes"), ("racing", "Race number"), ("number", "Fleet number"), ("checks", "Checker band"), ("blocks", "High-visibility")]),
        new("Paint", "duo", "Second colour", [("none", "None"), ("belt", "Upper half"), ("cove", "Flanks"), ("doors", "Doors and roof"), ("wood", "Wood sides"), ("cap", "Back half of the roof"), ("wings", "Fenders or sills"), ("flash", "Rear flash")]),
        new("Paint", "stripes", "Stripes", [("none", "None"), ("twin", "Twin")]),
        new("Sci-fi", "arms", "Weapons", [("none", "None"), ("guns", "Guns"), ("rockets", "Rockets"), ("both", "Guns and rockets")]) { IsNew = true },
        new("Sci-fi", "payload", "On board", [("none", "Empty"), ("crates", "Crates"), ("tanks", "Tanks"), ("containers", "Containers"), ("ore", "Ore")]) { IsNew = true },
        new("Sci-fi", "thrusters", "Engines", [("two", "Two"), ("four", "Four"), ("six", "Six")]) { IsNew = true },
        new("Sci-fi", "wingShape", "Wings", [("swept", "Swept back"), ("forward", "Swept forward"), ("cross", "Crossed")]) { IsNew = true },
        new("Sci-fi", "tailShape", "Tail", [("twin", "Two fins"), ("single", "One tall fin"), ("none", "None")]) { IsNew = true },
        new("Sci-fi", "fittings", "Fittings", [("full", "Detailed"), ("plain", "Plain")]) { IsNew = true },
        new("Wasteland", "shell", "Shell", [("complete", "Complete"), ("stripped", "Stripped out")]),
        new("Wasteland", "armour", "Armour", [("none", "None"), ("plates", "Welded plates"), ("cage", "Outer cage"), ("full", "Plates and cage")]),
        new("Wasteland", "ram", "Ram", [("none", "None"), ("plain", "Plough"), ("spiked", "Spiked plough")]),
        new("Wasteland", "spikes", "Spikes", [("none", "None"), ("spikes", "Everywhere")]),
        new("Wasteland", "blower", "Blower", [("none", "None"), ("blower", "Through the hood")]),
        new("Wasteland", "pipes", "Exhaust pipes", [("none", "Under the tail"), ("side", "Side pipes")]),
        new("Wasteland", "aerials", "Aerials", [("none", "None"), ("whips", "Whips with rags")]),
    ];

    public static readonly IReadOnlyDictionary<string, CarOption> ByKey = All.ToDictionary(o => o.Key);
}
