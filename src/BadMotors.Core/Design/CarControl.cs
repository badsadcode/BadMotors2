namespace BadMotors.Core;

/// <summary>
/// A slider: a number of the design that a recipe may set. The order matters, because the seed varies the numbers in this order.
/// </summary>
/// <param name="Group">The part of the car it belongs to, as the app shows it.</param>
/// <param name="Main">False for fine tuning.</param>
public sealed record CarControl(string Group, string Key, string Label, double Min, double Max, double Step, bool Main)
{
    /// <summary>The seed and "Surprise me" leave these alone.</summary>
    public bool Fixed => Key is "condition" or "dirt" or "lift" or "oversize" or "fin" or "round";

    /// <summary>What the first version didn't have. The seed leaves these alone too, so that it still gives the same car as before.</summary>
    public bool IsNew { get; init; }

    /// <summary>What the slider may do on this type: the usual range, stretched where the type itself lies outside it.</summary>
    public (double Min, double Max) RangeOn(CarType type)
    {
        if (type.Bones.GetValueOrDefault(Key) is not { } bone || Key == "windows" || Group == "Proportions") return (Min, Max);
        double usual = Convert.ToDouble(bone);
        if (type.Shape is not null) return (Maths.Fixed(usual * (type.OnRails && Key == "height" ? 0.93 : 0.8), 3), Maths.Fixed(usual * 1.25, 3));
        return (Math.Min(Min, usual), usual > Max ? Math.Max(Max, Maths.Fixed(usual * 1.1, 2)) : Max);
    }

    public static readonly CarControl[] All =
    [
        new("Paint", "condition", "Condition", 0, 100, 1, true),
        new("Paint", "dirt", "Dirt", 0, 100, 1, true),
        new("Overall", "windows", "Window bays", 2, 14, 1, true),
        new("Overall", "length", "Length", 2.9, 7.5, 0.01, true),
        new("Overall", "width", "Width", 1.35, 2.5, 0.01, true),
        new("Overall", "height", "Height", 1.1, 3, 0.01, true),
        new("Overall", "wheelbase", "Wheelbase", 1.8, 5.2, 0.01, true),
        new("Overall", "frontOverhang", "Front overhang", 0.55, 1.15, 0.01, false),
        new("Overall", "clearance", "Ground clearance", 0.1, 0.7, 0.005, true),
        new("Front", "noseY", "Nose height", 0.55, 1.75, 0.005, true),
        new("Front", "cowlY", "Base of screen", 0.75, 1.8, 0.005, false),
        new("Front", "noseLean", "Nose lean", -0.1, 0.25, 0.005, true),
        new("Front", "noseRound", "Nose rounding", 0, 0.15, 0.005, true),
        new("Front", "noseBow", "Nose bow (from above)", 0, 0.25, 0.005, false),
        new("Front", "noseCorner", "Nose corner radius", 0.06, 0.4, 0.005, false),
        new("Front", "hoodArc", "Hood arc", 0, 0.45, 0.01, true),
        new("Front", "hoodCrown", "Hood crown", 0, 0.08, 0.002, false),
        new("Front", "hoodPeak", "Fender peaks", 0, 0.04, 0.001, false),
        new("Front", "hoodDome", "Power bulge", 0, 0.06, 0.001, false),
        new("Cabin", "screenBase", "Windscreen position", -0.9, 1, 0.01, true),
        new("Cabin", "screenRun", "Windscreen rake", 0.05, 1.1, 0.01, true),
        new("Cabin", "rearBase", "Rear pillar position", -0.4, 1.3, 0.01, false),
        new("Cabin", "rearRun", "Rear screen rake", 0, 1.35, 0.01, true),
        new("Cabin", "pillarB", "Middle pillar", -0.9, 0.6, 0.01, false),
        new("Cabin", "roofPeak", "Roof high point", 0.2, 0.8, 0.01, false),
        new("Cabin", "roofDropR", "Roof fall at rear", 0, 0.25, 0.005, false),
        new("Cabin", "tumblehome", "Glass lean-in", 0.08, 0.42, 0.005, false),
        new("Cabin", "pillarW", "Pillar thickness", 0.02, 0.1, 0.002, false),
        new("Cabin", "frontDoor", "Front door width", 0.72, 2.2, 0.01, true) { IsNew = true },
        new("Cabin", "rearDoor", "Rear door width", 0.5, 1.5, 0.01, true) { IsNew = true },
        new("Cabin", "cab", "Cab length", 1.15, 2.6, 0.01, true),
        new("Rear", "tailY", "Tail height", 0.7, 1.75, 0.005, true),
        new("Rear", "beltRearY", "Rear window line", 0.75, 1.75, 0.005, true),
        new("Rear", "tailLean", "Tail lean", -0.05, 0.25, 0.005, true),
        new("Rear", "tailCorner", "Tail corner radius", 0.06, 0.4, 0.005, true),
        new("Sides", "charY", "Character line height", 0.6, 1.5, 0.005, true),
        new("Sides", "charRise", "Character line rise", -0.1, 0.12, 0.005, true),
        new("Sides", "scallop", "Flank hollow", 0, 0.05, 0.001, true),
        new("Sides", "shoulderIn", "Shoulder width", 0.01, 0.13, 0.002, true),
        new("Sides", "shoulderH", "Shoulder softness", 0.02, 0.14, 0.002, false),
        new("Sides", "frontTaper", "Front taper", 0, 0.2, 0.005, false),
        new("Sides", "rearTaper", "Rear taper", 0, 0.2, 0.005, false),
        new("Sides", "sillTuck", "Sill tuck", 0, 0.14, 0.002, false),
        new("Wheels", "wheelRadius", "Wheel radius", 0.22, 0.58, 0.005, true),
        new("Wheels", "tyreWidth", "Tyre width", 0.13, 0.36, 0.005, true),
        new("Wheels", "archGap", "Arch gap", 0.02, 0.16, 0.005, false),
        new("Wheels", "archSquare", "Arch squareness", 1.9, 4.5, 0.05, false),
        new("Wheels", "flareFront", "Front flare", 0, 0.09, 0.002, false),
        new("Wheels", "flareRear", "Rear flare", 0, 0.09, 0.002, false),
        new("Wheels", "wheelInset", "Wheel inset", -0.2, 0.1, 0.005, false),
        new("Front", "lampBottom", "Lamp bottom", 0.4, 1.3, 0.005, false),
        new("Front", "lampTop", "Lamp top", 0.5, 1.45, 0.005, false),
        new("Front", "lampInner", "Lamp inner edge", 0.3, 0.8, 0.01, false),
        new("Front", "bumperTop", "Bumper height", 0.34, 0.95, 0.005, false),
        new("Rear", "tailLampBottom", "Tail lamp bottom", 0.45, 1.2, 0.005, false),
        new("Rear", "tailLampTop", "Tail lamp top", 0.6, 1.4, 0.005, false),
        new("Rear", "tailLampInner", "Tail lamp inner edge", 0.3, 0.85, 0.01, false),
        new("Wheels", "lift", "Suspension lift", 0, 0.9, 0.01, true),
        new("Wheels", "oversize", "Oversize tyres (×)", 1, 2, 0.01, true),
        new("Wheels", "shoe", "Track width", 0.3, 1, 0.01, true),
        new("Arm", "arm", "Arm length", 1.5, 4, 0.01, true),
        new("Arm", "bucket", "Bucket width", 0.4, 3.3, 0.01, true),
        new("Arm", "blade", "Blade width", 2, 5, 0.01, true),
        new("Arm", "mast", "Mast height", 1.5, 3, 0.01, true),
        new("Wings", "chord", "Wing chord", 0.8, 3, 0.01, true),
        new("Wings", "body", "Cabin width", 0.8, 2, 0.01, true),
        new("Wings", "rotor", "Rotor diameter", 6, 20, 0.05, true),
        new("Rear", "fin", "Tail fins", 0, 0.36, 0.005, true),
        new("Overall", "draught", "Depth below the water", 0.3, 4, 0.01, true),
        new("Proportions", "nose", "Nose or bow length", 0.6, 1.6, 0.01, true) { IsNew = true },
        new("Proportions", "tail", "Tail or stern length", 0.6, 1.6, 0.01, true) { IsNew = true },
        new("Proportions", "upper", "Height of the upper part", 0.75, 1.35, 0.01, true) { IsNew = true },
        new("Proportions", "turret", "Turret size", 0.75, 1.3, 0.01, true) { IsNew = true },
        new("Proportions", "gun", "Gun length", 0.5, 1.5, 0.01, true) { IsNew = true },
        new("Proportions", "fins", "Tail surfaces", 0.7, 1.4, 0.01, true) { IsNew = true },
        new("Proportions", "engines", "Engine size", 0.75, 1.3, 0.01, true) { IsNew = true },
        new("Proportions", "hull", "Hull width", 0.75, 1.3, 0.01, true) { IsNew = true },
        new("Proportions", "chimney", "Chimney height", 0.5, 1.6, 0.01, true) { IsNew = true },
        new("Proportions", "dish", "Dish size", 0.5, 1.8, 0.01, true) { IsNew = true },
        new("Sides", "round", "Roundness", 0, 1.2, 0.02, true),
    ];

    public static readonly IReadOnlyDictionary<string, CarControl> ByKey = All.ToDictionary(c => c.Key);
}
