namespace BadMotors.Core;

public sealed partial record CarType
{
    /// <summary>What all cars of the 1920s and 1930s share.</summary>
    private static Dictionary<string, object> Twenties => new()
    {
        ["wings"] = "round", ["fender"] = "blade", ["duo"] = "wings", ["tails"] = "stalk", ["lamps"] = "pods", ["lampInner"] = 0.9, ["grille"] = "slots",
        ["grilleBars"] = 15, ["radiator"] = true, ["hood"] = "hinged", ["cowl"] = "none", ["bumper"] = "bars", ["rim"] = "artillery", ["trim"] = "Chrome",
        ["mirror"] = "none", ["handle"] = "chrome", ["wheelInset"] = 0, ["archSquare"] = 2, ["flareFront"] = 0, ["flareRear"] = 0, ["charSharp"] = false,
        ["rubStrip"] = false, ["cladding"] = false, ["hoodPeak"] = 0, ["exhaust"] = 1,
    };

    private static Dictionary<string, object> Thirties => With(Twenties, new()
    {
        ["fender"] = "full", ["lampInner"] = 0.72, ["radiator"] = false, ["bumper"] = "blade", ["rim"] = "wire", ["mirror"] = "round",
    });

    /// <summary>What the folded cars of the future share: flat plates, hard edges, thin lines of light.</summary>
    private static Dictionary<string, object> Folded => new()
    {
        ["facet"] = true, ["archLip"] = 0.02, ["charSharp"] = true, ["crease"] = 9, ["archSquare"] = 2.6, ["scallop"] = 0, ["hoodPeak"] = 0,
        ["hoodDome"] = 0, ["glassBow"] = 0, ["screenCurve"] = 0, ["flareFront"] = 0, ["flareRear"] = 0, ["noseDip"] = 0, ["tailDip"] = 0,
        ["shoulderH"] = 0.06, ["hood"] = "none", ["cowl"] = "none", ["lamps"] = "slim", ["lampWrap"] = 1, ["grille"] = "none", ["bumper"] = "body",
        ["trim"] = "Trim", ["rim"] = "blade", ["mirror"] = "pod", ["handle"] = "flush", ["rubStrip"] = false, ["cladding"] = false, ["exhaust"] = 0,
    };

    /// <summary>
    /// Characters: cars with a face of their own. Each borrows the bones of an everyday type and says what differs.
    /// They resemble a kind of car, never copy one: sizes come from the real world, lines and badges don't.
    /// The order decides which paint a car wears when nothing else does, so new ones go at the end.
    /// </summary>
    private static CarType[] Characters() =>
    [
        new("muscle", "Muscle car", "Fast", "coupe", "70s", new()
        {
            ["length"] = 4.88, ["width"] = 1.97, ["height"] = 1.32, ["wheelbase"] = 2.79, ["frontOverhang"] = 0.94, ["clearance"] = 0.17,
            ["wheelRadius"] = 0.342, ["tyreWidth"] = 0.27, ["screenBase"] = 0.78, ["screenRun"] = 0.6, ["rearBase"] = 0.2, ["rearRun"] = 0.95,
            ["pillarB"] = -0.5, ["noseY"] = 0.83, ["cowlY"] = 0.95, ["beltRearY"] = 1, ["tailY"] = 0.95, ["beltDip"] = 0.02, ["hoodArc"] = 0.24,
            ["charY"] = 0.76, ["lampBottom"] = 0.6, ["lampTop"] = 0.74, ["bumperTop"] = 0.52, ["tailLampBottom"] = 0.66, ["tailLampTop"] = 0.82,
            ["tailLampInner"] = 0.25, ["noseBow"] = 0.08, ["noseCorner"] = 0.15, ["tumblehome"] = 0.31, ["frontTaper"] = 0.05, ["rearTaper"] = 0.05,
            ["roofPeak"] = 0.35,
        })
        {
            Own = new()
            {
                ["hood"] = "dome", ["lamps"] = "twin", ["lampInner"] = 0.56, ["grille"] = "mesh", ["grilleBars"] = 5, ["rim"] = "five", ["scoop"] = "big",
                ["stripes"] = "twin", ["wing"] = "lip", ["rubStrip"] = false, ["flareRear"] = 0.03, ["flareFront"] = 0.015, ["hoodDome"] = 0.022,
                ["wheelInset"] = 0.005,
            },
            Paints = ["#c4461c", "#6d1fa0", "#d9a51a", "#1f5c33", "#1b1c1e", "#1f4f9c"],
        },
        new("gt", "Grand tourer", "Fast", "coupe", "60s", new()
        {
            ["length"] = 4.62, ["width"] = 1.86, ["height"] = 1.21, ["wheelbase"] = 2.5, ["frontOverhang"] = 0.88, ["clearance"] = 0.14,
            ["wheelRadius"] = 0.328, ["tyreWidth"] = 0.23, ["screenBase"] = 0.76, ["screenRun"] = 0.78, ["rearBase"] = 0.42, ["rearRun"] = 1.25,
            ["pillarB"] = -0.62, ["noseY"] = 0.72, ["cowlY"] = 0.86, ["beltRearY"] = 0.9, ["tailY"] = 0.8, ["wedge"] = 0.08, ["hoodArc"] = 0.34,
            ["charY"] = 0.7, ["lampBottom"] = 0.52, ["lampTop"] = 0.63, ["bumperTop"] = 0.45, ["tailLampBottom"] = 0.56, ["tailLampTop"] = 0.66,
            ["noseLean"] = 0.05, ["noseRound"] = 0.02, ["noseCorner"] = 0.22, ["noseBow"] = 0.16, ["tailCorner"] = 0.24, ["tailLean"] = 0.12,
            ["frontTaper"] = 0.1, ["tumblehome"] = 0.34, ["roofPeak"] = 0.3, ["roofDropR"] = 0.05,
        })
        {
            Own = new()
            {
                ["hood"] = "spine", ["archSquare"] = 2.15, ["lamps"] = "round", ["grille"] = "mesh", ["rim"] = "ten", ["rubStrip"] = false, ["seats"] = 2,
                ["hoodDome"] = 0.02,
            },
            Paints = ["#8c1016", "#1f2d4a", "#c8c9c6", "#23402f", "#d3b14a", "#2a2a2c"],
        },
        new("supercar", "Supercar", "Fast", "coupe", "80s", new()
        {
            ["length"] = 4.42, ["width"] = 1.98, ["height"] = 1.16, ["wheelbase"] = 2.55, ["frontOverhang"] = 1, ["clearance"] = 0.12,
            ["wheelRadius"] = 0.325, ["tyreWidth"] = 0.28, ["screenBase"] = 0.2, ["screenRun"] = 0.98, ["rearBase"] = -0.12, ["rearRun"] = 0.8,
            ["pillarB"] = -0.52, ["doorLean"] = 0.02, ["noseY"] = 0.6, ["cowlY"] = 0.84, ["beltRearY"] = 0.93, ["tailY"] = 0.9, ["wedge"] = 0.2,
            ["hoodArc"] = 0.3, ["charY"] = 0.73, ["lampBottom"] = 0.42, ["lampTop"] = 0.52, ["bumperTop"] = 0.36, ["tailLampBottom"] = 0.62,
            ["tailLampTop"] = 0.76, ["tailLampInner"] = 0.3, ["noseLean"] = 0.16, ["noseBow"] = 0.14, ["noseCorner"] = 0.2, ["tailCorner"] = 0.12,
            ["tailLean"] = 0.02, ["frontTaper"] = 0.12, ["rearTaper"] = 0.01, ["tumblehome"] = 0.36, ["roofPeak"] = 0.5, ["roofDropR"] = 0.03,
            ["sillTuck"] = 0.03, ["archSquare"] = 2.2,
        })
        {
            Own = new()
            {
                ["hood"] = "vents", ["archSquare"] = 2.15, ["lamps"] = "popup", ["grille"] = "none", ["rim"] = "five", ["bumper"] = "body",
                ["rubStrip"] = false, ["engineAt"] = "rear", ["seats"] = 2, ["intakes"] = true, ["louvres"] = true, ["wing"] = "wing", ["trim"] = "Trim",
                ["handle"] = "black", ["flareRear"] = 0.035, ["clearance"] = 0.12, ["exhaust"] = 2,
            },
            Paints = ["#b3121a", "#e3b510", "#e9e9e6", "#17181a", "#1d3f8f", "#c65a12"],
        },
        new("hypercar", "Hypercar", "Fast", "coupe", "2000s", new()
        {
            ["length"] = 4.46, ["width"] = 1.98, ["height"] = 1.18, ["wheelbase"] = 2.71, ["frontOverhang"] = 0.9, ["clearance"] = 0.12,
            ["wheelRadius"] = 0.345, ["tyreWidth"] = 0.29, ["screenBase"] = 0.3, ["screenRun"] = 0.85, ["rearBase"] = -0.1, ["rearRun"] = 0.86,
            ["pillarB"] = -0.45, ["doorLean"] = 0.02, ["noseY"] = 0.72, ["cowlY"] = 0.88, ["beltRearY"] = 0.96, ["tailY"] = 0.86, ["wedge"] = 0.14,
            ["hoodArc"] = 0.38, ["charY"] = 0.78, ["lampBottom"] = 0.5, ["lampTop"] = 0.62, ["bumperTop"] = 0.42, ["tailLampBottom"] = 0.6,
            ["tailLampTop"] = 0.72, ["tailLampInner"] = 0.45, ["noseLean"] = 0.06, ["noseRound"] = 0.02, ["noseBow"] = 0.17, ["noseCorner"] = 0.2,
            ["tailCorner"] = 0.3, ["tailLean"] = 0.1, ["tailRound"] = 0.06, ["frontTaper"] = 0.1, ["rearTaper"] = 0.06, ["tumblehome"] = 0.36,
            ["roofPeak"] = 0.4, ["roofDropR"] = 0.06, ["shoulderIn"] = 0.09, ["shoulderH"] = 0.09,
        })
        {
            Own = new()
            {
                ["hood"] = "vents", ["archSquare"] = 2.15, ["lamps"] = "claws", ["lampInner"] = 0.62, ["grille"] = "none", ["mouth"] = "corners",
                ["rim"] = "ten", ["bumper"] = "body", ["engineAt"] = "rear", ["seats"] = 2, ["intakes"] = true, ["duo"] = "cove", ["paint2"] = "#9fb4cf",
                ["wing"] = "lip", ["trim"] = "Trim", ["flareRear"] = 0.045, ["flareFront"] = 0.03, ["rubStrip"] = false, ["exhaust"] = 2,
            },
            Paints = ["#1a2f6b", "#1b1c1e", "#7d1018", "#b9bcbf", "#0f4f5a", "#3b3d40"],
        },
        new("squad", "Retired squad car", "American 70s", "fullsize", "70s", new()
        {
            ["length"] = 5.6, ["width"] = 2.03, ["height"] = 1.44, ["wheelbase"] = 3.1, ["frontOverhang"] = 0.93, ["clearance"] = 0.23,
            ["wheelRadius"] = 0.355, ["noseY"] = 0.9, ["cowlY"] = 1, ["beltRearY"] = 1.02, ["tailY"] = 0.96, ["screenBase"] = 0.95, ["rearBase"] = 0.5,
            ["rearRun"] = 0.62, ["charY"] = 0.82, ["lampBottom"] = 0.66, ["lampTop"] = 0.81, ["bumperTop"] = 0.58, ["lampInner"] = 0.63,
            ["noseCorner"] = 0.13, ["tailCorner"] = 0.12, ["noseBow"] = 0.05, ["noseLean"] = 0, ["noseRound"] = 0.01,
        })
        {
            Own = new()
            {
                ["archSquare"] = 2.15, ["lamps"] = "twin", ["grille"] = "mesh", ["grilleBars"] = 6, ["bumper"] = "blade", ["rim"] = "steel",
                ["trim"] = "Chrome", ["duo"] = "doors", ["paint2"] = "#dcd8cb", ["topper"] = "none", ["rubStrip"] = false, ["tailLampInner"] = 0.42,
                ["exhaust"] = 2,
            },
            Paints = ["#141517", "#1b2925", "#23405c", "#3a2a20", "#4d4f45", "#141517"],
        },
        new("woody", "Wood-sided wagon", "American 70s", "estate", "70s", new()
        {
            ["length"] = 5.65, ["width"] = 2.02, ["height"] = 1.49, ["wheelbase"] = 3.1, ["frontOverhang"] = 0.92, ["clearance"] = 0.23,
            ["wheelRadius"] = 0.355, ["tyreWidth"] = 0.225, ["screenBase"] = 0.92, ["screenRun"] = 0.56, ["rearBase"] = 1.12, ["rearRun"] = 0.28,
            ["pillarB"] = -0.1, ["noseY"] = 0.92, ["cowlY"] = 1.02, ["beltRearY"] = 1.04, ["tailY"] = 1.02, ["charY"] = 0.87, ["lampBottom"] = 0.68,
            ["lampTop"] = 0.82, ["bumperTop"] = 0.6, ["rearBumperTop"] = 0.6, ["noseCorner"] = 0.14, ["noseBow"] = 0.05, ["noseLean"] = 0,
            ["noseRound"] = 0.01, ["frontTaper"] = 0.05, ["rearTaper"] = 0.05,
        })
        {
            Own = new()
            {
                ["archSquare"] = 2.15, ["lamps"] = "twin", ["lampInner"] = 0.62, ["grille"] = "mesh", ["grilleBars"] = 6, ["bumper"] = "blade",
                ["rim"] = "hubcap", ["trim"] = "Chrome", ["duo"] = "wood", ["rubStrip"] = false,
            },
            Paints = ["#5e6a35", "#c9a45a", "#6d3322", "#e4dcc8", "#2f5a6a", "#3a2a20"],
        },
        new("landyacht", "Land yacht", "American 70s", "coupe", "70s", new()
        {
            ["length"] = 5.75, ["width"] = 2.03, ["height"] = 1.37, ["wheelbase"] = 3.08, ["frontOverhang"] = 1, ["clearance"] = 0.21,
            ["wheelRadius"] = 0.36, ["tyreWidth"] = 0.225, ["screenBase"] = 1.1, ["screenRun"] = 0.5, ["rearBase"] = 0.36, ["rearRun"] = 0.4,
            ["pillarB"] = -0.38, ["noseY"] = 0.93, ["cowlY"] = 0.98, ["beltRearY"] = 1, ["tailY"] = 0.93, ["charY"] = 0.84, ["lampBottom"] = 0.68,
            ["lampTop"] = 0.82, ["bumperTop"] = 0.6, ["tailLampBottom"] = 0.62, ["tailLampTop"] = 0.84, ["tailLampInner"] = 0.8, ["rearBumperTop"] = 0.56,
            ["noseCorner"] = 0.1, ["tailCorner"] = 0.1, ["noseBow"] = 0.05, ["tailBow"] = 0.06, ["noseLean"] = 0, ["noseRound"] = 0, ["frontTaper"] = 0.03,
            ["rearTaper"] = 0.05, ["tumblehome"] = 0.24, ["endLift"] = 0.07, ["canvas"] = "#d9cdb2",
        })
        {
            Own = new()
            {
                ["hood"] = "raised", ["archSquare"] = 2.15, ["lamps"] = "twin", ["lampInner"] = 0.56, ["grille"] = "slots", ["grilleBars"] = 14,
                ["bumper"] = "blade", ["rim"] = "hubcap", ["trim"] = "Chrome", ["top"] = "canvas", ["rubStrip"] = false, ["exhaust"] = 2,
            },
            Paints = ["#6d1f22", "#d8cfb4", "#28402f", "#1c2430", "#c08a3a", "#141517"],
        },
        new("midsizer", "Mid-size four-door", "American 70s", "sedan", "70s", new()
        {
            ["length"] = 5, ["width"] = 1.88, ["height"] = 1.4, ["wheelbase"] = 2.82, ["frontOverhang"] = 0.88, ["clearance"] = 0.2, ["wheelRadius"] = 0.34,
            ["tyreWidth"] = 0.21, ["screenBase"] = 0.74, ["screenRun"] = 0.6, ["rearBase"] = 0.3, ["rearRun"] = 0.72, ["noseY"] = 0.86, ["cowlY"] = 0.96,
            ["beltRearY"] = 0.99, ["tailY"] = 0.93, ["charY"] = 0.78, ["lampBottom"] = 0.63, ["lampTop"] = 0.78, ["bumperTop"] = 0.55, ["noseCorner"] = 0.14,
            ["tailCorner"] = 0.14, ["tumblehome"] = 0.27, ["hoodArc"] = 0.2,
        })
        {
            Own = new()
            {
                ["archSquare"] = 2.15, ["lamps"] = "round", ["lampInner"] = 0.66, ["grille"] = "mesh", ["grilleBars"] = 6, ["bumper"] = "blade",
                ["rim"] = "hubcap", ["trim"] = "Chrome", ["rubStrip"] = false,
            },
            Paints = ["#c79a2e", "#2f5a6a", "#b5561f", "#5e6a35", "#d8cfb4", "#6d3322"],
        },
        new("maluch", "Maluch", "Eastern", "city", "70s", new()
        {
            ["length"] = 3.054, ["width"] = 1.42, ["height"] = 1.345, ["wheelbase"] = 1.84, ["frontOverhang"] = 0.62, ["clearance"] = 0.17,
            ["wheelRadius"] = 0.262, ["tyreWidth"] = 0.145, ["shortDeck"] = false, ["screenBase"] = 0.2, ["screenRun"] = 0.36, ["rearBase"] = 0.26,
            ["rearRun"] = 0.4, ["pillarB"] = -0.3, ["noseY"] = 0.74, ["cowlY"] = 0.87, ["beltRearY"] = 0.88, ["tailY"] = 0.83, ["hoodArc"] = 0.2,
            ["charY"] = 0.69, ["lampBottom"] = 0.52, ["lampTop"] = 0.66, ["bumperTop"] = 0.44, ["tailLampBottom"] = 0.55, ["tailLampTop"] = 0.68,
            ["tails"] = "wide", ["noseCorner"] = 0.17, ["tailCorner"] = 0.16, ["noseBow"] = 0.08, ["tumblehome"] = 0.2, ["roofDropR"] = 0.05,
            ["roofPeak"] = 0.4,
        })
        {
            Own = new()
            {
                ["hood"] = "ribs", ["drive"] = "rear", ["lamps"] = "rect", ["lampInner"] = 0.66, ["grille"] = "none", ["bumper"] = "blade",
                ["rim"] = "hubcap", ["engineAt"] = "rear", ["louvres"] = true, ["tailLampInner"] = 0.72, ["mirror"] = "box", ["archSquare"] = 2.1,
                ["trim"] = "Trim", ["rubStrip"] = false,
            },
            Paints = ["#c79a1e", "#b5371c", "#e6dfc9", "#2f6a4a", "#3f6f9c", "#7a2b22"],
        },
        new("kanciak", "Kanciak", "Eastern", "sedan", "70s", new()
        {
            ["length"] = 4.23, ["width"] = 1.66, ["height"] = 1.44, ["wheelbase"] = 2.51, ["frontOverhang"] = 0.76, ["clearance"] = 0.18,
            ["wheelRadius"] = 0.305, ["tyreWidth"] = 0.185, ["screenBase"] = 0.52, ["screenRun"] = 0.5, ["rearBase"] = 0.2, ["rearRun"] = 0.42,
            ["noseY"] = 0.84, ["cowlY"] = 0.93, ["beltRearY"] = 0.94, ["tailY"] = 0.92, ["charY"] = 0.72, ["lampBottom"] = 0.6, ["lampTop"] = 0.76,
            ["bumperTop"] = 0.5, ["tailLampBottom"] = 0.62, ["tailLampTop"] = 0.76, ["noseCorner"] = 0.13, ["tailCorner"] = 0.13, ["noseLean"] = 0.03,
            ["tumblehome"] = 0.2, ["frontTaper"] = 0.04, ["rearTaper"] = 0.04, ["roofDropF"] = 0.03, ["roofDropR"] = 0.03, ["shoulderIn"] = 0.03,
        })
        {
            Own = new()
            {
                ["hood"] = "ribs", ["lamps"] = "twin", ["lampInner"] = 0.55, ["grille"] = "bars", ["grilleBars"] = 7, ["bumper"] = "blade",
                ["rim"] = "steel", ["archSquare"] = 2.5, ["tailLampInner"] = 0.62, ["rubStrip"] = false, ["trim"] = "Chrome",
            },
            Paints = ["#e2d8bd", "#a33019", "#2f5b7c", "#c8a13a", "#4f6b46", "#d9dad6"],
        },
        new("poldek", "Poldek", "Eastern", "hatchback", "80s", new()
        {
            ["length"] = 4.27, ["width"] = 1.68, ["height"] = 1.42, ["wheelbase"] = 2.51, ["frontOverhang"] = 0.82, ["clearance"] = 0.17,
            ["wheelRadius"] = 0.31, ["tyreWidth"] = 0.185, ["screenBase"] = 0.56, ["screenRun"] = 0.62, ["rearBase"] = 0.6, ["rearRun"] = 0.95,
            ["noseY"] = 0.82, ["cowlY"] = 0.93, ["beltRearY"] = 0.97, ["tailY"] = 0.93, ["charY"] = 0.73, ["lampBottom"] = 0.58, ["lampTop"] = 0.74,
            ["bumperTop"] = 0.5, ["tailLampBottom"] = 0.66, ["tailLampTop"] = 0.82, ["tails"] = "wide", ["noseLean"] = 0.05, ["noseCorner"] = 0.13,
            ["tailCorner"] = 0.13, ["tumblehome"] = 0.22, ["roofDropR"] = 0.05,
        })
        {
            Own = new()
            {
                ["hood"] = "raised", ["lamps"] = "twin", ["lampInner"] = 0.5, ["grille"] = "bars", ["grilleBars"] = 5, ["bumper"] = "plastic",
                ["rim"] = "steel", ["tailLampInner"] = 0.55, ["rubStrip"] = true, ["trim"] = "Trim",
            },
            Paints = ["#8f1d1f", "#d8d2bd", "#23395a", "#c9ccce", "#4b5a3c", "#b98a2c"],
        },
        new("wolga", "Wołga", "Eastern", "sedan", "60s", new()
        {
            ["length"] = 4.76, ["width"] = 1.82, ["height"] = 1.5, ["wheelbase"] = 2.8, ["frontOverhang"] = 0.86, ["clearance"] = 0.21,
            ["wheelRadius"] = 0.345, ["tyreWidth"] = 0.19, ["screenBase"] = 0.6, ["screenRun"] = 0.52, ["rearBase"] = 0.26, ["rearRun"] = 0.5,
            ["noseY"] = 0.93, ["cowlY"] = 1, ["beltRearY"] = 1.01, ["tailY"] = 0.95, ["charY"] = 0.82, ["lampBottom"] = 0.66, ["lampTop"] = 0.84,
            ["bumperTop"] = 0.55, ["noseCorner"] = 0.16, ["tailCorner"] = 0.15, ["tumblehome"] = 0.23, ["roofPeak"] = 0.45,
        })
        {
            Own = new()
            {
                ["hood"] = "spine", ["archSquare"] = 2.15, ["lamps"] = "round", ["lampInner"] = 0.64, ["grille"] = "slots", ["grilleBars"] = 18,
                ["bumper"] = "blade", ["rim"] = "hubcap", ["trim"] = "Chrome", ["rubStrip"] = false,
            },
            Paints = ["#101113", "#d9d4c4", "#4d6a78", "#6b1a1c", "#53624a", "#101113"],
        },
        new("statelimo", "State limousine", "Eastern", "fullsize", "60s", new()
        {
            ["length"] = 6.3, ["width"] = 2.13, ["height"] = 1.56, ["wheelbase"] = 3.8, ["frontOverhang"] = 1, ["clearance"] = 0.2, ["wheelRadius"] = 0.375,
            ["tyreWidth"] = 0.25, ["screenBase"] = 0.86, ["screenRun"] = 0.6, ["rearBase"] = 0.36, ["rearRun"] = 0.52, ["pillarB"] = 0.32,
            ["doorLean"] = 0.5, ["noseY"] = 0.97, ["cowlY"] = 1.06, ["beltRearY"] = 1.07, ["tailY"] = 1, ["charY"] = 0.86, ["lampBottom"] = 0.7,
            ["lampTop"] = 0.86, ["bumperTop"] = 0.62, ["tailLampBottom"] = 0.72, ["tailLampTop"] = 0.84, ["endLift"] = 0.05, ["roofPeak"] = 0.5,
        })
        {
            Own = new()
            {
                ["hood"] = "spine", ["lamps"] = "twin", ["lampInner"] = 0.6, ["grille"] = "mesh", ["grilleBars"] = 9, ["bumper"] = "blade",
                ["rim"] = "hubcap", ["trim"] = "Chrome", ["sixLight"] = true, ["rubStrip"] = false, ["tailLampInner"] = 0.55,
            },
            Paints = ["#101113", "#17191c", "#1b2230", "#101113", "#2a1214", "#101113"],
        },
        new("nyska", "Nyska", "Work", "van", "70s", new()
        {
            ["length"] = 4.46, ["width"] = 1.82, ["height"] = 2, ["wheelbase"] = 2.7, ["frontOverhang"] = 0.82, ["clearance"] = 0.22,
            ["wheelRadius"] = 0.345, ["tyreWidth"] = 0.18, ["screenBase"] = -0.12, ["screenRun"] = 0.42, ["rearBase"] = 0.84, ["rearRun"] = 0.12,
            ["noseY"] = 1, ["cowlY"] = 1.13, ["beltRearY"] = 1.14, ["tailY"] = 1.12, ["charY"] = 0.92, ["lampBottom"] = 0.68, ["lampTop"] = 0.88,
            ["bumperTop"] = 0.52, ["tailLampBottom"] = 0.78, ["tailLampTop"] = 0.98, ["noseLean"] = 0.04, ["noseRound"] = 0.02, ["noseBow"] = 0.12,
            ["noseCorner"] = 0.24, ["tailCorner"] = 0.24, ["tailBow"] = 0.06, ["tailRound"] = 0.03, ["tumblehome"] = 0.17, ["railRound"] = 0.14,
            ["roofCrown"] = 0.06, ["roofDropF"] = 0.1, ["roofDropR"] = 0.05, ["shoulderIn"] = 0.04, ["shoulderH"] = 0.05, ["hoodCrown"] = 0.05,
        })
        {
            Own = new()
            {
                ["lamps"] = "round", ["lampInner"] = 0.66, ["grille"] = "bars", ["grilleBars"] = 4, ["bumper"] = "blade", ["rim"] = "hubcap",
                ["trim"] = "Trim", ["glazed"] = true, ["duo"] = "belt", ["rubStrip"] = false, ["archSquare"] = 2, ["crease"] = 44, ["mirror"] = "round",
            },
            Paints = ["#b5561f", "#3f6f9c", "#5f7f4a", "#a62a20", "#c79a2e", "#4c5a66"],
        },
        new("zuczek", "Żuczek", "Work", "van", "70s", new()
        {
            ["length"] = 4.36, ["width"] = 1.82, ["height"] = 2.12, ["wheelbase"] = 2.7, ["frontOverhang"] = 0.8, ["clearance"] = 0.23,
            ["wheelRadius"] = 0.345, ["tyreWidth"] = 0.18, ["screenBase"] = 0.04, ["screenRun"] = 0.34, ["rearBase"] = 0.78, ["noseY"] = 1.08,
            ["cowlY"] = 1.18, ["beltRearY"] = 1.18, ["tailY"] = 1.18, ["charY"] = 0.94, ["lampBottom"] = 0.74, ["lampTop"] = 0.94, ["bumperTop"] = 0.54,
            ["tailLampBottom"] = 0.8, ["tailLampTop"] = 1, ["noseLean"] = 0.04, ["noseRound"] = 0.03, ["noseBow"] = 0.08, ["noseCorner"] = 0.2,
            ["hoodArc"] = 0.3, ["tumblehome"] = 0.12, ["railRound"] = 0.1, ["roofDropF"] = 0.06,
        })
        {
            Own = new()
            {
                ["lamps"] = "round", ["lampInner"] = 0.68, ["grille"] = "bars", ["grilleBars"] = 6, ["bumper"] = "blade", ["rim"] = "hubcap",
                ["trim"] = "Trim", ["rubStrip"] = false, ["archSquare"] = 2.2, ["mirror"] = "round",
            },
            Paints = ["#4f7a8c", "#7d8c54", "#c9b27a", "#a8481f", "#8c9499", "#3f5a3f"],
        },
        new("flatbed", "Żuczek flatbed", "Work", "pickup", "70s", new()
        {
            ["length"] = 4.5, ["width"] = 1.82, ["height"] = 2.06, ["wheelbase"] = 2.75, ["frontOverhang"] = 0.8, ["clearance"] = 0.25,
            ["wheelRadius"] = 0.345, ["tyreWidth"] = 0.18, ["screenBase"] = 0.02, ["screenRun"] = 0.34, ["cab"] = 1.62, ["rearRun"] = 0.05, ["noseY"] = 1.08,
            ["cowlY"] = 1.18, ["beltRearY"] = 1.18, ["tailY"] = 1.18, ["charY"] = 0.94, ["lampBottom"] = 0.74, ["lampTop"] = 0.94, ["bumperTop"] = 0.54,
            ["noseLean"] = 0.04, ["noseRound"] = 0.03, ["noseBow"] = 0.08, ["noseCorner"] = 0.2, ["hoodArc"] = 0.3, ["tumblehome"] = 0.13,
            ["railRound"] = 0.1,
        })
        {
            Own = new()
            {
                ["lamps"] = "round", ["lampInner"] = 0.68, ["grille"] = "bars", ["grilleBars"] = 6, ["bumper"] = "blade", ["rim"] = "hubcap",
                ["trim"] = "Trim", ["rubStrip"] = false, ["archSquare"] = 2.2, ["mirror"] = "round", ["load"] = "planks", ["loadY"] = 0.86, ["loadH"] = 0.42,
                ["axles"] = 1,
            },
            Paints = ["#4f7a8c", "#7d8c54", "#c9b27a", "#a8481f", "#8c9499", "#3f5a3f"],
        },
        new("stepvan", "Step van", "Work", "van", "80s", new()
        {
            ["length"] = 5.9, ["width"] = 2.12, ["height"] = 2.75, ["wheelbase"] = 3.3, ["frontOverhang"] = 0.92, ["clearance"] = 0.34,
            ["wheelRadius"] = 0.385, ["tyreWidth"] = 0.23, ["screenBase"] = 0.02, ["screenRun"] = 0.1, ["rearBase"] = 1.5, ["rearRun"] = 0.02,
            ["noseY"] = 1.24, ["cowlY"] = 1.34, ["beltRearY"] = 1.34, ["tailY"] = 1.34, ["charY"] = 1.08, ["lampBottom"] = 0.8, ["lampTop"] = 0.96,
            ["bumperTop"] = 0.62, ["tailLampBottom"] = 0.9, ["tailLampTop"] = 1.1, ["noseBow"] = 0.05, ["noseCorner"] = 0.12, ["noseLean"] = 0.03,
            ["screenBow"] = 0.05, ["tumblehome"] = 0.05, ["railRound"] = 0.05, ["roofDropF"] = 0.01, ["roofDropR"] = 0, ["hoodArc"] = 0.2,
            ["frontTaper"] = 0.02, ["archSquare"] = 2.8,
        })
        {
            Own = new()
            {
                ["lamps"] = "round", ["lampInner"] = 0.72, ["grille"] = "mesh", ["grilleBars"] = 6, ["bumper"] = "steel", ["rim"] = "steel",
                ["trim"] = "Trim", ["rubStrip"] = false, ["splitScreen"] = true, ["mirror"] = "box",
            },
            Paints = ["#d9d9d4", "#c9b98f", "#5a3a24", "#3f6f9c", "#b5371c", "#4f6b46"],
        },
        new("boxtruck", "Box truck, ambulance", "Work", "pickup", "90s", new()
        {
            ["length"] = 5.9, ["width"] = 1.96, ["height"] = 1.96, ["wheelbase"] = 3.75, ["frontOverhang"] = 0.92, ["clearance"] = 0.34,
            ["wheelRadius"] = 0.385, ["tyreWidth"] = 0.24, ["screenBase"] = 0.66, ["screenRun"] = 0.56, ["cab"] = 1.5, ["noseY"] = 1.1, ["cowlY"] = 1.24,
            ["beltRearY"] = 1.24, ["tailY"] = 1.22, ["charY"] = 1, ["lampBottom"] = 0.86, ["lampTop"] = 1.02, ["bumperTop"] = 0.72,
        })
        {
            Own = new()
            {
                ["lamps"] = "rect", ["lampInner"] = 0.62, ["grille"] = "bars", ["grilleBars"] = 4, ["bumper"] = "blade", ["rim"] = "steel",
                ["trim"] = "Chrome", ["rubStrip"] = false, ["mirror"] = "box", ["load"] = "box", ["loadW"] = 2.2, ["loadY"] = 0.98, ["loadTop"] = 2.72,
                ["loadH"] = 0.4, ["axles"] = 1,
            },
            Paints = ["#e4e2da", "#c9b98f", "#3f5a73", "#b5371c", "#5b6b4d", "#d9a51a"],
        },
        new("hearse", "Hearse", "American 70s", "estate", "60s", new()
        {
            ["length"] = 6.2, ["width"] = 2.03, ["height"] = 1.62, ["wheelbase"] = 3.7, ["frontOverhang"] = 0.98, ["clearance"] = 0.23,
            ["wheelRadius"] = 0.365, ["tyreWidth"] = 0.225, ["screenBase"] = 0.95, ["screenRun"] = 0.6, ["rearBase"] = 1.16, ["rearRun"] = 0.34,
            ["pillarB"] = 0.32, ["noseY"] = 0.95, ["cowlY"] = 1.04, ["beltRearY"] = 1.06, ["tailY"] = 1.03, ["charY"] = 0.86, ["lampBottom"] = 0.7,
            ["lampTop"] = 0.84, ["bumperTop"] = 0.62, ["rearBumperTop"] = 0.62, ["noseCorner"] = 0.13, ["tailCorner"] = 0.13, ["noseBow"] = 0.06,
            ["frontTaper"] = 0.05, ["rearTaper"] = 0.05, ["endLift"] = 0.06,
        })
        {
            Own = new()
            {
                ["archSquare"] = 2.15, ["lamps"] = "twin", ["lampInner"] = 0.58, ["grille"] = "mesh", ["grilleBars"] = 8, ["bumper"] = "blade",
                ["rim"] = "hubcap", ["trim"] = "Chrome", ["rubStrip"] = false,
            },
            Paints = ["#101113", "#e4e2da", "#3b3d40", "#101113", "#2a1214", "#1b2230"],
        },
        new("open4x4", "Open 4×4", "Off road", "offroader", "80s", new()
        {
            ["doors"] = 2, ["length"] = 3.7, ["width"] = 1.5, ["height"] = 1.8, ["wheelbase"] = 2.37, ["frontOverhang"] = 0.64, ["clearance"] = 0.36,
            ["wheelRadius"] = 0.37, ["tyreWidth"] = 0.24, ["noseY"] = 1.09, ["cowlY"] = 1.15, ["beltRearY"] = 1.13, ["tailY"] = 1.13, ["charY"] = 1,
            ["lampBottom"] = 0.82, ["lampTop"] = 1, ["bumperTop"] = 0.6, ["tailLampBottom"] = 0.8, ["tailLampTop"] = 0.98, ["screenBase"] = 0.72,
            ["screenRun"] = 0.16, ["rearBase"] = 0.4, ["rearRun"] = 0.04, ["pillarB"] = -0.42, ["hoodArc"] = 0.1, ["noseBow"] = 0.02, ["noseCorner"] = 0.07,
            ["frontTaper"] = 0.2, ["rearTaper"] = 0, ["tumblehome"] = 0.1, ["shoulderIn"] = 0.02, ["shoulderH"] = 0.03, ["beltLedge"] = 0.01,
            ["sillTuck"] = 0.02, ["archGap"] = 0.09,
        })
        {
            Own = new()
            {
                ["lamps"] = "round", ["lampInner"] = 0.62, ["grille"] = "slots", ["grilleBars"] = 8, ["bumper"] = "steel", ["rim"] = "offroad",
                ["wings"] = "bolted", ["wheelInset"] = -0.17, ["cladding"] = false, ["flareFront"] = 0, ["flareRear"] = 0, ["top"] = "open",
                ["rollbar"] = true, ["spare"] = "tail", ["rubStrip"] = false, ["trim"] = "Trim", ["scallop"] = 0, ["charSharp"] = false, ["archSquare"] = 3,
                ["exhaust"] = 1,
            },
            Paints = ["#8f1d1f", "#c9922a", "#2f4a35", "#e0ddd0", "#22364f", "#202224"],
        },
        new("gazik", "Gazik", "Off road", "offroader", "70s", new()
        {
            ["length"] = 4.02, ["width"] = 1.76, ["height"] = 2, ["wheelbase"] = 2.38, ["frontOverhang"] = 0.74, ["clearance"] = 0.36,
            ["wheelRadius"] = 0.39, ["tyreWidth"] = 0.21, ["noseY"] = 1.09, ["cowlY"] = 1.18, ["beltRearY"] = 1.2, ["tailY"] = 1.2, ["charY"] = 1.05,
            ["charRise"] = 0.005, ["lampBottom"] = 0.84, ["lampTop"] = 1.03, ["bumperTop"] = 0.68, ["tailLampBottom"] = 0.86, ["tailLampTop"] = 1.06,
            ["screenBase"] = 0.6, ["screenRun"] = 0.12, ["rearBase"] = 0.78, ["rearRun"] = 0.1, ["pillarB"] = -0.02, ["frontTaper"] = 0.015,
            ["rearTaper"] = 0.01, ["tumblehome"] = 0.13, ["noseBow"] = 0.015, ["tailBow"] = 0.012, ["noseCorner"] = 0.05, ["tailCorner"] = 0.05,
            ["noseLean"] = 0, ["noseRound"] = 0, ["shoulderIn"] = 0.018, ["shoulderH"] = 0.03, ["scallop"] = 0, ["sillTuck"] = 0.012, ["hoodCrown"] = 0.008,
            ["hoodPeak"] = 0, ["hoodDome"] = 0, ["hoodArc"] = 0.1, ["archGap"] = 0.085, ["matte"] = true, ["canvas"] = "#6f6a4c",
        })
        {
            Own = new()
            {
                ["field"] = true, ["lamps"] = "round", ["lampRing"] = "Paint", ["blinkers"] = true, ["lampInner"] = 0.64, ["grille"] = "slots",
                ["grilleBars"] = 9, ["bumper"] = "steel", ["rim"] = "painted", ["tyres"] = "mud", ["hood"] = "proud", ["spare"] = "tail", ["spareX"] = -0.13,
                ["plateX"] = 0.55, ["tails"] = "bolted", ["quarterPane"] = 0.15, ["rearPane"] = 0.15, ["handle"] = "black", ["cladding"] = false,
                ["top"] = "canvas", ["rubStrip"] = false, ["trim"] = "Trim", ["splitScreen"] = true, ["mirror"] = "round", ["archSquare"] = 3,
                ["flareFront"] = 0.05, ["flareRear"] = 0.045, ["charSharp"] = true,
            },
            Paints = ["#4b5036", "#5a5a3c", "#3d4432", "#6a6243", "#8a7a58", "#43483f"],
        },
        new("wide4x4", "Wide military 4×4", "Military", "offroader", "80s", new()
        {
            ["length"] = 4.7, ["width"] = 2.18, ["height"] = 1.86, ["wheelbase"] = 3.3, ["frontOverhang"] = 0.72, ["clearance"] = 0.44,
            ["wheelRadius"] = 0.47, ["tyreWidth"] = 0.32, ["noseY"] = 1.12, ["cowlY"] = 1.36, ["beltRearY"] = 1.33, ["tailY"] = 1.24, ["charY"] = 1.13,
            ["charRise"] = 0, ["lampBottom"] = 0.82, ["lampTop"] = 0.98, ["bumperTop"] = 0.66, ["tailLampBottom"] = 0.92, ["tailLampTop"] = 1.08,
            ["screenBase"] = 0.92, ["screenRun"] = 0.16, ["rearBase"] = 0.66, ["rearRun"] = 0.92, ["pillarB"] = -0.02, ["hoodArc"] = 0.02,
            ["hoodCrown"] = 0.012, ["roofCrown"] = 0.015, ["frontTaper"] = 0.02, ["rearTaper"] = 0, ["tumblehome"] = 0.2, ["shoulderIn"] = 0.012,
            ["shoulderH"] = 0.02, ["beltLedge"] = 0.01, ["sillTuck"] = 0, ["archGap"] = 0.06, ["noseLean"] = 0.02, ["noseCorner"] = 0.06,
            ["tailCorner"] = 0.06, ["screenBow"] = 0.02, ["glassBow"] = 0, ["railRound"] = 0.03, ["roofDropR"] = 0, ["roofDropF"] = 0, ["pillarW"] = 0.085,
            ["matte"] = true,
        })
        {
            Own = new()
            {
                ["lamps"] = "round", ["lampInner"] = 0.76, ["grille"] = "slots", ["grilleBars"] = 14, ["bumper"] = "steel", ["rim"] = "offroad",
                ["cladding"] = false, ["rubStrip"] = false, ["trim"] = "Trim", ["flareFront"] = 0, ["flareRear"] = 0, ["archSquare"] = 4,
                ["charSharp"] = true, ["handle"] = "black", ["scallop"] = 0, ["splitScreen"] = true, ["blind"] = true, ["roofRing"] = true,
            },
            Paints = ["#a08e68", "#4b5036", "#5a5a3c", "#3d4432", "#6a6243", "#8a7a58", "#43483f"],
        },
        new("truck6x6", "Army truck 6×6", "Military", "pickup", "60s", new()
        {
            ["length"] = 6.9, ["width"] = 1.86, ["height"] = 2.36, ["wheelbase"] = 4.85, ["frontOverhang"] = 0.88, ["clearance"] = 0.58,
            ["wheelRadius"] = 0.53, ["tyreWidth"] = 0.27, ["screenBase"] = 0.98, ["screenRun"] = 0.1, ["cab"] = 1.42, ["rearRun"] = 0.03, ["noseY"] = 1.52,
            ["cowlY"] = 1.62, ["beltRearY"] = 1.62, ["tailY"] = 1.6, ["charY"] = 1.38, ["charRise"] = 0, ["lampBottom"] = 1.16, ["lampTop"] = 1.38,
            ["bumperTop"] = 0.86, ["tailLampBottom"] = 1, ["tailLampTop"] = 1.2, ["rearBumperTop"] = 0.84, ["hoodArc"] = 0.2, ["noseBow"] = 0.04,
            ["noseCorner"] = 0.12, ["noseLean"] = 0.02, ["noseRound"] = 0.02, ["frontTaper"] = 0.16, ["rearTaper"] = 0, ["tumblehome"] = 0.12,
            ["archGap"] = 0.09, ["sill"] = 0.12, ["beltLedge"] = 0.01, ["matte"] = true, ["canvas"] = "#6b6748",
        })
        {
            Own = new()
            {
                ["hood"] = "pressed", ["lamps"] = "round", ["lampInner"] = 0.64, ["grille"] = "slots", ["grilleBars"] = 10, ["bumper"] = "steel",
                ["rim"] = "offroad", ["wings"] = "bolted", ["wheelInset"] = -0.17, ["trim"] = "Trim", ["rubStrip"] = false, ["cladding"] = false,
                ["top"] = "canvas", ["flareFront"] = 0, ["flareRear"] = 0, ["splitScreen"] = true, ["mirror"] = "box", ["fuel"] = "box", ["load"] = "canvas",
                ["loadW"] = 2.36, ["loadY"] = 1.28, ["loadH"] = 0.5, ["axles"] = 2, ["archSquare"] = 2.6, ["handle"] = "black",
            },
            Paints = ["#4b5036", "#5a5a3c", "#3d4432", "#6a6243", "#8a7a58", "#43483f"],
        },
        new("tanker6x6", "Tanker 6×6", "Military", null, null)
        {
            Like = "truck6x6",
            Own = new()
            {
                ["load"] = "tank",
            },
        },
        new("cabover6x6", "Cab-over 6×6", "Military", "pickup", "70s", new()
        {
            ["length"] = 6.8, ["width"] = 2.38, ["height"] = 2.66, ["wheelbase"] = 4.45, ["frontOverhang"] = 1.05, ["clearance"] = 0.6,
            ["wheelRadius"] = 0.55, ["tyreWidth"] = 0.32, ["screenBase"] = -0.72, ["screenRun"] = 0.16, ["cab"] = 2.42, ["rearRun"] = 0.03, ["noseY"] = 1.62,
            ["cowlY"] = 1.68, ["beltRearY"] = 1.68, ["tailY"] = 1.68, ["charY"] = 1.42, ["charRise"] = 0, ["lampBottom"] = 0.98, ["lampTop"] = 1.18,
            ["bumperTop"] = 0.84, ["tailLampBottom"] = 1, ["tailLampTop"] = 1.2, ["rearBumperTop"] = 0.84, ["hoodArc"] = 0.1, ["noseBow"] = 0.05,
            ["noseCorner"] = 0.16, ["noseLean"] = 0.03, ["noseRound"] = 0.02, ["frontTaper"] = 0.02, ["rearTaper"] = 0, ["tumblehome"] = 0.15,
            ["archGap"] = 0.09, ["sill"] = 0.14, ["beltLedge"] = 0.01, ["matte"] = true, ["canvas"] = "#6b6748",
        })
        {
            Own = new()
            {
                ["lamps"] = "round", ["lampInner"] = 0.7, ["grille"] = "bars", ["grilleBars"] = 6, ["bumper"] = "steel", ["rim"] = "offroad",
                ["trim"] = "Trim", ["rubStrip"] = false, ["cladding"] = false, ["flareFront"] = 0.02, ["flareRear"] = 0, ["mirror"] = "box",
                ["fuel"] = "box", ["load"] = "canvas", ["loadW"] = 2.44, ["loadY"] = 1.34, ["loadH"] = 0.5, ["axles"] = 2, ["archSquare"] = 2.8,
                ["handle"] = "black",
            },
            Paints = ["#4b5036", "#5a5a3c", "#3d4432", "#6a6243", "#8a7a58", "#43483f"],
        },
        new("tipper", "Tipper", "Construction", "pickup", "70s", new()
        {
            ["length"] = 6.3, ["width"] = 2, ["height"] = 2.32, ["wheelbase"] = 3.85, ["frontOverhang"] = 0.98, ["clearance"] = 0.46, ["wheelRadius"] = 0.49,
            ["tyreWidth"] = 0.28, ["screenBase"] = 0.78, ["screenRun"] = 0.24, ["cab"] = 1.42, ["rearRun"] = 0.04, ["noseY"] = 1.4, ["cowlY"] = 1.54,
            ["beltRearY"] = 1.54, ["tailY"] = 1.5, ["charY"] = 1.26, ["charRise"] = 0, ["lampBottom"] = 0.98, ["lampTop"] = 1.2, ["bumperTop"] = 0.78,
            ["tailLampBottom"] = 0.96, ["tailLampTop"] = 1.16, ["rearBumperTop"] = 0.78, ["hoodArc"] = 0.3, ["noseBow"] = 0.08, ["noseCorner"] = 0.2,
            ["noseLean"] = 0.03, ["noseRound"] = 0.03, ["frontTaper"] = 0.12, ["rearTaper"] = 0, ["tumblehome"] = 0.14, ["archGap"] = 0.08, ["sill"] = 0.12,
            ["beltLedge"] = 0.01,
        })
        {
            Own = new()
            {
                ["hood"] = "ribs", ["lamps"] = "round", ["lampInner"] = 0.66, ["grille"] = "bars", ["grilleBars"] = 7, ["bumper"] = "steel",
                ["rim"] = "steel", ["trim"] = "Trim", ["rubStrip"] = false, ["mirror"] = "box", ["handle"] = "black", ["archSquare"] = 2.4,
                ["load"] = "dump", ["loadW"] = 2.34, ["loadY"] = 1.14, ["loadH"] = 0.42, ["axles"] = 1, ["fuel"] = "box", ["cargo"] = "gravel",
                ["paint2"] = "#5d6468",
            },
            Paints = ["#4f7a8c", "#c7892a", "#6f7f3c", "#a8431f", "#8b9196", "#3c5a49"],
        },
        new("dumper", "Dump truck 6×4", "Construction", "pickup", "80s", new()
        {
            ["length"] = 7.6, ["width"] = 2.46, ["height"] = 2.86, ["wheelbase"] = 5, ["frontOverhang"] = 1.22, ["clearance"] = 0.52, ["wheelRadius"] = 0.53,
            ["tyreWidth"] = 0.31, ["screenBase"] = -0.76, ["screenRun"] = 0.12, ["cab"] = 2.36, ["rearRun"] = 0.03, ["noseY"] = 1.62, ["cowlY"] = 1.7,
            ["beltRearY"] = 1.7, ["tailY"] = 1.7, ["charY"] = 1.38, ["charRise"] = 0, ["lampBottom"] = 0.84, ["lampTop"] = 1.02, ["bumperTop"] = 0.78,
            ["tailLampBottom"] = 1, ["tailLampTop"] = 1.2, ["rearBumperTop"] = 0.84, ["hoodArc"] = 0.06, ["noseBow"] = 0.05, ["noseCorner"] = 0.15,
            ["noseLean"] = 0.02, ["noseRound"] = 0.02, ["frontTaper"] = 0.02, ["rearTaper"] = 0, ["tumblehome"] = 0.13, ["archGap"] = 0.08, ["sill"] = 0.14,
            ["beltLedge"] = 0.01,
        })
        {
            Own = new()
            {
                ["lamps"] = "rect", ["lampInner"] = 0.62, ["grille"] = "mesh", ["grilleBars"] = 7, ["bumper"] = "plastic", ["rim"] = "steel",
                ["trim"] = "Trim", ["rubStrip"] = false, ["cladding"] = false, ["flareFront"] = 0.02, ["flareRear"] = 0, ["mirror"] = "box",
                ["handle"] = "black", ["archSquare"] = 2.8, ["load"] = "dump", ["loadW"] = 2.5, ["loadY"] = 1.28, ["loadH"] = 0.55, ["axles"] = 2,
                ["fuel"] = "round", ["locker"] = "one", ["topper"] = "beacons", ["front"] = "panel", ["paint2"] = "#c9781e", ["drive"] = "rear",
            },
            Paints = ["#d0791a", "#d8a516", "#d7d8d4", "#a62a1c", "#2f5f8a", "#4f6b46"],
        },
        new("bonnet", "Bonneted dump truck", "Construction", "pickup", "80s", new()
        {
            ["length"] = 7.9, ["width"] = 2.02, ["height"] = 2.64, ["wheelbase"] = 5.45, ["frontOverhang"] = 0.98, ["clearance"] = 0.56,
            ["wheelRadius"] = 0.53, ["tyreWidth"] = 0.29, ["screenBase"] = 1, ["screenRun"] = 0.14, ["cab"] = 1.55, ["rearRun"] = 0.03, ["noseY"] = 1.72,
            ["cowlY"] = 1.82, ["beltRearY"] = 1.82, ["tailY"] = 1.7, ["charY"] = 1.5, ["charRise"] = 0, ["lampBottom"] = 1.1, ["lampTop"] = 1.3,
            ["bumperTop"] = 0.86, ["tailLampBottom"] = 1, ["tailLampTop"] = 1.2, ["rearBumperTop"] = 0.84, ["hoodArc"] = 0.12, ["noseBow"] = 0.04,
            ["noseCorner"] = 0.12, ["noseLean"] = 0.01, ["noseRound"] = 0.015, ["frontTaper"] = 0.12, ["rearTaper"] = 0, ["tumblehome"] = 0.11,
            ["archGap"] = 0.09, ["sill"] = 0.12, ["beltLedge"] = 0.01,
        })
        {
            Own = new()
            {
                ["hood"] = "spine", ["lamps"] = "twin", ["lampInner"] = 0.64, ["grille"] = "big", ["grilleBars"] = 9, ["bumper"] = "blade",
                ["rim"] = "steel", ["wings"] = "bolted", ["wheelInset"] = -0.17, ["trim"] = "Chrome", ["rubStrip"] = false, ["cladding"] = false,
                ["flareFront"] = 0, ["flareRear"] = 0, ["splitScreen"] = true, ["mirror"] = "box", ["load"] = "dump", ["loadW"] = 2.44, ["loadY"] = 1.28,
                ["loadH"] = 0.6, ["axles"] = 2, ["archSquare"] = 2.6, ["fuel"] = "twin", ["stack"] = "twin", ["topper"] = "beacons", ["paint2"] = "#3a3d40",
                ["drive"] = "rear",
            },
            Paints = ["#a62a1c", "#d8a516", "#22486b", "#e2e0d6", "#2f5a3c", "#1d1f21"],
        },
        new("mixer", "Concrete mixer", "Construction", null, "70s", new()
        {
            ["length"] = 7.9, ["height"] = 2.74, ["frontOverhang"] = 1.24, ["screenBase"] = -0.7, ["screenRun"] = 0.2, ["noseY"] = 1.5, ["cowlY"] = 1.6,
            ["beltRearY"] = 1.6, ["tailY"] = 1.6, ["charY"] = 1.3, ["lampBottom"] = 0.92, ["lampTop"] = 1.14, ["noseBow"] = 0.12, ["noseCorner"] = 0.32,
            ["noseRound"] = 0.06, ["noseLean"] = 0.03, ["tumblehome"] = 0.19, ["railRound"] = 0.13, ["roofCrown"] = 0.07, ["hoodArc"] = 0.12,
        })
        {
            Like = "dumper",
            Own = new()
            {
                ["lamps"] = "round", ["lampInner"] = 0.72, ["grille"] = "bars", ["grilleBars"] = 5, ["bumper"] = "blade", ["trim"] = "Chrome",
                ["mirror"] = "round", ["front"] = "ribs", ["splitScreen"] = true, ["archSquare"] = 2.2, ["load"] = "mixer", ["loadY"] = 1.2,
                ["fuel"] = "box", ["cargo"] = "none", ["paint2"] = "#e6e3d9",
            },
            Paints = ["#d8a516", "#d7d8d4", "#d0791a", "#2f5f8a", "#a62a1c", "#4f6b46"],
        },
        new("cranetruck", "Mobile crane", "Construction", null, null, new()
        {
            ["length"] = 8.1, ["height"] = 2.56, ["frontOverhang"] = 1.32, ["screenBase"] = -0.84, ["screenRun"] = 0.3, ["noseY"] = 1.4, ["cowlY"] = 1.46,
            ["beltRearY"] = 1.46, ["tailY"] = 1.46, ["charY"] = 1.24, ["lampBottom"] = 1.04, ["lampTop"] = 1.22, ["bumperTop"] = 0.86, ["noseCorner"] = 0.1,
            ["noseLean"] = 0.09, ["noseBow"] = 0.03, ["tumblehome"] = 0.17,
        })
        {
            Like = "dumper",
            Own = new()
            {
                ["lamps"] = "twin", ["lampInner"] = 0.6, ["grille"] = "slots", ["grilleBars"] = 11, ["bumper"] = "steel", ["front"] = "guard",
                ["archSquare"] = 3.2, ["load"] = "crane", ["loadY"] = 1.24, ["topper"] = "none", ["cargo"] = "none", ["locker"] = "none",
                ["paint2"] = "#e6e3d9",
            },
            Paints = ["#e0a812", "#d0791a", "#a62a1c", "#d7d8d4", "#2f5f8a", "#4f6b46"],
        },
        new("containertruck", "Container lorry", "Work", null, "90s", new()
        {
            ["length"] = 9.7, ["height"] = 3.06, ["frontOverhang"] = 1.3, ["wheelbase"] = 6.75, ["screenBase"] = -0.86, ["screenRun"] = 0.22, ["cab"] = 2.56,
            ["noseY"] = 1.72, ["cowlY"] = 1.82, ["beltRearY"] = 1.82, ["tailY"] = 1.82, ["charY"] = 1.5, ["lampBottom"] = 0.88, ["lampTop"] = 1.08,
            ["noseLean"] = 0.05, ["noseRound"] = 0.04, ["noseBow"] = 0.08, ["noseCorner"] = 0.24, ["tumblehome"] = 0.1,
        })
        {
            Like = "dumper",
            Own = new()
            {
                ["grille"] = "big", ["grilleBars"] = 6, ["trim"] = "Chrome", ["front"] = "tall", ["visor"] = "visor", ["lampInner"] = 0.66,
                ["load"] = "flat", ["cargo"] = "container", ["loadY"] = 1.18, ["loadW"] = 2.46, ["fuel"] = "twin", ["stack"] = "one",
                ["topper"] = "deflector", ["bumper"] = "body",
            },
            Paints = ["#d7d8d4", "#22486b", "#a62a1c", "#d8a516", "#2f5a3c", "#4a4d50"],
        },
        new("logger", "Timber truck", "Work", null, "70s", new()
        {
            ["length"] = 8.6, ["wheelbase"] = 6.1,
        })
        {
            Like = "bonnet",
            Own = new()
            {
                ["load"] = "flat", ["cargo"] = "logs", ["loadY"] = 1.24, ["topper"] = "none", ["stack"] = "one", ["gear"] = "cans",
            },
            Paints = ["#2f5a3c", "#a62a1c", "#c7892a", "#22486b", "#e2e0d6", "#1d1f21"],
        },
        new("crawler", "Dust crawler", "Wasteland", null, "60s", new()
        {
            ["length"] = 5.1, ["frontOverhang"] = 0.98, ["noseCorner"] = 0.12, ["noseBow"] = 0.13, ["lampInner"] = 0.5, ["lampBottom"] = 0.57,
            ["lampTop"] = 0.75, ["hoodDome"] = 0.02, ["lift"] = 0.52, ["oversize"] = 1.62,
        })
        {
            Like = "muscle",
            Own = new()
            {
                ["grille"] = "split", ["lamps"] = "twin", ["scoop"] = "none", ["stripes"] = "none", ["wing"] = "none", ["shell"] = "stripped",
                ["tyres"] = "tractor", ["rim"] = "offroad", ["aerials"] = "whips", ["trim"] = "Chrome", ["bumper"] = "blade", ["matte"] = true,
            },
            Paints = ["#5e6b4c", "#6d4a36", "#716a58", "#4a5560", "#7a3a2a", "#8a7a52"],
            Aged = (22, 58),
        },
        new("roadhunter", "Road hunter", "Wasteland", null, "70s", new()
        {
            ["clearance"] = 0.17, ["oversize"] = 1.06,
        })
        {
            Like = "muscle",
            Own = new()
            {
                ["grille"] = "mesh", ["lamps"] = "rect", ["stripes"] = "none", ["scoop"] = "none", ["wing"] = "lip", ["blower"] = "blower",
                ["pipes"] = "side", ["trim"] = "Trim", ["bumper"] = "body", ["rim"] = "five", ["matte"] = true,
            },
            Paints = ["#1a1a1b", "#23201d", "#2d2a26", "#1c2326", "#3a1b17", "#38352f"],
            Aged = (68, 34),
        },
        new("marauder", "Marauder pickup", "Wasteland", "pickup", "80s", new()
        {
            ["lift"] = 0.3, ["oversize"] = 1.38, ["clearance"] = 0.32,
        })
        {
            Own = new()
            {
                ["tyres"] = "tractor", ["rim"] = "offroad", ["armour"] = "full", ["ram"] = "spiked", ["topper"] = "harpoon", ["aerials"] = "whips",
                ["spikes"] = "spikes", ["bumper"] = "steel", ["trim"] = "Trim", ["matte"] = true,
            },
            Paints = ["#8a4a2b", "#5a5c48", "#7a6a4f", "#3b3a37", "#6b2f22", "#77716a"],
            Aged = (40, 55),
        },
        new("maluchx", "Maluch Zagłady", "Wasteland", null, "70s", new()
        {
            ["lift"] = 0.34, ["oversize"] = 1.62,
        })
        {
            Like = "maluch",
            Own = new()
            {
                ["tyres"] = "tractor", ["rim"] = "offroad", ["armour"] = "cage", ["ram"] = "spiked", ["spikes"] = "spikes", ["topper"] = "loot",
                ["aerials"] = "whips", ["trim"] = "Trim", ["matte"] = true,
            },
            Paints = ["#a8552a", "#77716a", "#8a7a3c", "#5a5c48", "#6b2f22", "#3b3a37"],
            Aged = (44, 48),
        },
        new("scrapvan", "Scrap van", "Wasteland", null, "70s", new()
        {
            ["lift"] = 0.22, ["oversize"] = 1.3,
        })
        {
            Like = "nyska",
            Own = new()
            {
                ["tyres"] = "tractor", ["rim"] = "offroad", ["armour"] = "plates", ["ram"] = "plain", ["topper"] = "loot", ["pipes"] = "side",
                ["aerials"] = "whips", ["trim"] = "Trim", ["matte"] = true,
            },
            Paints = ["#77716a", "#7a6a4f", "#5a5c48", "#8a4a2b", "#3b3a37", "#4f6266"],
            Aged = (34, 60),
        },
        new("fuelrig", "Fuel hauler", "Wasteland", null, "70s", new()
        {
            ["length"] = 8.8, ["wheelbase"] = 6.3,
        })
        {
            Like = "bonnet",
            Own = new()
            {
                ["load"] = "tank", ["loadY"] = 1.2, ["cargo"] = "none", ["tyres"] = "tractor", ["rim"] = "offroad", ["armour"] = "plates",
                ["ram"] = "spiked", ["spikes"] = "spikes", ["blower"] = "blower", ["topper"] = "harpoon", ["stack"] = "twin", ["fuel"] = "twin",
                ["aerials"] = "whips", ["trim"] = "Trim", ["matte"] = true, ["front"] = "none",
            },
            Paints = ["#3b3a37", "#6b2f22", "#7a6a4f", "#5a5c48", "#77716a", "#8a4a2b"],
            Aged = (45, 55),
        },
        new("powerhauler", "Power Hauler '49", "Old-timers", "pickup", "40s", new()
        {
            ["length"] = 5.03, ["width"] = 1.5, ["height"] = 2.34, ["wheelbase"] = 3.2, ["frontOverhang"] = 0.6, ["clearance"] = 0.6, ["wheelRadius"] = 0.5,
            ["tyreWidth"] = 0.29, ["screenBase"] = 0.9, ["screenRun"] = 0.13, ["cab"] = 1.24, ["rearRun"] = 0.05, ["noseY"] = 1.56, ["cowlY"] = 1.7,
            ["beltRearY"] = 1.72, ["tailY"] = 1.68, ["charY"] = 1.34, ["charRise"] = 0, ["charSharp"] = false, ["scallop"] = 0, ["lampBottom"] = 1.12,
            ["lampTop"] = 1.45, ["bumperTop"] = 0.84, ["tailLampBottom"] = 0.9, ["tailLampTop"] = 1.1, ["rearBumperTop"] = 0.8, ["hoodArc"] = 0.34,
            ["hoodCrown"] = 0.04, ["noseBow"] = 0.03, ["noseCorner"] = 0.15, ["noseLean"] = 0, ["noseRound"] = 0.14, ["frontTaper"] = 0.42,
            ["rearTaper"] = 0, ["tumblehome"] = 0.1, ["railRound"] = 0.11, ["roofCrown"] = 0.06, ["roofDropF"] = 0.03, ["roofDropR"] = 0.045,
            ["roofTaper"] = 0.07, ["screenBow"] = 0.08, ["screenCurve"] = 0.012, ["pillarW"] = 0.11, ["shoulderIn"] = 0.045, ["crease"] = 58,
            ["archGap"] = 0.12, ["sill"] = 0.1, ["beltLedge"] = 0.008,
        })
        {
            Own = new()
            {
                ["hood"] = "hinged", ["cowl"] = "none", ["lamps"] = "pods", ["lampInner"] = 0.95, ["grille"] = "slots", ["grilleBars"] = 13,
                ["front"] = "none", ["bumper"] = "steel", ["winch"] = true, ["rim"] = "ringed", ["tyres"] = "mud", ["wings"] = "round", ["duo"] = "wings",
                ["softGlass"] = 0.085, ["wheelInset"] = 0, ["trim"] = "Trim", ["rubStrip"] = false, ["cladding"] = false, ["flareFront"] = 0,
                ["flareRear"] = 0, ["splitScreen"] = true, ["mirror"] = "round", ["load"] = "express", ["loadY"] = 0.98, ["loadH"] = 0.66, ["axles"] = 1,
                ["archSquare"] = 2.2, ["handle"] = "chrome", ["drive"] = "all",
            },
            Paints = ["#a3171b", "#56666c", "#b5432a", "#2f4a35", "#a8752a", "#2c3d4c"],
        },
        new("kartonik", "Kartonik", "Eastern", "city", "60s", new()
        {
            ["length"] = 3.56, ["width"] = 1.53, ["height"] = 1.47, ["wheelbase"] = 2.02, ["frontOverhang"] = 0.72, ["clearance"] = 0.18,
            ["wheelRadius"] = 0.29, ["tyreWidth"] = 0.165, ["shortDeck"] = false, ["screenBase"] = 0.5, ["screenRun"] = 0.34, ["rearBase"] = 0.28,
            ["rearRun"] = 0.24, ["pillarB"] = -0.28, ["noseY"] = 0.88, ["cowlY"] = 0.94, ["beltRearY"] = 0.95, ["tailY"] = 0.93, ["hoodArc"] = 0.2,
            ["charY"] = 0.72, ["charRise"] = 0, ["lampBottom"] = 0.51, ["lampTop"] = 0.68, ["bumperTop"] = 0.42, ["tailLampBottom"] = 0.6,
            ["tailLampTop"] = 0.8, ["rearBumperTop"] = 0.44, ["tails"] = "tall", ["noseCorner"] = 0.13, ["tailCorner"] = 0.1, ["noseBow"] = 0.05,
            ["tailBow"] = 0.03, ["noseLean"] = 0.03, ["noseRound"] = 0.03, ["tailLean"] = 0.02, ["noseDip"] = 0.09, ["tailDip"] = 0.05,
            ["tumblehome"] = 0.15, ["roofPeak"] = 0.45, ["roofDropF"] = 0.045, ["roofDropR"] = 0.05, ["roofCrown"] = 0.045, ["roofTaper"] = 0.04,
            ["screenBow"] = 0.1, ["railRound"] = 0.06, ["frontTaper"] = 0.03, ["rearTaper"] = 0.04, ["pillarW"] = 0.065, ["softGlass"] = 0.05,
        })
        {
            Own = new()
            {
                ["hood"] = "none", ["cowl"] = "slots", ["lamps"] = "hooded", ["lampInner"] = 0.78, ["tailLampInner"] = 0.88, ["grille"] = "bars",
                ["grilleBars"] = 7, ["bumper"] = "blade", ["bumperPaint"] = true, ["rim"] = "steel", ["mirror"] = "box", ["handle"] = "black",
                ["archSquare"] = 2, ["crease"] = 44, ["trim"] = "Chrome", ["rubStrip"] = false, ["longQuarter"] = true, ["gutter"] = "Chrome",
                ["fenderTrim"] = true, ["drive"] = "front",
            },
            Paints = ["#a3b022", "#d8d2bd", "#7fa3b0", "#b9a06a", "#4f7a5c", "#a8462a"],
        },
        new("bochenek", "Bochenek", "Eastern", "van", "60s", new()
        {
            ["forward"] = true, ["length"] = 4.4, ["width"] = 1.94, ["height"] = 2.2, ["wheelbase"] = 2.36, ["frontOverhang"] = 0.98, ["clearance"] = 0.41,
            ["wheelRadius"] = 0.4, ["tyreWidth"] = 0.23, ["screenBase"] = -0.52, ["screenRun"] = 0.34, ["rearBase"] = 0.8, ["rearRun"] = 0.1,
            ["pillarB"] = 0.36, ["noseY"] = 1.29, ["cowlY"] = 1.34, ["beltRearY"] = 1.34, ["tailY"] = 1.33, ["charY"] = 1.1, ["charRise"] = 0,
            ["charSharp"] = false, ["archGap"] = 0.075, ["lampBottom"] = 0.92, ["lampTop"] = 1.12, ["bumperTop"] = 0.7, ["tailLampBottom"] = 0.86,
            ["tailLampTop"] = 1.04, ["rearBumperTop"] = 0.64, ["noseLean"] = 0.05, ["noseRound"] = 0.05, ["noseBow"] = 0.1, ["noseCorner"] = 0.24,
            ["tailCorner"] = 0.2, ["tailBow"] = 0.05, ["tailRound"] = 0.03, ["tumblehome"] = 0.16, ["railRound"] = 0.1, ["roofCrown"] = 0.07,
            ["roofDropF"] = 0.05, ["roofDropR"] = 0.04, ["screenBow"] = 0.18, ["shoulderIn"] = 0.035, ["shoulderH"] = 0.05, ["softGlass"] = 0.07,
            ["pillarW"] = 0.06,
        })
        {
            Own = new()
            {
                ["lamps"] = "round", ["lampRing"] = "Trim", ["lampInner"] = 0.66, ["grille"] = "slats", ["bumper"] = "steel", ["blinkers"] = true,
                ["tailLampInner"] = 0.86, ["rim"] = "painted", ["glazed"] = true, ["trim"] = "Trim", ["mirror"] = "round", ["handle"] = "chrome",
                ["rubStrip"] = false, ["cladding"] = false, ["archSquare"] = 2.6, ["crease"] = 46, ["gutter"] = "Paint", ["gutterLip"] = 2.4,
                ["drive"] = "all",
            },
            Paints = ["#d6d2c4", "#5a6142", "#7d98a3", "#b7a06c", "#8a3b2a", "#4d5a63"],
        },
        new("garbage", "Garbage truck", "Work", null, "80s", new()
        {
            ["length"] = 8.7, ["wheelbase"] = 4.75, ["height"] = 2.8,
        })
        {
            Like = "dumper",
            Own = new()
            {
                ["load"] = "press", ["loadY"] = 1.16, ["loadW"] = 2.5, ["fuel"] = "round", ["locker"] = "none", ["topper"] = "beacons", ["cargo"] = "none",
                ["front"] = "ribs", ["paint2"] = "#e6e3d9",
            },
            Paints = ["#c25a1c", "#2f6b4a", "#d8a516", "#d7d8d4", "#275a8c", "#a62a1c"],
        },
        new("fireengine", "Fire engine", "Work", null, "80s", new()
        {
            ["length"] = 8.6, ["wheelbase"] = 4.9, ["height"] = 2.8,
        })
        {
            Like = "dumper",
            Own = new()
            {
                ["load"] = "ladder", ["loadY"] = 1.12, ["loadW"] = 2.44, ["axles"] = 1, ["fuel"] = "none", ["locker"] = "none", ["topper"] = "none",
                ["cargo"] = "none", ["bumper"] = "steel", ["grille"] = "bars", ["grilleBars"] = 5, ["trim"] = "Chrome", ["front"] = "none",
                ["paint2"] = "#e6e3d9",
            },
            Paints = ["#a3171b", "#b3241c", "#8c1519", "#c2391c", "#d8a516", "#d7d8d4"],
        },
        new("rockettruck", "Rocket truck", "Military", null, null, new()
        {
            ["length"] = 7.3, ["wheelbase"] = 5.05,
        })
        {
            Like = "truck6x6",
            Own = new()
            {
                ["load"] = "rockets", ["cargo"] = "none", ["top"] = "hard", ["fuel"] = "box",
            },
        },
        new("flivver", "Flivver '23", "Old-timers", "sedan", "20s", new()
        {
            ["length"] = 3.5, ["width"] = 1.36, ["height"] = 1.88, ["wheelbase"] = 2.54, ["frontOverhang"] = 0.36, ["clearance"] = 0.46,
            ["wheelRadius"] = 0.385, ["tyreWidth"] = 0.095, ["shortDeck"] = true, ["screenBase"] = 0.72, ["screenRun"] = 0.06, ["rearBase"] = 0.3,
            ["rearRun"] = 0.06, ["pillarB"] = 0.1, ["doorLean"] = 0, ["noseY"] = 1.12, ["cowlY"] = 1.2, ["beltRearY"] = 1.2, ["tailY"] = 1.19,
            ["hoodArc"] = 0.1, ["charY"] = 1, ["charRise"] = 0, ["lampBottom"] = 0.82, ["lampTop"] = 1.05, ["bumperTop"] = 0.62, ["tailLampBottom"] = 0.7,
            ["tailLampTop"] = 0.95, ["rearBumperTop"] = 0.6, ["noseBow"] = 0.01, ["noseCorner"] = 0.06, ["noseLean"] = 0, ["noseRound"] = 0.02,
            ["tailLean"] = 0.05, ["tailRound"] = 0.05, ["tailCorner"] = 0.18, ["tailBow"] = 0.04, ["frontTaper"] = 0, ["rearTaper"] = 0,
            ["tumblehome"] = 0.06, ["shoulderIn"] = 0.02, ["sillTuck"] = 0.03, ["scallop"] = 0, ["crease"] = 40, ["sill"] = 0.08,
        })
        {
            Own = With(Twenties, new()
            {
                ["bumper"] = "none", ["prow"] = 0.46, ["stern"] = 0.9, ["top"] = "open", ["stepY"] = 0.37,
            }),
            Paints = ["#17181a", "#2a3b33", "#4a1f22", "#23303f", "#5a4a34", "#3b3f42"],
        },
        new("boxsedan", "Box sedan '28", "Old-timers", "sedan", "20s", new()
        {
            ["length"] = 3.95, ["width"] = 1.42, ["height"] = 1.84, ["wheelbase"] = 2.63, ["frontOverhang"] = 0.4, ["clearance"] = 0.43,
            ["wheelRadius"] = 0.375, ["tyreWidth"] = 0.115, ["shortDeck"] = true, ["screenBase"] = 0.78, ["screenRun"] = 0.07, ["rearBase"] = 0.42,
            ["rearRun"] = 0.05, ["pillarB"] = 0.1, ["doorLean"] = 0, ["noseY"] = 1.12, ["cowlY"] = 1.2, ["beltRearY"] = 1.2, ["tailY"] = 1.19,
            ["hoodArc"] = 0.1, ["charY"] = 1.02, ["charRise"] = 0, ["lampBottom"] = 0.8, ["lampTop"] = 1.05, ["bumperTop"] = 0.62, ["tailLampBottom"] = 0.7,
            ["tailLampTop"] = 0.95, ["rearBumperTop"] = 0.6, ["noseBow"] = 0.01, ["noseCorner"] = 0.06, ["noseLean"] = 0, ["noseRound"] = 0.02,
            ["tailLean"] = 0.02, ["tailRound"] = 0.03, ["tailCorner"] = 0.16, ["tailBow"] = 0.02, ["frontTaper"] = 0, ["rearTaper"] = 0,
            ["tumblehome"] = 0.05, ["railRound"] = 0.05, ["roofPeak"] = 0.5, ["shoulderIn"] = 0.02, ["sillTuck"] = 0.03, ["scallop"] = 0, ["crease"] = 40,
            ["sill"] = 0.08,
        })
        {
            Own = With(Twenties, new()
            {
                ["prow"] = 0.48, ["stern"] = 0.94, ["rearPane"] = 0.17, ["spare"] = "tail",
            }),
            Paints = ["#2a3b33", "#5a4a34", "#23303f", "#4a1f22", "#17181a", "#6a6a58"],
        },
        new("oldvan", "Delivery van '26", "Old-timers", "van", "20s", new()
        {
            ["length"] = 3.95, ["width"] = 1.42, ["height"] = 2.02, ["wheelbase"] = 2.63, ["frontOverhang"] = 0.4, ["clearance"] = 0.44,
            ["wheelRadius"] = 0.38, ["tyreWidth"] = 0.115, ["screenBase"] = 0.74, ["screenRun"] = 0.06, ["rearBase"] = 0.72, ["rearRun"] = 0.02,
            ["pillarB"] = 0.1, ["noseY"] = 1.12, ["cowlY"] = 1.2, ["beltRearY"] = 1.2, ["tailY"] = 1.2, ["hoodArc"] = 0.1, ["charY"] = 1.02,
            ["charRise"] = 0, ["lampBottom"] = 0.8, ["lampTop"] = 1.05, ["bumperTop"] = 0.62, ["tailLampBottom"] = 0.7, ["tailLampTop"] = 0.95,
            ["rearBumperTop"] = 0.6, ["noseBow"] = 0.01, ["noseCorner"] = 0.06, ["noseLean"] = 0, ["noseRound"] = 0.02, ["tailCorner"] = 0.07,
            ["frontTaper"] = 0, ["rearTaper"] = 0, ["tumblehome"] = 0.03, ["railRound"] = 0.05, ["roofPeak"] = 0.5, ["roofDropF"] = 0.03,
            ["roofDropR"] = 0.02, ["roofCrown"] = 0.05, ["shoulderIn"] = 0.01, ["sillTuck"] = 0.03, ["scallop"] = 0, ["crease"] = 40, ["sill"] = 0.08,
        })
        {
            Own = With(Twenties, new()
            {
                ["prow"] = 0.48, ["stern"] = 1,
            }),
            Paints = ["#2d5a3d", "#7a1f22", "#24476e", "#b98a22", "#17181a", "#5a3a2a"],
        },
        new("staketruck", "Stake truck '29", "Old-timers", "pickup", "20s", new()
        {
            ["length"] = 5, ["width"] = 1.42, ["height"] = 2.05, ["wheelbase"] = 3.3, ["frontOverhang"] = 0.42, ["clearance"] = 0.55, ["wheelRadius"] = 0.42,
            ["tyreWidth"] = 0.16, ["screenBase"] = 0.78, ["screenRun"] = 0.06, ["cab"] = 1.24, ["rearRun"] = 0.03, ["noseY"] = 1.24, ["cowlY"] = 1.32,
            ["beltRearY"] = 1.33, ["tailY"] = 1.3, ["hoodArc"] = 0.1, ["charY"] = 1.12, ["charRise"] = 0, ["lampBottom"] = 0.92, ["lampTop"] = 1.17,
            ["bumperTop"] = 0.74, ["noseBow"] = 0.01, ["noseCorner"] = 0.06, ["noseLean"] = 0, ["noseRound"] = 0.02, ["frontTaper"] = 0, ["rearTaper"] = 0,
            ["tumblehome"] = 0.04, ["railRound"] = 0.06, ["roofDropF"] = 0.03, ["roofDropR"] = 0.02, ["shoulderIn"] = 0.02, ["sillTuck"] = 0.03,
            ["scallop"] = 0, ["crease"] = 40, ["sill"] = 0.08,
        })
        {
            Own = With(Twenties, new()
            {
                ["radiator"] = false, ["bumper"] = "steel", ["prow"] = 0.48, ["stern"] = 1, ["stepY"] = 0.44, ["load"] = "planks", ["loadY"] = 0.92,
                ["loadH"] = 0.62, ["axles"] = 1, ["front"] = "none", ["drive"] = "rear",
            }),
            Paints = ["#2d5a3d", "#4a1f22", "#23303f", "#b98a22", "#3b3f42", "#5a3a2a"],
        },
        new("speedster", "Speedster '25", "Old-timers", "coupe", "20s", new()
        {
            ["length"] = 4.1, ["width"] = 1.2, ["height"] = 1.42, ["wheelbase"] = 2.75, ["frontOverhang"] = 0.4, ["clearance"] = 0.38,
            ["wheelRadius"] = 0.385, ["tyreWidth"] = 0.12, ["screenBase"] = 1.12, ["screenRun"] = 0.1, ["rearBase"] = 0.12, ["rearRun"] = 0.1,
            ["pillarB"] = -0.7, ["doorLean"] = 0, ["noseY"] = 1.02, ["cowlY"] = 1.08, ["beltRearY"] = 1.05, ["tailY"] = 0.8, ["hoodArc"] = 0.06,
            ["charY"] = 0.93, ["charRise"] = -0.02, ["lampBottom"] = 0.72, ["lampTop"] = 0.96, ["bumperTop"] = 0.54, ["tailLampBottom"] = 0.52,
            ["tailLampTop"] = 0.62, ["rearBumperTop"] = 0.5, ["noseBow"] = 0.03, ["noseCorner"] = 0.09, ["noseLean"] = 0.03, ["noseRound"] = 0.03,
            ["tailLean"] = 0.06, ["tailRound"] = 0.08, ["tailCorner"] = 0.12, ["tailBow"] = 0.05, ["frontTaper"] = 0, ["rearTaper"] = 0,
            ["tumblehome"] = 0.08, ["shoulderIn"] = 0.06, ["shoulderH"] = 0.06, ["sillTuck"] = 0.05, ["scallop"] = 0, ["crease"] = 46, ["sill"] = 0.07,
        })
        {
            Own = With(Twenties, new()
            {
                ["duo"] = "none", ["bumper"] = "none", ["rim"] = "wire", ["prow"] = 0.52, ["stern"] = 0.28, ["top"] = "open", ["foldedTop"] = false,
                ["wheelPaint"] = "#b9241c", ["seats"] = 2, ["stepY"] = 0.32,
            }),
            Paints = ["#8c1a1c", "#1f4a34", "#c9a227", "#23395a", "#d9d4c4", "#17181a"],
        },
        new("streetcoupe", "Street coupe '32", "Old-timers", "coupe", "30s", new()
        {
            ["length"] = 4.15, ["width"] = 1.44, ["height"] = 1.68, ["wheelbase"] = 2.7, ["frontOverhang"] = 0.46, ["clearance"] = 0.36,
            ["wheelRadius"] = 0.36, ["tyreWidth"] = 0.14, ["screenBase"] = 0.9, ["screenRun"] = 0.13, ["rearBase"] = -0.16, ["rearRun"] = 0.2,
            ["pillarB"] = -0.9, ["doorLean"] = 0, ["noseY"] = 1.06, ["cowlY"] = 1.14, ["beltRearY"] = 1.13, ["tailY"] = 0.98, ["hoodArc"] = 0.1,
            ["charY"] = 0.95, ["charRise"] = 0, ["lampBottom"] = 0.72, ["lampTop"] = 0.99, ["bumperTop"] = 0.52, ["tailLampBottom"] = 0.6,
            ["tailLampTop"] = 0.8, ["rearBumperTop"] = 0.5, ["noseBow"] = 0.02, ["noseCorner"] = 0.09, ["noseLean"] = 0.03, ["noseRound"] = 0.03,
            ["tailLean"] = 0.08, ["tailRound"] = 0.1, ["tailCorner"] = 0.2, ["tailBow"] = 0.05, ["frontTaper"] = 0, ["rearTaper"] = 0, ["tumblehome"] = 0.1,
            ["railRound"] = 0.09, ["roofPeak"] = 0.5, ["roofDropR"] = 0.05, ["shoulderIn"] = 0.03, ["sillTuck"] = 0.04, ["scallop"] = 0, ["sill"] = 0.08,
        })
        {
            Own = With(Thirties, new()
            {
                ["fender"] = "blade", ["radiator"] = true, ["prow"] = 0.5, ["stern"] = 0.8, ["rearPane"] = 0.1, ["blind"] = false,
                ["wheelPaint"] = "#b9241c", ["seats"] = 2,
            }),
            Paints = ["#17181a", "#6a1a1c", "#24476e", "#c79a2e", "#2a3b33", "#8a7f66"],
        },
        new("gangster", "Gangster sedan '34", "Old-timers", "sedan", "30s", new()
        {
            ["length"] = 4.85, ["width"] = 1.52, ["height"] = 1.72, ["wheelbase"] = 3.2, ["frontOverhang"] = 0.52, ["clearance"] = 0.36,
            ["wheelRadius"] = 0.37, ["tyreWidth"] = 0.155, ["shortDeck"] = true, ["screenBase"] = 1.12, ["screenRun"] = 0.17, ["rearBase"] = 0.3,
            ["rearRun"] = 0.36, ["pillarB"] = 0.16, ["doorLean"] = 0, ["noseY"] = 1.1, ["cowlY"] = 1.17, ["beltRearY"] = 1.15, ["tailY"] = 1.05,
            ["hoodArc"] = 0.1, ["charY"] = 0.98, ["charRise"] = 0, ["lampBottom"] = 0.72, ["lampTop"] = 1.02, ["bumperTop"] = 0.52, ["tailLampBottom"] = 0.6,
            ["tailLampTop"] = 0.8, ["rearBumperTop"] = 0.5, ["noseBow"] = 0.05, ["noseCorner"] = 0.12, ["noseLean"] = 0.1, ["noseRound"] = 0.04,
            ["tailLean"] = 0.06, ["tailRound"] = 0.07, ["tailCorner"] = 0.2, ["tailBow"] = 0.05, ["frontTaper"] = 0, ["rearTaper"] = 0,
            ["tumblehome"] = 0.12, ["railRound"] = 0.1, ["roofPeak"] = 0.45, ["roofDropF"] = 0.05, ["roofDropR"] = 0.08, ["shoulderIn"] = 0.035,
            ["sillTuck"] = 0.04, ["scallop"] = 0, ["sill"] = 0.08,
        })
        {
            Own = With(Thirties, new()
            {
                ["grilleBars"] = 12, ["prow"] = 0.42, ["stern"] = 0.82, ["spare"] = "fender", ["tyres"] = "white", ["rearPane"] = 0.15,
            }),
            Paints = ["#17181a", "#2b1518", "#1f2a3d", "#1f3a38", "#4a4438", "#5a5f62"],
        },
        new("kumpel", "Kumpel '35", "Old-timers", "city", "30s", new()
        {
            ["length"] = 3.65, ["width"] = 1.32, ["height"] = 1.56, ["wheelbase"] = 2.4, ["frontOverhang"] = 0.44, ["clearance"] = 0.31,
            ["wheelRadius"] = 0.325, ["tyreWidth"] = 0.115, ["shortDeck"] = true, ["screenBase"] = 0.7, ["screenRun"] = 0.16, ["rearBase"] = 0.28,
            ["rearRun"] = 0.24, ["pillarB"] = -0.5, ["doorLean"] = 0, ["noseY"] = 0.98, ["cowlY"] = 1.05, ["beltRearY"] = 1.03, ["tailY"] = 0.98,
            ["hoodArc"] = 0.1, ["charY"] = 0.86, ["charRise"] = 0, ["lampBottom"] = 0.64, ["lampTop"] = 0.91, ["bumperTop"] = 0.46,
            ["tailLampBottom"] = 0.55, ["tailLampTop"] = 0.7, ["rearBumperTop"] = 0.44, ["noseBow"] = 0.03, ["noseCorner"] = 0.09, ["noseLean"] = 0.08,
            ["noseRound"] = 0.04, ["tailLean"] = 0.06, ["tailRound"] = 0.07, ["tailCorner"] = 0.2, ["tailBow"] = 0.04, ["frontTaper"] = 0, ["rearTaper"] = 0,
            ["tumblehome"] = 0.09, ["railRound"] = 0.08, ["roofPeak"] = 0.45, ["roofDropF"] = 0.04, ["roofDropR"] = 0.06, ["shoulderIn"] = 0.03,
            ["sillTuck"] = 0.04, ["scallop"] = 0, ["sill"] = 0.07,
        })
        {
            Own = With(Thirties, new()
            {
                ["rim"] = "painted", ["prow"] = 0.46, ["stern"] = 0.85, ["rearPane"] = 0.12, ["paint2"] = "#17181a",
            }),
            Paints = ["#6a1f22", "#2d4a3a", "#24395a", "#8a7a58", "#17181a", "#6b7a80"],
        },
        new("grandroadster", "Grand roadster '36", "Old-timers", "coupe", "30s", new()
        {
            ["length"] = 5.2, ["width"] = 1.56, ["height"] = 1.5, ["wheelbase"] = 3.3, ["frontOverhang"] = 0.6, ["clearance"] = 0.32,
            ["wheelRadius"] = 0.385, ["tyreWidth"] = 0.17, ["screenBase"] = 1.62, ["screenRun"] = 0.2, ["rearBase"] = 0.1, ["rearRun"] = 0.24,
            ["pillarB"] = -0.95, ["doorLean"] = 0, ["noseY"] = 1.04, ["cowlY"] = 1.08, ["beltRearY"] = 1.03, ["tailY"] = 0.82, ["hoodArc"] = 0.06,
            ["charY"] = 0.92, ["charRise"] = -0.02, ["lampBottom"] = 0.68, ["lampTop"] = 0.96, ["bumperTop"] = 0.48, ["tailLampBottom"] = 0.55,
            ["tailLampTop"] = 0.7, ["rearBumperTop"] = 0.46, ["noseBow"] = 0.05, ["noseCorner"] = 0.11, ["noseLean"] = 0.1, ["noseRound"] = 0.03,
            ["tailLean"] = 0.16, ["tailRound"] = 0.14, ["tailCorner"] = 0.26, ["tailBow"] = 0.1, ["frontTaper"] = 0, ["rearTaper"] = 0,
            ["tumblehome"] = 0.16, ["shoulderIn"] = 0.05, ["shoulderH"] = 0.06, ["sillTuck"] = 0.05, ["scallop"] = 0, ["sill"] = 0.08,
        })
        {
            Own = With(Thirties, new()
            {
                ["duo"] = "none", ["prow"] = 0.4, ["stern"] = 0.6, ["top"] = "open", ["tyres"] = "white", ["seats"] = 2, ["wheelPaint"] = "#d3d6d8",
            }),
            Paints = ["#7a1518", "#e6dfcc", "#17181a", "#1f3a5a", "#1f4a3a", "#8b9196"],
        },
        new("streamliner", "Streamliner '37", "Old-timers", "sedan", "30s", new()
        {
            ["length"] = 4.9, ["width"] = 1.64, ["height"] = 1.66, ["wheelbase"] = 3.05, ["frontOverhang"] = 0.66, ["clearance"] = 0.31,
            ["wheelRadius"] = 0.36, ["tyreWidth"] = 0.165, ["shortDeck"] = true, ["screenBase"] = 0.86, ["screenRun"] = 0.36, ["rearBase"] = 0.28,
            ["rearRun"] = 0.72, ["pillarB"] = 0.14, ["doorLean"] = 0.04, ["noseY"] = 1.02, ["cowlY"] = 1.13, ["beltRearY"] = 1.1, ["tailY"] = 0.92,
            ["hoodArc"] = 0.22, ["charY"] = 0.94, ["charRise"] = -0.02, ["lampBottom"] = 0.64, ["lampTop"] = 0.92, ["bumperTop"] = 0.48,
            ["tailLampBottom"] = 0.55, ["tailLampTop"] = 0.7, ["rearBumperTop"] = 0.46, ["noseBow"] = 0.12, ["noseCorner"] = 0.22, ["noseLean"] = 0.12,
            ["noseRound"] = 0.14, ["tailLean"] = 0.07, ["tailRound"] = 0.06, ["tailCorner"] = 0.22, ["tailBow"] = 0.07, ["frontTaper"] = 0,
            ["rearTaper"] = 0, ["tumblehome"] = 0.17, ["railRound"] = 0.12, ["roofPeak"] = 0.4, ["roofDropF"] = 0.06, ["roofDropR"] = 0.12,
            ["shoulderIn"] = 0.05, ["shoulderH"] = 0.06, ["sillTuck"] = 0.05, ["scallop"] = 0, ["sill"] = 0.08,
        })
        {
            Own = With(Thirties, new()
            {
                ["duo"] = "none", ["lampInner"] = 0.5, ["grilleBars"] = 11, ["rim"] = "hubcap", ["prow"] = 0.52, ["stern"] = 0.62, ["lampOn"] = "fender",
                ["lampPaint"] = true, ["splitScreen"] = true, ["rearPane"] = 0.12,
            }),
            Paints = ["#4b5f66", "#6a1f22", "#2a2c2e", "#8a7f66", "#2d4a3a", "#b9b29c"],
        },
        new("farmpickup", "Farm pickup '38", "Old-timers", "pickup", "30s", new()
        {
            ["length"] = 4.7, ["width"] = 1.5, ["height"] = 1.78, ["wheelbase"] = 2.95, ["frontOverhang"] = 0.56, ["clearance"] = 0.42,
            ["wheelRadius"] = 0.38, ["tyreWidth"] = 0.165, ["screenBase"] = 0.86, ["screenRun"] = 0.17, ["cab"] = 1.24, ["rearRun"] = 0.07, ["noseY"] = 1.1,
            ["cowlY"] = 1.18, ["beltRearY"] = 1.18, ["tailY"] = 1.15, ["hoodArc"] = 0.14, ["charY"] = 0.98, ["charRise"] = 0, ["lampBottom"] = 0.74,
            ["lampTop"] = 1.02, ["bumperTop"] = 0.56, ["noseBow"] = 0.06, ["noseCorner"] = 0.13, ["noseLean"] = 0.09, ["noseRound"] = 0.07,
            ["frontTaper"] = 0, ["rearTaper"] = 0, ["tumblehome"] = 0.12, ["railRound"] = 0.1, ["roofDropF"] = 0.05, ["roofDropR"] = 0.05,
            ["roofCrown"] = 0.05, ["shoulderIn"] = 0.035, ["sillTuck"] = 0.04, ["scallop"] = 0, ["sill"] = 0.08,
        })
        {
            Own = With(Thirties, new()
            {
                ["rim"] = "painted", ["prow"] = 0.46, ["stern"] = 1, ["stepY"] = 0.36, ["load"] = "express", ["loadY"] = 0.72, ["loadH"] = 0.46,
                ["axles"] = 1, ["front"] = "none", ["drive"] = "rear",
            }),
            Paints = ["#2f4a35", "#7a1f22", "#2c3d4c", "#a8752a", "#56666c", "#17181a"],
        },
        new("fincruiser", "Fin cruiser '59", "Old-timers", "coupe", "50s", new()
        {
            ["length"] = 5.72, ["width"] = 2.04, ["height"] = 1.4, ["wheelbase"] = 3.3, ["frontOverhang"] = 0.94, ["clearance"] = 0.19,
            ["wheelRadius"] = 0.36, ["tyreWidth"] = 0.2, ["screenBase"] = 0.78, ["screenRun"] = 0.52, ["rearBase"] = 0.3, ["rearRun"] = 0.66,
            ["pillarB"] = -0.42, ["noseY"] = 0.9, ["cowlY"] = 0.97, ["beltRearY"] = 0.98, ["tailY"] = 0.91, ["hoodArc"] = 0.22, ["charY"] = 0.78,
            ["charRise"] = 0, ["lampBottom"] = 0.64, ["lampTop"] = 0.8, ["bumperTop"] = 0.55, ["tailLampBottom"] = 0.54, ["tailLampTop"] = 0.68,
            ["rearBumperTop"] = 0.5, ["noseBow"] = 0.09, ["tailBow"] = 0.05, ["noseCorner"] = 0.13, ["tailCorner"] = 0.075, ["noseLean"] = -0.01,
            ["noseRound"] = 0.02, ["tailLean"] = 0.05, ["tailRound"] = 0.02, ["noseDip"] = 0.03, ["frontTaper"] = 0.03, ["rearTaper"] = 0.04,
            ["tumblehome"] = 0.27, ["roofPeak"] = 0.42, ["roofDropF"] = 0.03, ["roofDropR"] = 0.05, ["screenBow"] = 0.26, ["rearBow"] = 0.2,
            ["shoulderIn"] = 0.05, ["fin"] = 0.33,
        })
        {
            Own = new()
            {
                ["hood"] = "spine", ["lamps"] = "twin", ["lampInner"] = 0.6, ["grille"] = "mesh", ["brightGrille"] = true, ["grilleBars"] = 8,
                ["bumper"] = "blade", ["bullets"] = true, ["rim"] = "hubcap", ["tyres"] = "white", ["trim"] = "Chrome", ["spear"] = "spear",
                ["skirts"] = "covers", ["tailLampInner"] = 0.62, ["rubStrip"] = false, ["handle"] = "chrome", ["exhaust"] = 2,
            },
            Paints = ["#c9677a", "#5fa8a6", "#1a1b1d", "#e8dcc0", "#8c1a24", "#7fa9c9"],
        },
        new("boulevard", "Boulevard convertible '57", "Old-timers", "coupe", "50s", new()
        {
            ["length"] = 5.1, ["width"] = 1.9, ["height"] = 1.42, ["wheelbase"] = 2.92, ["frontOverhang"] = 0.88, ["clearance"] = 0.19,
            ["wheelRadius"] = 0.35, ["tyreWidth"] = 0.185, ["screenBase"] = 0.72, ["screenRun"] = 0.44, ["rearBase"] = 0.2, ["rearRun"] = 0.4,
            ["pillarB"] = -0.42, ["noseY"] = 0.93, ["cowlY"] = 0.99, ["beltRearY"] = 0.98, ["tailY"] = 0.9, ["hoodArc"] = 0.2, ["charY"] = 0.82,
            ["charRise"] = 0, ["lampBottom"] = 0.68, ["lampTop"] = 0.88, ["bumperTop"] = 0.56, ["tailLampBottom"] = 0.58, ["tailLampTop"] = 0.72,
            ["rearBumperTop"] = 0.52, ["noseBow"] = 0.06, ["tailBow"] = 0.05, ["noseCorner"] = 0.13, ["tailCorner"] = 0.09, ["noseLean"] = -0.01,
            ["noseRound"] = 0.03, ["tailLean"] = 0.05, ["tailRound"] = 0.03, ["noseDip"] = 0.05, ["frontTaper"] = 0.03, ["rearTaper"] = 0.04,
            ["tumblehome"] = 0.22, ["screenBow"] = 0.22, ["shoulderIn"] = 0.05, ["fin"] = 0.17,
        })
        {
            Own = new()
            {
                ["top"] = "open", ["cover"] = "cloth", ["leather"] = "cream", ["hood"] = "spine", ["lamps"] = "hooded", ["lampInner"] = 0.74,
                ["grille"] = "big", ["brightGrille"] = true, ["grilleBars"] = 6, ["bumper"] = "blade", ["bullets"] = true, ["rim"] = "hubcap",
                ["tyres"] = "white", ["trim"] = "Chrome", ["duo"] = "flash", ["paint2"] = "#f0e8d4", ["tailLampInner"] = 0.62, ["rubStrip"] = false,
                ["handle"] = "chrome", ["exhaust"] = 2,
            },
            Paints = ["#4fb0ac", "#b3262a", "#1a1b1d", "#d9a441", "#e58f8a", "#3f6fa0"],
        },
        new("jukebox", "Jukebox sedan '55", "Old-timers", "sedan", "50s", new()
        {
            ["length"] = 4.98, ["width"] = 1.88, ["height"] = 1.54, ["wheelbase"] = 2.92, ["frontOverhang"] = 0.84, ["clearance"] = 0.2,
            ["wheelRadius"] = 0.35, ["tyreWidth"] = 0.18, ["screenBase"] = 0.66, ["screenRun"] = 0.46, ["rearBase"] = 0.24, ["rearRun"] = 0.48,
            ["noseY"] = 0.95, ["cowlY"] = 1.02, ["beltRearY"] = 1.03, ["tailY"] = 0.96, ["hoodArc"] = 0.2, ["charY"] = 0.84, ["charRise"] = 0,
            ["lampBottom"] = 0.7, ["lampTop"] = 0.9, ["bumperTop"] = 0.57, ["tailLampBottom"] = 0.62, ["tailLampTop"] = 0.76, ["rearBumperTop"] = 0.55,
            ["noseBow"] = 0.06, ["tailBow"] = 0.05, ["noseCorner"] = 0.15, ["tailCorner"] = 0.1, ["noseLean"] = 0, ["noseRound"] = 0.03, ["tailLean"] = 0.05,
            ["tailRound"] = 0.03, ["noseDip"] = 0.05, ["frontTaper"] = 0.03, ["rearTaper"] = 0.04, ["tumblehome"] = 0.23, ["roofPeak"] = 0.45,
            ["roofDropF"] = 0.04, ["roofDropR"] = 0.05, ["roofCrown"] = 0.045, ["railRound"] = 0.07, ["screenBow"] = 0.2, ["shoulderIn"] = 0.05,
            ["fin"] = 0.07,
        })
        {
            Own = new()
            {
                ["hood"] = "spine", ["lamps"] = "hooded", ["lampInner"] = 0.74, ["grille"] = "big", ["brightGrille"] = true, ["grilleBars"] = 5,
                ["bumper"] = "blade", ["rim"] = "hubcap", ["tyres"] = "white", ["trim"] = "Chrome", ["duo"] = "belt", ["paint2"] = "#efe6cf",
                ["spear"] = "spear", ["tailLampInner"] = 0.62, ["rubStrip"] = false, ["handle"] = "chrome",
            },
            Paints = ["#5fa8a6", "#c9584c", "#7fa9c9", "#9cc2a8", "#1a1b1d", "#b98a4a"],
        },
        new("roadster50", "Two-seat roadster '56", "Old-timers", "coupe", "50s", new()
        {
            ["length"] = 4.3, ["width"] = 1.76, ["height"] = 1.26, ["wheelbase"] = 2.56, ["frontOverhang"] = 0.8, ["clearance"] = 0.18,
            ["wheelRadius"] = 0.335, ["tyreWidth"] = 0.17, ["screenBase"] = 0.92, ["screenRun"] = 0.32, ["rearBase"] = 0.04, ["rearRun"] = 0.24,
            ["pillarB"] = -0.72, ["noseY"] = 0.82, ["cowlY"] = 0.88, ["beltRearY"] = 0.87, ["tailY"] = 0.76, ["wedge"] = 0.04, ["hoodArc"] = 0.26,
            ["charY"] = 0.73, ["charRise"] = -0.02, ["lampBottom"] = 0.6, ["lampTop"] = 0.77, ["bumperTop"] = 0.47, ["tailLampBottom"] = 0.52,
            ["tailLampTop"] = 0.64, ["rearBumperTop"] = 0.46, ["noseBow"] = 0.13, ["tailBow"] = 0.1, ["noseCorner"] = 0.22, ["tailCorner"] = 0.24,
            ["noseLean"] = 0.03, ["noseRound"] = 0.05, ["tailLean"] = 0.08, ["tailRound"] = 0.05, ["noseDip"] = 0.07, ["frontTaper"] = 0.07,
            ["rearTaper"] = 0.09, ["tumblehome"] = 0.24, ["screenBow"] = 0.24, ["shoulderIn"] = 0.075, ["shoulderH"] = 0.075,
        })
        {
            Own = new()
            {
                ["top"] = "open", ["cover"] = "lid", ["leather"] = "red", ["hood"] = "raised", ["lamps"] = "hooded", ["lampInner"] = 0.74,
                ["grille"] = "slots", ["grilleBars"] = 11, ["bumper"] = "blade", ["rim"] = "wire", ["wheelPaint"] = "#d3d6d8", ["tyres"] = "white",
                ["trim"] = "Chrome", ["duo"] = "none", ["seats"] = 2, ["tailLampInner"] = 0.68, ["rubStrip"] = false, ["handle"] = "chrome", ["exhaust"] = 2,
            },
            Paints = ["#e9e4d4", "#a3171b", "#1f4a3a", "#7fa9c9", "#1a1b1d", "#c9b27a"],
        },
        new("stoleczna", "Stołeczna '54", "Old-timers", "sedan", "50s", new()
        {
            ["length"] = 4.67, ["width"] = 1.7, ["height"] = 1.6, ["wheelbase"] = 2.7, ["frontOverhang"] = 0.78, ["clearance"] = 0.22,
            ["wheelRadius"] = 0.35, ["tyreWidth"] = 0.17, ["shortDeck"] = false, ["screenBase"] = 0.62, ["screenRun"] = 0.4, ["rearBase"] = 0.62,
            ["rearRun"] = 1.12, ["pillarB"] = -0.02, ["noseY"] = 0.98, ["cowlY"] = 1.05, ["beltRearY"] = 1.03, ["tailY"] = 0.88, ["hoodArc"] = 0.24,
            ["charY"] = 0.85, ["charRise"] = -0.04, ["lampBottom"] = 0.68, ["lampTop"] = 0.88, ["bumperTop"] = 0.53, ["tailLampBottom"] = 0.58,
            ["tailLampTop"] = 0.7, ["rearBumperTop"] = 0.5, ["noseBow"] = 0.11, ["tailBow"] = 0.07, ["noseCorner"] = 0.22, ["tailCorner"] = 0.2,
            ["noseLean"] = 0.03, ["noseRound"] = 0.07, ["tailLean"] = 0.07, ["tailRound"] = 0.05, ["noseDip"] = 0.03, ["tumblehome"] = 0.2,
            ["roofPeak"] = 0.34, ["roofDropF"] = 0.05, ["roofDropR"] = 0.1, ["roofCrown"] = 0.05, ["railRound"] = 0.1, ["shoulderIn"] = 0.06,
            ["shoulderH"] = 0.07, ["frontTaper"] = 0.07, ["rearTaper"] = 0.09, ["screenBow"] = 0.12,
        })
        {
            Own = new()
            {
                ["hood"] = "spine", ["lamps"] = "hooded", ["lampInner"] = 0.76, ["grille"] = "big", ["brightGrille"] = true, ["grilleBars"] = 5,
                ["bumper"] = "blade", ["rim"] = "hubcap", ["trim"] = "Chrome", ["splitScreen"] = true, ["rearPane"] = 0.15, ["tailLampInner"] = 0.72,
                ["rubStrip"] = false, ["handle"] = "chrome", ["crease"] = 48, ["softGlass"] = 0.06,
            },
            Paints = ["#b9b094", "#5f7482", "#4f6b52", "#1c1d1f", "#7a2a24", "#8d8a80"],
        },
        new("biedronka", "Biedronka '53", "Old-timers", "city", "50s", new()
        {
            ["length"] = 4.04, ["width"] = 1.54, ["height"] = 1.53, ["wheelbase"] = 2.4, ["frontOverhang"] = 0.74, ["clearance"] = 0.23,
            ["wheelRadius"] = 0.33, ["tyreWidth"] = 0.145, ["noseDip"] = -0.015, ["round"] = 1, ["shortDeck"] = false, ["screenBase"] = 0.62,
            ["screenRun"] = 0.2, ["rearBase"] = 0.2, ["rearRun"] = 0.6, ["pillarB"] = -0.44, ["doorLean"] = 0, ["noseY"] = 0.72, ["cowlY"] = 0.97,
            ["beltRearY"] = 0.95, ["tailY"] = 0.62, ["hoodArc"] = 0.3, ["charY"] = 0.8, ["charRise"] = -0.06, ["lampBottom"] = 0.48, ["lampTop"] = 0.64,
            ["bumperTop"] = 0.38, ["tailLampBottom"] = 0.44, ["tailLampTop"] = 0.55, ["rearBumperTop"] = 0.38, ["noseBow"] = 0.16, ["noseCorner"] = 0.3,
            ["noseLean"] = 0.12, ["noseRound"] = 0.16, ["hoodCrown"] = 0.13, ["hoodDome"] = 0, ["deckCrown"] = 0.17, ["tailLean"] = 0.05,
            ["tailRound"] = 0.07, ["tailCorner"] = 0.26, ["tailBow"] = 0.1, ["frontTaper"] = 0, ["rearTaper"] = 0, ["tumblehome"] = 0.2,
            ["railRound"] = 0.13, ["roofCrown"] = 0.075, ["roofPeak"] = 0.36, ["roofDropF"] = 0.07, ["roofDropR"] = 0.13, ["roofTaper"] = 0.08,
            ["screenBow"] = 0.08, ["rearBow"] = 0.1, ["shoulderIn"] = 0.06, ["shoulderH"] = 0.09, ["sillTuck"] = 0.05, ["scallop"] = 0, ["sill"] = 0.08,
        })
        {
            Own = With(Thirties, new()
            {
                ["duo"] = "none", ["grille"] = "none", ["hood"] = "spine", ["rim"] = "hubcap", ["prow"] = 0.62, ["stern"] = 0.7, ["lampOn"] = "fender",
                ["lampPaint"] = true, ["engineAt"] = "rear", ["drive"] = "rear", ["rearPane"] = 0.07, ["longQuarter"] = true, ["louvres"] = true,
                ["softGlass"] = 0.07, ["crease"] = 60,
            }),
            Paints = ["#a3281f", "#7fa3b0", "#d8d2bd", "#4f7a5c", "#1c1d1f", "#5f7482"],
        },
        new("babelek", "Bąbelek '57", "Old-timers", "city", "50s", new()
        {
            ["length"] = 2.96, ["width"] = 1.38, ["height"] = 1.36, ["wheelbase"] = 1.82, ["frontOverhang"] = 0.56, ["clearance"] = 0.18,
            ["wheelRadius"] = 0.235, ["tyreWidth"] = 0.12, ["noseDip"] = -0.015, ["round"] = 1, ["shortDeck"] = false, ["screenBase"] = 0.3,
            ["screenRun"] = 0.36, ["rearBase"] = 0.08, ["rearRun"] = 0.36, ["pillarB"] = -0.36, ["doorLean"] = 0, ["noseY"] = 0.72, ["cowlY"] = 0.86,
            ["beltRearY"] = 0.86, ["tailY"] = 0.64, ["hoodArc"] = 0.34, ["charY"] = 0.66, ["charRise"] = -0.02, ["lampBottom"] = 0.48, ["lampTop"] = 0.65,
            ["bumperTop"] = 0.34, ["tailLampBottom"] = 0.44, ["tailLampTop"] = 0.55, ["rearBumperTop"] = 0.34, ["noseBow"] = 0.1, ["noseCorner"] = 0.22,
            ["noseLean"] = 0.05, ["noseRound"] = 0.08, ["hoodCrown"] = 0.055, ["deckCrown"] = 0.09, ["tailLean"] = 0.05, ["tailRound"] = 0.07,
            ["tailCorner"] = 0.2, ["tailBow"] = 0.06, ["frontTaper"] = 0.06, ["rearTaper"] = 0.06, ["tumblehome"] = 0.17, ["railRound"] = 0.12,
            ["roofCrown"] = 0.065, ["roofPeak"] = 0.42, ["roofDropF"] = 0.05, ["roofDropR"] = 0.08, ["roofTaper"] = 0.07, ["screenBow"] = 0.14,
            ["rearBow"] = 0.07, ["shoulderIn"] = 0.06, ["shoulderH"] = 0.08, ["scallop"] = 0,
        })
        {
            Own = new()
            {
                ["archSquare"] = 2, ["hood"] = "none", ["cowl"] = "none", ["lamps"] = "round", ["lampRing"] = "Chrome", ["lampInner"] = 0.62,
                ["grille"] = "none", ["bumper"] = "blade", ["rim"] = "hubcap", ["trim"] = "Chrome", ["tyres"] = "white", ["duo"] = "belt",
                ["paint2"] = "#efe6cf", ["top"] = "canvas", ["engineAt"] = "rear", ["drive"] = "rear", ["louvres"] = true, ["longQuarter"] = true,
                ["rubStrip"] = false, ["handle"] = "chrome", ["seats"] = 2, ["tails"] = "button", ["softGlass"] = 0.06, ["crease"] = 60,
                ["charSharp"] = false, ["tailLampInner"] = 0.7,
            },
            Paints = ["#8fc0b4", "#d98a6a", "#7fa9c9", "#c9a441", "#a3281f", "#d8d2bd"],
        },
        new("roundpickup", "Round pickup '54", "Old-timers", "pickup", "50s", new()
        {
            ["length"] = 4.85, ["width"] = 1.68, ["height"] = 1.84, ["wheelbase"] = 2.95, ["frontOverhang"] = 0.72, ["clearance"] = 0.36,
            ["wheelRadius"] = 0.375, ["tyreWidth"] = 0.18, ["screenBase"] = 0.78, ["screenRun"] = 0.24, ["cab"] = 1.3, ["rearRun"] = 0.09, ["noseY"] = 1.12,
            ["cowlY"] = 1.22, ["beltRearY"] = 1.22, ["tailY"] = 1.18, ["hoodArc"] = 0.3, ["charY"] = 1, ["charRise"] = 0, ["lampBottom"] = 0.72,
            ["lampTop"] = 0.92, ["bumperTop"] = 0.6, ["noseBow"] = 0.1, ["noseCorner"] = 0.2, ["noseLean"] = 0.05, ["noseRound"] = 0.11,
            ["hoodCrown"] = 0.06, ["frontTaper"] = 0, ["rearTaper"] = 0, ["tumblehome"] = 0.15, ["railRound"] = 0.13, ["roofDropF"] = 0.06,
            ["roofDropR"] = 0.06, ["roofCrown"] = 0.06, ["screenBow"] = 0.14, ["shoulderIn"] = 0.05, ["shoulderH"] = 0.07, ["sillTuck"] = 0.04,
            ["scallop"] = 0, ["sill"] = 0.08,
        })
        {
            Own = With(Thirties, new()
            {
                ["duo"] = "none", ["grille"] = "big", ["grilleBars"] = 5, ["hood"] = "spine", ["rim"] = "hubcap", ["brightGrille"] = true, ["prow"] = 0.68,
                ["stern"] = 1, ["lampOn"] = "fender", ["lampPaint"] = true, ["stepY"] = 0.36, ["load"] = "express", ["loadY"] = 0.72, ["loadH"] = 0.46,
                ["axles"] = 1, ["front"] = "none", ["tyres"] = "white", ["drive"] = "rear", ["softGlass"] = 0.05,
            }),
            Paints = ["#5fa8a6", "#a3281f", "#d8c9a0", "#4f7a5c", "#5f7f9c", "#1c1d1f"],
        },
        new("roundvan", "Split-window bus '56", "Old-timers", "van", "50s", new()
        {
            ["length"] = 4.28, ["width"] = 1.75, ["height"] = 1.94, ["wheelbase"] = 2.4, ["frontOverhang"] = 0.94, ["clearance"] = 0.24,
            ["wheelRadius"] = 0.335, ["tyreWidth"] = 0.165, ["forward"] = true, ["screenBase"] = -0.44, ["screenRun"] = 0.26, ["rearBase"] = 0.8,
            ["rearRun"] = 0.12, ["pillarB"] = 0.34, ["noseY"] = 1.1, ["cowlY"] = 1.17, ["beltRearY"] = 1.17, ["tailY"] = 1.15, ["charY"] = 0.98,
            ["charRise"] = 0, ["lampBottom"] = 0.68, ["lampTop"] = 0.9, ["bumperTop"] = 0.48, ["tailLampBottom"] = 0.72, ["tailLampTop"] = 0.88,
            ["rearBumperTop"] = 0.46, ["noseLean"] = 0.05, ["noseRound"] = 0.06, ["noseBow"] = 0.2, ["noseCorner"] = 0.3, ["tailCorner"] = 0.2,
            ["tailBow"] = 0.06, ["tailRound"] = 0.03, ["tumblehome"] = 0.14, ["railRound"] = 0.12, ["roofCrown"] = 0.07, ["roofDropF"] = 0.06,
            ["roofDropR"] = 0.04, ["screenBow"] = 0.2, ["shoulderIn"] = 0.045, ["shoulderH"] = 0.05, ["softGlass"] = 0.06, ["pillarW"] = 0.05,
        })
        {
            Own = new()
            {
                ["lamps"] = "round", ["lampRing"] = "Chrome", ["lampInner"] = 0.72, ["grille"] = "none", ["bumper"] = "blade", ["bumperPaint"] = false,
                ["rim"] = "hubcap", ["trim"] = "Chrome", ["glazed"] = true, ["duo"] = "belt", ["paint2"] = "#efe6cf", ["splitScreen"] = true,
                ["engineAt"] = "rear", ["drive"] = "rear", ["rubStrip"] = false, ["cladding"] = false, ["archSquare"] = 2, ["crease"] = 48,
                ["mirror"] = "round", ["handle"] = "chrome", ["gutter"] = "Paint2", ["exhaust"] = 1,
            },
            Paints = ["#a3352a", "#4f8f8c", "#5f7f9c", "#7d8c54", "#c9973a", "#8c9499"],
        },
        new("longnose", "Long-nose tractor", "Big rigs", "pickup", "80s", new()
        {
            ["length"] = 8.75, ["width"] = 2.02, ["height"] = 2.74, ["wheelbase"] = 6.7, ["frontOverhang"] = 1, ["clearance"] = 0.52, ["wheelRadius"] = 0.51,
            ["tyreWidth"] = 0.27, ["screenBase"] = 1, ["screenRun"] = 0.15, ["cab"] = 1.55, ["rearRun"] = 0.03, ["noseY"] = 1.84, ["cowlY"] = 1.92,
            ["beltRearY"] = 1.92, ["tailY"] = 1.8, ["charY"] = 1.56, ["charRise"] = 0, ["lampBottom"] = 1.14, ["lampTop"] = 1.34, ["bumperTop"] = 0.84,
            ["tailLampBottom"] = 1, ["tailLampTop"] = 1.2, ["rearBumperTop"] = 0.84, ["hoodArc"] = 0.1, ["noseBow"] = 0.03, ["noseCorner"] = 0.09,
            ["noseLean"] = 0, ["noseRound"] = 0.01, ["frontTaper"] = 0.14, ["rearTaper"] = 0, ["tumblehome"] = 0.1, ["archGap"] = 0.09, ["sill"] = 0.12,
            ["beltLedge"] = 0.01, ["sleeper"] = 1.6, ["trailerL"] = 14.6, ["us"] = true, ["paint2"] = "#d7d8d4",
        })
        {
            Own = new()
            {
                ["hood"] = "spine", ["lamps"] = "twin", ["lampInner"] = 0.66, ["grille"] = "big", ["brightGrille"] = true, ["grilleBars"] = 7,
                ["bumper"] = "blade", ["rim"] = "steel", ["wings"] = "bolted", ["wheelInset"] = -0.17, ["trim"] = "Chrome", ["rubStrip"] = false,
                ["cladding"] = false, ["flareFront"] = 0, ["flareRear"] = 0, ["splitScreen"] = true, ["mirror"] = "box", ["handle"] = "chrome",
                ["load"] = "fifth", ["loadW"] = 2.5, ["loadY"] = 1, ["axles"] = 2, ["twin"] = true, ["archSquare"] = 2.6, ["fuel"] = "twin",
                ["stack"] = "twin", ["visor"] = "visor", ["front"] = "tall", ["quarter"] = true, ["dress"] = "chrome", ["trailer"] = "none",
                ["drive"] = "rear",
            },
            Paints = ["#7a1a1c", "#1f3f73", "#17181a", "#c9781e", "#2f5a3c", "#4a2a5c"],
        },
        new("highway", "Highway tractor", "Big rigs", null, "2000s", new()
        {
            ["length"] = 8.25, ["height"] = 2.8, ["wheelbase"] = 6.25, ["frontOverhang"] = 1.12, ["clearance"] = 0.44, ["screenBase"] = 0.72,
            ["screenRun"] = 0.42, ["cab"] = 1.62, ["noseY"] = 1.5, ["cowlY"] = 1.86, ["beltRearY"] = 1.9, ["charY"] = 1.4, ["lampBottom"] = 0.98,
            ["lampTop"] = 1.22, ["bumperTop"] = 0.8, ["hoodArc"] = 0.32, ["noseBow"] = 0.14, ["noseCorner"] = 0.3, ["noseLean"] = 0.12, ["noseRound"] = 0.05,
            ["frontTaper"] = 0.1, ["tumblehome"] = 0.13, ["width"] = 2.3, ["archGap"] = 0.07, ["sleeper"] = 1.75, ["tallSleeper"] = 1.05,
        })
        {
            Like = "longnose",
            Own = new()
            {
                ["hood"] = "creases", ["lamps"] = "swept", ["lampInner"] = 0.62, ["lampWrap"] = 1, ["grille"] = "big", ["grilleBars"] = 6,
                ["bumper"] = "body", ["rim"] = "steel", ["wings"] = "none", ["wheelInset"] = 0.02, ["splitScreen"] = false, ["flareFront"] = 0.02,
                ["trim"] = "Chrome", ["mirror"] = "pod", ["handle"] = "body", ["visor"] = "none", ["front"] = "none", ["stack"] = "none", ["fuel"] = "twin",
                ["dress"] = "lamps", ["quarter"] = false,
            },
            Paints = ["#d7d8d4", "#23406e", "#8f1d1f", "#2a2c2f", "#3f6b4a", "#c98a1e"],
        },
        new("eurotractor", "Euro tractor 4×2", "Big rigs", null, "2000s", new()
        {
            ["length"] = 5.95, ["wheelbase"] = 3.75, ["height"] = 3.16, ["frontOverhang"] = 1.36, ["cab"] = 2.36, ["clearance"] = 0.48, ["charY"] = 1.42,
            ["wheelRadius"] = 0.51, ["tyreWidth"] = 0.3, ["sleeper"] = 0, ["trailerL"] = 13.6, ["us"] = false, ["paint2"] = "#e4e2da",
        })
        {
            Like = "containertruck",
            Own = new()
            {
                ["load"] = "fifth", ["cargo"] = "none", ["loadY"] = 1, ["loadW"] = 2.46, ["axles"] = 1, ["twin"] = true, ["tyreWidth"] = 0.27,
                ["lamps"] = "swept", ["topper"] = "deflector", ["fuel"] = "twin", ["stack"] = "none", ["trailer"] = "none", ["drive"] = "rear",
            },
            Paints = ["#23406e", "#c25a1c", "#d7d8d4", "#8f1d1f", "#2f6b4a", "#d8a516"],
        },
        new("tur", "Tur '75", "Big rigs", null, "70s", new()
        {
            ["length"] = 6, ["wheelbase"] = 3.7, ["height"] = 2.78, ["frontOverhang"] = 1.3, ["screenBase"] = -0.82, ["screenRun"] = 0.2, ["cab"] = 2.2,
            ["clearance"] = 0.52, ["wheelRadius"] = 0.51, ["noseY"] = 1.56, ["cowlY"] = 1.64, ["beltRearY"] = 1.64, ["tailY"] = 1.64, ["charY"] = 1.32,
            ["lampBottom"] = 0.94, ["lampTop"] = 1.16, ["bumperTop"] = 0.76, ["noseBow"] = 0.09, ["noseCorner"] = 0.24, ["tumblehome"] = 0.16,
            ["railRound"] = 0.1, ["trailerL"] = 11.2, ["us"] = false, ["paint2"] = "#8b8f78",
        })
        {
            Like = "dumper",
            Own = new()
            {
                ["load"] = "fifth", ["cargo"] = "none", ["loadY"] = 1, ["loadW"] = 2.44, ["axles"] = 1, ["twin"] = true, ["tyreWidth"] = 0.27,
                ["lamps"] = "round", ["lampInner"] = 0.7, ["grille"] = "bars", ["grilleBars"] = 8, ["bumper"] = "steel", ["trim"] = "Trim",
                ["mirror"] = "round", ["front"] = "ribs", ["splitScreen"] = true, ["topper"] = "none", ["fuel"] = "round", ["locker"] = "one",
                ["stack"] = "none", ["gear"] = "spare", ["trailer"] = "none", ["drive"] = "rear",
            },
            Paints = ["#c9862a", "#4f7a8c", "#a8431f", "#6f7f3c", "#d9d4c4", "#3c5a49"],
        },
        new("eighteen", "Eighteen-wheeler", "Big rigs", null, null)
        {
            Like = "longnose",
            Own = new()
            {
                ["trailer"] = "box",
            },
            Paints = ["#1f3f73", "#7a1a1c", "#17181a", "#2f5a3c", "#c9781e", "#4a2a5c"],
        },
        new("eurorig", "Euro rig", "Big rigs", null, null, new()
        {
            ["paint2"] = "#2f6b8c",
        })
        {
            Like = "eurotractor",
            Own = new()
            {
                ["trailer"] = "curtain",
            },
            Paints = ["#d7d8d4", "#c25a1c", "#23406e", "#8f1d1f", "#2f6b4a", "#d8a516"],
        },
        new("kropla", "Kropla '50", "Old-timers", "city", "50s", new()
        {
            ["length"] = 4, ["width"] = 1.6, ["height"] = 1.44, ["wheelbase"] = 2.48, ["frontOverhang"] = 0.76, ["clearance"] = 0.2, ["wheelRadius"] = 0.31,
            ["tyreWidth"] = 0.15, ["noseDip"] = -0.015, ["round"] = 1.1, ["shortDeck"] = false, ["screenBase"] = 0.68, ["screenRun"] = 0.36,
            ["rearBase"] = 0.16, ["rearRun"] = 0.72, ["pillarB"] = -0.42, ["doorLean"] = 0, ["noseY"] = 0.72, ["cowlY"] = 0.93, ["beltRearY"] = 0.92,
            ["tailY"] = 0.62, ["hoodArc"] = 0.4, ["charY"] = 0.72, ["charRise"] = -0.06, ["lampBottom"] = 0.5, ["lampTop"] = 0.68, ["bumperTop"] = 0.38,
            ["tailLampBottom"] = 0.46, ["tailLampTop"] = 0.58, ["rearBumperTop"] = 0.38, ["noseBow"] = 0.16, ["noseCorner"] = 0.3, ["noseLean"] = 0.05,
            ["noseRound"] = 0.08, ["hoodCrown"] = 0.07, ["deckCrown"] = 0.13, ["tailLean"] = 0.06, ["tailRound"] = 0.08, ["tailCorner"] = 0.24,
            ["tailBow"] = 0.1, ["frontTaper"] = 0.06, ["rearTaper"] = 0.12, ["tumblehome"] = 0.2, ["railRound"] = 0.13, ["roofCrown"] = 0.07,
            ["roofPeak"] = 0.3, ["roofDropF"] = 0.05, ["roofDropR"] = 0.13, ["roofTaper"] = 0.1, ["screenBow"] = 0.16, ["rearBow"] = 0.1,
            ["shoulderIn"] = 0.06, ["shoulderH"] = 0.09, ["sillTuck"] = 0.05, ["scallop"] = 0,
        })
        {
            Own = new()
            {
                ["archSquare"] = 2, ["hood"] = "none", ["cowl"] = "none", ["lamps"] = "round", ["lampRing"] = "Chrome", ["lampInner"] = 0.62,
                ["grille"] = "slats", ["bumper"] = "blade", ["rim"] = "hubcap", ["trim"] = "Chrome", ["rubStrip"] = false, ["handle"] = "chrome",
                ["skirts"] = "covers", ["rearPane"] = 0.1, ["tails"] = "button", ["softGlass"] = 0.06, ["longQuarter"] = true, ["crease"] = 60,
                ["charSharp"] = false, ["tailLampInner"] = 0.74,
            },
            Paints = ["#2f4a3c", "#23303f", "#7a8a86", "#5c1f22", "#1c1d1f", "#b9ad8c"],
        },
        new("bulka", "Bułka '52", "Old-timers", "sedan", "50s", new()
        {
            ["length"] = 3.78, ["width"] = 1.55, ["height"] = 1.52, ["wheelbase"] = 2.2, ["frontOverhang"] = 0.72, ["clearance"] = 0.19,
            ["wheelRadius"] = 0.3, ["tyreWidth"] = 0.145, ["noseDip"] = -0.015, ["round"] = 1, ["shortDeck"] = false, ["screenBase"] = 0.66,
            ["screenRun"] = 0.26, ["rearBase"] = 0.08, ["rearRun"] = 0.36, ["pillarB"] = -0.16, ["doorLean"] = 0.02, ["noseY"] = 0.82, ["cowlY"] = 0.96,
            ["beltRearY"] = 0.95, ["tailY"] = 0.74, ["hoodArc"] = 0.36, ["charY"] = 0.76, ["charRise"] = -0.05, ["lampBottom"] = 0.56, ["lampTop"] = 0.74,
            ["bumperTop"] = 0.4, ["tailLampBottom"] = 0.5, ["tailLampTop"] = 0.62, ["rearBumperTop"] = 0.4, ["noseBow"] = 0.12, ["noseCorner"] = 0.26,
            ["noseLean"] = 0.03, ["noseRound"] = 0.07, ["hoodCrown"] = 0.08, ["deckCrown"] = 0.1, ["tailLean"] = 0.05, ["tailRound"] = 0.08,
            ["tailCorner"] = 0.22, ["tailBow"] = 0.07, ["frontTaper"] = 0.05, ["rearTaper"] = 0.06, ["tumblehome"] = 0.18, ["railRound"] = 0.13,
            ["roofCrown"] = 0.075, ["roofPeak"] = 0.42, ["roofDropF"] = 0.055, ["roofDropR"] = 0.09, ["roofTaper"] = 0.07, ["screenBow"] = 0.1,
            ["rearBow"] = 0.08, ["shoulderIn"] = 0.06, ["shoulderH"] = 0.09, ["sillTuck"] = 0.05, ["scallop"] = 0,
        })
        {
            Own = new()
            {
                ["archSquare"] = 2, ["hood"] = "spine", ["cowl"] = "none", ["lamps"] = "round", ["lampRing"] = "Chrome", ["lampInner"] = 0.64,
                ["grille"] = "mesh", ["grilleBars"] = 7, ["brightGrille"] = true, ["bumper"] = "blade", ["rim"] = "hubcap", ["trim"] = "Chrome",
                ["rubStrip"] = false, ["handle"] = "chrome", ["rearPane"] = 0.07, ["tails"] = "button", ["softGlass"] = 0.06, ["crease"] = 60,
                ["charSharp"] = false, ["tailLampInner"] = 0.74,
            },
            Paints = ["#c2b48c", "#6f8f7a", "#4a5f7a", "#7a2420", "#d9d2bd", "#33383a"],
        },
        new("jajko", "Jajko '56", "Old-timers", "city", "50s", new()
        {
            ["length"] = 2.42, ["width"] = 1.38, ["height"] = 1.36, ["wheelbase"] = 1.5, ["frontOverhang"] = 0.46, ["clearance"] = 0.17,
            ["wheelRadius"] = 0.22, ["tyreWidth"] = 0.11, ["noseDip"] = -0.015, ["round"] = 1.1, ["shortDeck"] = true, ["screenBase"] = 0.1,
            ["screenRun"] = 0.3, ["rearBase"] = 0.16, ["rearRun"] = 0.34, ["pillarB"] = -0.3, ["doorLean"] = 0, ["noseY"] = 0.74, ["cowlY"] = 0.8,
            ["beltRearY"] = 0.8, ["tailY"] = 0.7, ["hoodArc"] = 0.4, ["charY"] = 0.62, ["charRise"] = -0.02, ["lampBottom"] = 0.46, ["lampTop"] = 0.58,
            ["bumperTop"] = 0.32, ["tailLampBottom"] = 0.42, ["tailLampTop"] = 0.52, ["rearBumperTop"] = 0.32, ["noseBow"] = 0.14, ["noseCorner"] = 0.24,
            ["noseLean"] = 0.05, ["noseRound"] = 0.08, ["hoodCrown"] = 0.04, ["deckCrown"] = 0.03, ["tailLean"] = 0.05, ["tailRound"] = 0.08,
            ["tailCorner"] = 0.2, ["tailBow"] = 0.08, ["frontTaper"] = 0.02, ["rearTaper"] = 0.2, ["tumblehome"] = 0.17, ["railRound"] = 0.12,
            ["roofCrown"] = 0.07, ["roofPeak"] = 0.45, ["roofDropF"] = 0.06, ["roofDropR"] = 0.08, ["roofTaper"] = 0.08, ["screenBow"] = 0.18,
            ["rearBow"] = 0.1, ["shoulderIn"] = 0.06, ["shoulderH"] = 0.08, ["scallop"] = 0,
        })
        {
            Own = new()
            {
                ["snub"] = true, ["archSquare"] = 2, ["hood"] = "none", ["cowl"] = "none", ["lamps"] = "pods", ["lampInner"] = 0.8, ["lampPaint"] = true,
                ["grille"] = "none", ["bumper"] = "bars", ["rim"] = "hubcap", ["trim"] = "Chrome", ["tyres"] = "white", ["duo"] = "belt",
                ["paint2"] = "#efe6cf", ["engineAt"] = "rear", ["drive"] = "rear", ["rubStrip"] = false, ["handle"] = "chrome", ["seats"] = 2,
                ["tails"] = "button", ["softGlass"] = 0.06, ["crease"] = 60, ["charSharp"] = false, ["tailLampInner"] = 0.74,
            },
            Paints = ["#c0392b", "#8fc0b4", "#d9b54a", "#7fa9c9", "#e8dcc0", "#d98a6a"],
        },
        new("cien", "Cień", "Future", "coupe", "modern", new()
        {
            ["length"] = 4.62, ["width"] = 2, ["height"] = 1.19, ["wheelbase"] = 2.74, ["frontOverhang"] = 0.92, ["clearance"] = 0.13,
            ["wheelRadius"] = 0.335, ["tyreWidth"] = 0.27, ["screenBase"] = 0.62, ["screenRun"] = 0.95, ["rearBase"] = 0.5, ["rearRun"] = 1.25,
            ["pillarB"] = -0.5, ["doorLean"] = 0.1, ["noseY"] = 0.67, ["cowlY"] = 0.87, ["beltRearY"] = 0.95, ["tailY"] = 0.94, ["wedge"] = 0.1,
            ["hoodArc"] = 0.4, ["charY"] = 0.755, ["charRise"] = 0.02, ["lampBottom"] = 0.45, ["lampTop"] = 0.52, ["bumperTop"] = 0.36,
            ["tailLampBottom"] = 0.77, ["tailLampTop"] = 0.82, ["tailLampInner"] = 0.12, ["rearBumperTop"] = 0.42, ["noseBow"] = 0.26, ["noseCorner"] = 0.3,
            ["noseLean"] = 0.16, ["noseRound"] = 0, ["tailBow"] = 0.1, ["tailCorner"] = 0.2, ["tailLean"] = 0.03, ["tailRound"] = 0, ["hoodCrown"] = 0.05,
            ["deckCrown"] = 0.03, ["frontTaper"] = 0.12, ["rearTaper"] = 0.04, ["sillTuck"] = 0.12, ["shoulderIn"] = 0.13, ["tumblehome"] = 0.44,
            ["railRound"] = 0.03, ["beltLedge"] = 0.01, ["roofCrown"] = 0.03, ["roofTaper"] = 0.14, ["roofPeak"] = 0.34, ["roofDropF"] = 0.05,
            ["roofDropR"] = 0.14, ["screenBow"] = 0.2, ["rearBow"] = 0.1,
        })
        {
            Own = With(Folded, new()
            {
                ["seats"] = 2,
            }),
            Paints = ["#17191c", "#2b2f33", "#3a4046", "#4a1518", "#1b2733", "#5b5e60"],
        },
        new("klin", "Klin", "Future", "sedan", "modern", new()
        {
            ["length"] = 4.82, ["width"] = 1.95, ["height"] = 1.36, ["wheelbase"] = 2.95, ["frontOverhang"] = 0.88, ["clearance"] = 0.15,
            ["wheelRadius"] = 0.345, ["tyreWidth"] = 0.25, ["screenBase"] = 0.62, ["screenRun"] = 0.95, ["rearBase"] = 0.34, ["rearRun"] = 0.85,
            ["pillarB"] = -0.02, ["noseY"] = 0.73, ["cowlY"] = 0.94, ["beltRearY"] = 1.03, ["tailY"] = 1, ["hoodArc"] = 0.38, ["charY"] = 0.785,
            ["charRise"] = 0.04, ["lampBottom"] = 0.52, ["lampTop"] = 0.59, ["bumperTop"] = 0.42, ["tailLampBottom"] = 0.84, ["tailLampTop"] = 0.9,
            ["tailLampInner"] = 0.12, ["rearBumperTop"] = 0.48, ["noseBow"] = 0.2, ["noseCorner"] = 0.26, ["noseLean"] = 0.1, ["noseRound"] = 0,
            ["tailBow"] = 0.08, ["tailCorner"] = 0.18, ["tailLean"] = 0.03, ["tailRound"] = 0, ["hoodCrown"] = 0.05, ["deckCrown"] = 0.03,
            ["frontTaper"] = 0.09, ["rearTaper"] = 0.06, ["sillTuck"] = 0.11, ["shoulderIn"] = 0.11, ["tumblehome"] = 0.36, ["railRound"] = 0.03,
            ["beltLedge"] = 0.01, ["roofCrown"] = 0.03, ["roofTaper"] = 0.1, ["roofPeak"] = 0.4, ["roofDropF"] = 0.05, ["roofDropR"] = 0.12,
            ["screenBow"] = 0.18, ["rearBow"] = 0.1,
        })
        {
            Own = Folded,
            Paints = ["#8b9196", "#1a1c1f", "#59616a", "#2a3a34", "#6d1c1c", "#c9ccc9"],
        },
        new("odlamek", "Odłamek", "Future", "suv", "modern", new()
        {
            ["length"] = 4.72, ["width"] = 2.04, ["height"] = 1.72, ["wheelbase"] = 2.86, ["frontOverhang"] = 0.84, ["clearance"] = 0.3,
            ["wheelRadius"] = 0.41, ["tyreWidth"] = 0.28, ["screenBase"] = 0.6, ["screenRun"] = 0.7, ["rearBase"] = 0.72, ["rearRun"] = 0.42,
            ["noseY"] = 0.98, ["cowlY"] = 1.16, ["beltRearY"] = 1.27, ["tailY"] = 1.24, ["hoodArc"] = 0.34, ["charY"] = 0.95, ["charRise"] = 0.09,
            ["lampBottom"] = 0.78, ["lampTop"] = 0.86, ["bumperTop"] = 0.62, ["tailLampBottom"] = 1.05, ["tailLampTop"] = 1.1, ["tailLampInner"] = 0.12,
            ["rearBumperTop"] = 0.66, ["tails"] = "wide", ["noseBow"] = 0.16, ["noseCorner"] = 0.26, ["noseLean"] = 0.06, ["noseRound"] = 0,
            ["tailBow"] = 0.07, ["tailCorner"] = 0.18, ["tailLean"] = 0.08, ["tailRound"] = 0, ["hoodCrown"] = 0.05, ["deckCrown"] = 0.02,
            ["frontTaper"] = 0.08, ["rearTaper"] = 0.07, ["sillTuck"] = 0.12, ["shoulderIn"] = 0.1, ["tumblehome"] = 0.34, ["railRound"] = 0.035,
            ["beltLedge"] = 0.01, ["roofCrown"] = 0.03, ["roofTaper"] = 0.08, ["roofPeak"] = 0.34, ["roofDropF"] = 0.05, ["roofDropR"] = 0.12,
            ["screenBow"] = 0.14, ["rearBow"] = 0.08,
        })
        {
            Own = With(Folded, new()
            {
                ["archGap"] = 0.06,
            }),
            Paints = ["#4d5147", "#1a1c1f", "#7a7466", "#5c6670", "#2d3036", "#8a4a2b"],
        },
        new("origami", "Origami", "Future", "city", "modern", new()
        {
            ["length"] = 3.4, ["width"] = 1.68, ["height"] = 1.46, ["wheelbase"] = 2.26, ["frontOverhang"] = 0.62, ["clearance"] = 0.16,
            ["wheelRadius"] = 0.305, ["tyreWidth"] = 0.19, ["screenBase"] = 0.34, ["screenRun"] = 0.7, ["rearBase"] = 0.44, ["rearRun"] = 0.32,
            ["pillarB"] = -0.36, ["noseY"] = 0.74, ["cowlY"] = 0.94, ["beltRearY"] = 1.04, ["tailY"] = 1.02, ["hoodArc"] = 0.32, ["charY"] = 0.73,
            ["charRise"] = 0.1, ["lampBottom"] = 0.54, ["lampTop"] = 0.62, ["bumperTop"] = 0.44, ["tailLampBottom"] = 0.84, ["tailLampTop"] = 0.91,
            ["tailLampInner"] = 0.12, ["rearBumperTop"] = 0.5, ["tails"] = "wide", ["noseBow"] = 0.14, ["noseCorner"] = 0.2, ["noseLean"] = 0.06,
            ["noseRound"] = 0, ["tailBow"] = 0.06, ["tailCorner"] = 0.16, ["tailLean"] = 0.05, ["tailRound"] = 0, ["hoodCrown"] = 0.04, ["deckCrown"] = 0.02,
            ["frontTaper"] = 0.08, ["rearTaper"] = 0.07, ["sillTuck"] = 0.09, ["shoulderIn"] = 0.09, ["tumblehome"] = 0.27, ["railRound"] = 0.03,
            ["beltLedge"] = 0.01, ["roofCrown"] = 0.03, ["roofTaper"] = 0.09, ["roofPeak"] = 0.36, ["roofDropF"] = 0.05, ["roofDropR"] = 0.08,
            ["screenBow"] = 0.14, ["rearBow"] = 0.07,
        })
        {
            Own = Folded,
            Paints = ["#d5d8d6", "#c4461c", "#1f4f7a", "#d9a51a", "#2b2f33", "#3f6b58"],
        },
        new("kowadlo", "Kowadło", "Future", "pickup", "modern", new()
        {
            ["length"] = 5.35, ["width"] = 2.06, ["height"] = 1.72, ["wheelbase"] = 3.4, ["frontOverhang"] = 0.84, ["clearance"] = 0.31,
            ["wheelRadius"] = 0.41, ["tyreWidth"] = 0.28, ["screenBase"] = 0.66, ["screenRun"] = 0.8, ["cab"] = 1.75, ["rearRun"] = 0.3, ["noseY"] = 1,
            ["cowlY"] = 1.18, ["beltRearY"] = 1.24, ["tailY"] = 1.2, ["hoodArc"] = 0.34, ["charY"] = 0.97, ["charRise"] = 0.04, ["lampBottom"] = 0.8,
            ["lampTop"] = 0.88, ["bumperTop"] = 0.64, ["tailLampBottom"] = 1, ["tailLampTop"] = 1.06, ["tailLampInner"] = 0.12, ["rearBumperTop"] = 0.64,
            ["tails"] = "wide", ["noseBow"] = 0.14, ["noseCorner"] = 0.24, ["noseLean"] = 0.05, ["noseRound"] = 0, ["tailBow"] = 0.02, ["tailCorner"] = 0.1,
            ["tailLean"] = 0, ["tailRound"] = 0, ["hoodCrown"] = 0.05, ["frontTaper"] = 0.07, ["rearTaper"] = 0.03, ["sillTuck"] = 0.12,
            ["shoulderIn"] = 0.1, ["tumblehome"] = 0.32, ["railRound"] = 0.035, ["beltLedge"] = 0.01, ["roofCrown"] = 0.03, ["roofTaper"] = 0.06,
            ["roofPeak"] = 0.4, ["roofDropF"] = 0.05, ["roofDropR"] = 0.07, ["screenBow"] = 0.14, ["rearBow"] = 0.05,
        })
        {
            Own = With(Folded, new()
            {
                ["archGap"] = 0.06,
            }),
            Paints = ["#8b9196", "#1a1c1f", "#4d5147", "#5a4a3a", "#c9ccc9", "#2a3340"],
        },
        new("prezes", "Prezes", "American", "fullsize", "2000s", new()
        {
            ["length"] = 5.02, ["width"] = 1.94, ["height"] = 1.47, ["wheelbase"] = 3.05, ["frontOverhang"] = 0.84, ["clearance"] = 0.16,
            ["wheelRadius"] = 0.368, ["tyreWidth"] = 0.245, ["screenBase"] = 0.72, ["screenRun"] = 0.52, ["rearBase"] = 0.42, ["rearRun"] = 0.56,
            ["pillarB"] = -0.2, ["doorLean"] = 0.1, ["noseY"] = 0.97, ["cowlY"] = 1.05, ["beltRearY"] = 1.12, ["tailY"] = 1.07, ["beltDip"] = 0,
            ["hoodArc"] = 0.24, ["charY"] = 0.89, ["charRise"] = 0.01, ["lampBottom"] = 0.69, ["lampTop"] = 0.86, ["bumperTop"] = 0.53,
            ["tailLampBottom"] = 0.74, ["tailLampTop"] = 0.96, ["tailLampInner"] = 0.7, ["noseLean"] = 0, ["noseRound"] = -0.02, ["noseBow"] = 0.05,
            ["noseCorner"] = 0.15, ["tailCorner"] = 0.13, ["tailLean"] = 0, ["frontTaper"] = 0.04, ["rearTaper"] = 0.04, ["tumblehome"] = 0.29,
            ["roofPeak"] = 0.46, ["shoulderIn"] = 0.045, ["archGap"] = 0.03, ["hoodPeak"] = 0, ["hoodCrown"] = 0.03,
        })
        {
            Own = new()
            {
                ["archSquare"] = 2, ["hood"] = "raised", ["cowl"] = "black", ["lamps"] = "twin", ["lampInner"] = 0.6, ["grille"] = "crate",
                ["grilleBars"] = 5, ["bumper"] = "body", ["rim"] = "ten", ["trim"] = "Chrome", ["rubStrip"] = false, ["handle"] = "chrome",
                ["drive"] = "rear", ["flareFront"] = 0.018, ["flareRear"] = 0.02, ["crease"] = 30, ["exhaust"] = 2,
            },
            Paints = ["#17181a", "#7f868b", "#e4e3de", "#1f2a3d", "#4a1518", "#5a5348"],
        },
        new("ranczer", "Ranczer '84", "American", "pickup", "80s", new()
        {
            ["length"] = 5.35, ["width"] = 1.99, ["height"] = 1.79, ["wheelbase"] = 3.35, ["frontOverhang"] = 0.82, ["clearance"] = 0.33,
            ["wheelRadius"] = 0.375, ["tyreWidth"] = 0.235, ["screenBase"] = 0.62, ["screenRun"] = 0.42, ["cab"] = 1.42, ["rearRun"] = 0.07,
            ["noseY"] = 1.13, ["cowlY"] = 1.2, ["beltRearY"] = 1.21, ["tailY"] = 1.2, ["hoodArc"] = 0.14, ["charY"] = 0.98, ["charRise"] = 0,
            ["lampBottom"] = 0.83, ["lampTop"] = 1, ["bumperTop"] = 0.67, ["tailLampBottom"] = 0.76, ["tailLampTop"] = 1.06, ["noseLean"] = 0,
            ["noseRound"] = 0, ["noseBow"] = 0.02, ["noseCorner"] = 0.09, ["tailCorner"] = 0.06, ["frontTaper"] = 0.02, ["rearTaper"] = 0.01,
            ["tumblehome"] = 0.19, ["railRound"] = 0.05, ["shoulderIn"] = 0.03,
        })
        {
            Own = new()
            {
                ["hood"] = "raised", ["cowl"] = "slots", ["lamps"] = "rect", ["lampInner"] = 0.72, ["grille"] = "crate", ["grilleBars"] = 3,
                ["bumper"] = "blade", ["rim"] = "hubcap", ["trim"] = "Chrome", ["duo"] = "belt", ["paint2"] = "#e6dfcc", ["drive"] = "rear",
                ["rubStrip"] = false, ["handle"] = "chrome", ["mirror"] = "box", ["flareFront"] = 0.01, ["flareRear"] = 0.01, ["crease"] = 24,
            },
            Paints = ["#7a2a1c", "#23466e", "#5a3a22", "#2f4a35", "#17181a", "#b08a4a"],
        },
        new("byk", "Byk '95", "American", "pickup", "90s", new()
        {
            ["length"] = 5.62, ["width"] = 2.02, ["height"] = 1.84, ["wheelbase"] = 3.52, ["frontOverhang"] = 0.88, ["clearance"] = 0.35,
            ["wheelRadius"] = 0.39, ["tyreWidth"] = 0.25, ["screenBase"] = 0.6, ["screenRun"] = 0.52, ["cab"] = 1.62, ["rearRun"] = 0.1, ["noseY"] = 1.24,
            ["cowlY"] = 1.27, ["beltRearY"] = 1.25, ["tailY"] = 1.24, ["hoodArc"] = 0.24, ["charY"] = 1, ["charRise"] = 0, ["lampBottom"] = 0.82,
            ["lampTop"] = 0.99, ["bumperTop"] = 0.66, ["tailLampBottom"] = 0.8, ["tailLampTop"] = 1.1, ["noseLean"] = 0.03, ["noseRound"] = 0.05,
            ["noseBow"] = 0.1, ["noseCorner"] = 0.2, ["tailCorner"] = 0.09, ["frontTaper"] = 0.06, ["rearTaper"] = 0.01, ["tumblehome"] = 0.22,
            ["railRound"] = 0.09, ["shoulderIn"] = 0.05, ["scallop"] = 0.012,
        })
        {
            Own = new()
            {
                ["hood"] = "dome", ["cowl"] = "black", ["lamps"] = "rect", ["lampInner"] = 0.62, ["grille"] = "gate", ["grilleBars"] = 3,
                ["brightGrille"] = true, ["bumper"] = "blade", ["rim"] = "five", ["trim"] = "Chrome", ["drive"] = "rear", ["rubStrip"] = false,
                ["handle"] = "black", ["flareFront"] = 0.045, ["flareRear"] = 0.03, ["crease"] = 40,
            },
            Paints = ["#7a1518", "#17181a", "#1f4a3a", "#e4e3de", "#23466e", "#6e7478"],
        },
        new("kolos", "Kolos", "American", "pickup", "modern", new()
        {
            ["doors"] = 4, ["length"] = 5.92, ["width"] = 2.06, ["height"] = 1.96, ["wheelbase"] = 3.72, ["frontOverhang"] = 0.94, ["clearance"] = 0.36,
            ["wheelRadius"] = 0.425, ["tyreWidth"] = 0.285, ["screenBase"] = 0.55, ["screenRun"] = 0.62, ["cab"] = 2.42, ["rearRun"] = 0.16,
            ["noseY"] = 1.29, ["cowlY"] = 1.35, ["beltRearY"] = 1.36, ["tailY"] = 1.36, ["hoodArc"] = 0.16, ["charY"] = 1.09, ["charRise"] = 0,
            ["lampBottom"] = 0.93, ["lampTop"] = 1.13, ["bumperTop"] = 0.72, ["tailLampBottom"] = 0.92, ["tailLampTop"] = 1.22, ["noseLean"] = 0,
            ["noseRound"] = -0.02, ["noseBow"] = 0.06, ["noseCorner"] = 0.17, ["tailCorner"] = 0.09, ["frontTaper"] = 0.03, ["rearTaper"] = 0.01,
            ["tumblehome"] = 0.24, ["railRound"] = 0.07, ["shoulderIn"] = 0.05, ["scallop"] = 0.012,
        })
        {
            Own = new()
            {
                ["hood"] = "raised", ["cowl"] = "black", ["lamps"] = "quads", ["lampInner"] = 0.66, ["lampWrap"] = 1, ["grille"] = "gate",
                ["grilleBars"] = 3, ["bumper"] = "body", ["rim"] = "five", ["trim"] = "Chrome", ["cladding"] = true, ["drive"] = "all", ["rubStrip"] = false,
                ["handle"] = "body", ["mirror"] = "box", ["flareFront"] = 0.035, ["flareRear"] = 0.035, ["crease"] = 32,
            },
            Paints = ["#23466e", "#17181a", "#7a1518", "#e4e3de", "#5a5f62", "#5a4a3a"],
        },
        new("tajga", "Tajga '84", "SUVs", "suv", "80s", new()
        {
            ["length"] = 4.24, ["width"] = 1.8, ["height"] = 1.63, ["wheelbase"] = 2.58, ["frontOverhang"] = 0.72, ["clearance"] = 0.27,
            ["wheelRadius"] = 0.35, ["tyreWidth"] = 0.215, ["screenBase"] = 0.6, ["screenRun"] = 0.46, ["rearBase"] = 0.86, ["rearRun"] = 0.2, ["noseY"] = 1,
            ["cowlY"] = 1.05, ["beltRearY"] = 1.07, ["tailY"] = 1.05, ["hoodArc"] = 0.12, ["charY"] = 0.88, ["charRise"] = 0, ["lampBottom"] = 0.75,
            ["lampTop"] = 0.89, ["bumperTop"] = 0.6, ["tailLampBottom"] = 0.74, ["tailLampTop"] = 1, ["noseLean"] = 0, ["noseRound"] = 0, ["noseBow"] = 0.02,
            ["noseCorner"] = 0.08, ["tailCorner"] = 0.09, ["tailLean"] = 0.02, ["frontTaper"] = 0.03, ["rearTaper"] = 0.03, ["tumblehome"] = 0.21,
            ["railRound"] = 0.04, ["roofPeak"] = 0.5, ["roofDropF"] = 0.03, ["roofDropR"] = 0.03, ["screenBow"] = 0.08, ["rearBow"] = 0.05,
        })
        {
            Own = new()
            {
                ["hood"] = "raised", ["cowl"] = "slots", ["lamps"] = "rect", ["lampInner"] = 0.68, ["grille"] = "crate", ["grilleBars"] = 4,
                ["bumper"] = "plastic", ["rim"] = "ten", ["trim"] = "Trim", ["cladding"] = false, ["rubStrip"] = true, ["handle"] = "black",
                ["mirror"] = "box", ["rack"] = "rails", ["drive"] = "all", ["flareFront"] = 0.028, ["flareRear"] = 0.028, ["archSquare"] = 3,
                ["crease"] = 24,
            },
            Paints = ["#7a1f22", "#e4e2da", "#2a4a3a", "#23395a", "#b9a77c", "#3a3d40"],
        },
        new("lesniczy", "Leśniczy '86", "SUVs", "suv", "80s", new()
        {
            ["length"] = 4.74, ["width"] = 1.9, ["height"] = 1.69, ["wheelbase"] = 2.76, ["frontOverhang"] = 0.82, ["clearance"] = 0.27,
            ["wheelRadius"] = 0.36, ["tyreWidth"] = 0.225, ["screenBase"] = 0.62, ["screenRun"] = 0.54, ["rearBase"] = 1.02, ["rearRun"] = 0.26,
            ["noseY"] = 1.06, ["cowlY"] = 1.09, ["beltRearY"] = 1.09, ["tailY"] = 1.07, ["hoodArc"] = 0.2, ["charY"] = 0.9, ["charRise"] = 0,
            ["lampBottom"] = 0.8, ["lampTop"] = 0.96, ["bumperTop"] = 0.62, ["tailLampBottom"] = 0.72, ["tailLampTop"] = 0.99, ["noseLean"] = 0,
            ["noseRound"] = 0, ["noseBow"] = 0.04, ["noseCorner"] = 0.1, ["tailCorner"] = 0.09, ["tailLean"] = 0.02, ["frontTaper"] = 0.03,
            ["rearTaper"] = 0.03, ["tumblehome"] = 0.23, ["railRound"] = 0.05, ["roofPeak"] = 0.5, ["roofDropF"] = 0.035, ["roofDropR"] = 0.03,
            ["screenBow"] = 0.1, ["rearBow"] = 0.05,
        })
        {
            Own = new()
            {
                ["hood"] = "raised", ["cowl"] = "slots", ["lamps"] = "rect", ["lampInner"] = 0.72, ["grille"] = "crate", ["grilleBars"] = 6,
                ["bumper"] = "blade", ["rim"] = "cover", ["trim"] = "Chrome", ["cladding"] = false, ["rubStrip"] = false, ["handle"] = "chrome",
                ["mirror"] = "box", ["duo"] = "wood", ["rack"] = "rails", ["drive"] = "all", ["flareFront"] = 0.008, ["flareRear"] = 0.008,
                ["archSquare"] = 2.4, ["crease"] = 28,
            },
            Paints = ["#4a1a1c", "#1f3a2e", "#1f2f4a", "#e6dfcc", "#17181a", "#6a4a2c"],
        },
        new("bizon", "Bizon '85", "SUVs", "suv", "80s", new()
        {
            ["doors"] = 2, ["length"] = 4.7, ["width"] = 2, ["height"] = 1.9, ["wheelbase"] = 2.72, ["frontOverhang"] = 0.82, ["clearance"] = 0.39,
            ["wheelRadius"] = 0.41, ["tyreWidth"] = 0.27, ["screenBase"] = 0.62, ["screenRun"] = 0.4, ["rearBase"] = 0.84, ["rearRun"] = 0.13,
            ["pillarB"] = -0.28, ["doorLean"] = 0, ["noseY"] = 1.2, ["cowlY"] = 1.26, ["beltRearY"] = 1.27, ["tailY"] = 1.25, ["hoodArc"] = 0.14,
            ["charY"] = 1.04, ["charRise"] = 0, ["lampBottom"] = 0.9, ["lampTop"] = 1.07, ["bumperTop"] = 0.74, ["tailLampBottom"] = 0.86,
            ["tailLampTop"] = 1.14, ["noseLean"] = 0, ["noseRound"] = 0, ["noseBow"] = 0.02, ["noseCorner"] = 0.09, ["tailCorner"] = 0.08,
            ["tailLean"] = 0.01, ["frontTaper"] = 0.02, ["rearTaper"] = 0.02, ["tumblehome"] = 0.2, ["railRound"] = 0.05, ["roofPeak"] = 0.5,
            ["roofDropF"] = 0.025, ["roofDropR"] = 0.02, ["screenBow"] = 0.06, ["rearBow"] = 0.04,
        })
        {
            Own = new()
            {
                ["hood"] = "raised", ["cowl"] = "black", ["lamps"] = "round", ["lampInner"] = 0.7, ["grille"] = "gate", ["grilleBars"] = 3,
                ["bumper"] = "blade", ["rim"] = "offroad", ["tyres"] = "mud", ["trim"] = "Chrome", ["cladding"] = false, ["rubStrip"] = false,
                ["handle"] = "chrome", ["mirror"] = "box", ["duo"] = "cap", ["paint2"] = "#17181a", ["bull"] = "bar", ["drive"] = "all",
                ["flareFront"] = 0.03, ["flareRear"] = 0.03, ["archSquare"] = 3, ["crease"] = 24,
            },
            Paints = ["#c79a2e", "#1f4a7a", "#7a2a1c", "#e4e2da", "#4f6b46", "#17181a"],
        },
        new("kombajn", "Kombajn '93", "SUVs", "suv", "90s", new()
        {
            ["length"] = 5.58, ["width"] = 2.02, ["height"] = 1.86, ["wheelbase"] = 3.32, ["frontOverhang"] = 0.86, ["clearance"] = 0.32,
            ["wheelRadius"] = 0.385, ["tyreWidth"] = 0.25, ["screenBase"] = 0.6, ["screenRun"] = 0.5, ["rearBase"] = 1.16, ["rearRun"] = 0.14,
            ["noseY"] = 1.13, ["cowlY"] = 1.2, ["beltRearY"] = 1.21, ["tailY"] = 1.2, ["hoodArc"] = 0.16, ["charY"] = 1, ["charRise"] = 0,
            ["lampBottom"] = 0.85, ["lampTop"] = 1.01, ["bumperTop"] = 0.68, ["tailLampBottom"] = 0.8, ["tailLampTop"] = 1.1, ["noseLean"] = 0,
            ["noseRound"] = 0.01, ["noseBow"] = 0.04, ["noseCorner"] = 0.11, ["tailCorner"] = 0.08, ["tailLean"] = 0.01, ["frontTaper"] = 0.03,
            ["rearTaper"] = 0.02, ["tumblehome"] = 0.22, ["railRound"] = 0.06, ["roofPeak"] = 0.5, ["roofDropF"] = 0.04, ["roofDropR"] = 0.03,
            ["screenBow"] = 0.1, ["rearBow"] = 0.04,
        })
        {
            Own = new()
            {
                ["hood"] = "raised", ["cowl"] = "black", ["lamps"] = "rect", ["lampInner"] = 0.68, ["grille"] = "gate", ["grilleBars"] = 3,
                ["brightGrille"] = true, ["bumper"] = "blade", ["rim"] = "five", ["trim"] = "Chrome", ["cladding"] = false, ["rubStrip"] = true,
                ["handle"] = "black", ["mirror"] = "box", ["duo"] = "wings", ["paint2"] = "#a89f8a", ["rows"] = 2, ["seats"] = 8, ["rack"] = "rails",
                ["steps"] = "boards", ["drive"] = "all", ["flareFront"] = 0.02, ["flareRear"] = 0.02, ["archSquare"] = 2.6, ["crease"] = 28,
            },
            Paints = ["#1f2f4a", "#17181a", "#27402f", "#5a1a22", "#e4e2da", "#7f868b"],
        },
        new("koziolek", "Koziołek '88", "SUVs", "offroader", "80s", new()
        {
            ["doors"] = 2, ["length"] = 3.42, ["width"] = 1.54, ["height"] = 1.68, ["wheelbase"] = 2.06, ["frontOverhang"] = 0.62, ["clearance"] = 0.3,
            ["wheelRadius"] = 0.335, ["tyreWidth"] = 0.195, ["screenBase"] = 0.44, ["screenRun"] = 0.26, ["rearBase"] = 0.7, ["rearRun"] = 0.06,
            ["pillarB"] = -0.3, ["doorLean"] = 0, ["noseY"] = 0.97, ["cowlY"] = 1.03, ["beltRearY"] = 1.04, ["tailY"] = 1.03, ["hoodArc"] = 0.14,
            ["charY"] = 0.86, ["lampBottom"] = 0.72, ["lampTop"] = 0.89, ["bumperTop"] = 0.6, ["tailLampBottom"] = 0.72, ["tailLampTop"] = 0.92,
            ["tumblehome"] = 0.14,
        })
        {
            Own = new()
            {
                ["hood"] = "ribs", ["cowl"] = "slots", ["lamps"] = "round", ["lampInner"] = 0.64, ["grille"] = "slots", ["grilleBars"] = 6,
                ["bumper"] = "steel", ["rim"] = "steel", ["tyres"] = "mud", ["trim"] = "Trim", ["cladding"] = false, ["rubStrip"] = false,
                ["handle"] = "black", ["mirror"] = "box", ["spare"] = "tail", ["duo"] = "cap", ["paint2"] = "#ece8da", ["drive"] = "all",
                ["flareFront"] = 0.035, ["flareRear"] = 0.035, ["archSquare"] = 3.4, ["crease"] = 24,
            },
            Paints = ["#c9582a", "#3f86a6", "#e8c33a", "#e4e2da", "#4f7a4a", "#a8323a"],
        },
        new("gubernator", "Gubernator '90", "SUVs", "offroader", "90s", new()
        {
            ["length"] = 4.42, ["width"] = 1.8, ["height"] = 1.96, ["wheelbase"] = 2.85, ["frontOverhang"] = 0.72, ["clearance"] = 0.33,
            ["wheelRadius"] = 0.39, ["tyreWidth"] = 0.255, ["screenBase"] = 0.62, ["screenRun"] = 0.24, ["rearBase"] = 0.72, ["rearRun"] = 0.04,
            ["noseY"] = 1.16, ["cowlY"] = 1.21, ["beltRearY"] = 1.22, ["tailY"] = 1.21, ["hoodArc"] = 0.1, ["charY"] = 1.02, ["lampBottom"] = 0.86,
            ["lampTop"] = 1.05, ["bumperTop"] = 0.68, ["tailLampBottom"] = 0.78, ["tailLampTop"] = 0.98, ["tumblehome"] = 0.13,
        })
        {
            Own = new()
            {
                ["hood"] = "proud", ["cowl"] = "slots", ["lamps"] = "round", ["lampInner"] = 0.68, ["grille"] = "big", ["grilleBars"] = 3,
                ["bumper"] = "body", ["rim"] = "five", ["trim"] = "Trim", ["cladding"] = true, ["rubStrip"] = true, ["handle"] = "black", ["mirror"] = "box",
                ["spare"] = "tail", ["steps"] = "boards", ["drive"] = "all", ["flareFront"] = 0.045, ["flareRear"] = 0.045, ["archSquare"] = 3,
                ["charSharp"] = true, ["crease"] = 24,
            },
            Paints = ["#5b6a5c", "#17181a", "#8d9498", "#e4e3de", "#4a1a20", "#23304a"],
        },
        new("globtroter", "Globtroter '91", "SUVs", "offroader", "90s", new()
        {
            ["length"] = 4.6, ["width"] = 1.8, ["height"] = 1.93, ["wheelbase"] = 2.6, ["frontOverhang"] = 0.78, ["clearance"] = 0.35,
            ["wheelRadius"] = 0.385, ["tyreWidth"] = 0.235, ["screenBase"] = 0.56, ["screenRun"] = 0.42, ["rearBase"] = 1.08, ["rearRun"] = 0.05,
            ["noseY"] = 1.06, ["cowlY"] = 1.15, ["beltRearY"] = 1.16, ["tailY"] = 1.15, ["hoodArc"] = 0.16, ["charY"] = 0.98, ["lampBottom"] = 0.8,
            ["lampTop"] = 0.97, ["bumperTop"] = 0.66, ["tailLampBottom"] = 0.78, ["tailLampTop"] = 1.06, ["tumblehome"] = 0.17, ["roofPeak"] = 0.62,
        })
        {
            Own = new()
            {
                ["hood"] = "ribs", ["cowl"] = "black", ["lamps"] = "rect", ["lampInner"] = 0.68, ["grille"] = "bars", ["grilleBars"] = 3,
                ["bumper"] = "plastic", ["rim"] = "steel", ["trim"] = "Trim", ["cladding"] = false, ["rubStrip"] = true, ["handle"] = "black",
                ["mirror"] = "box", ["spare"] = "tail", ["rack"] = "basket", ["bull"] = "bar", ["drive"] = "all", ["flareFront"] = 0.03,
                ["flareRear"] = 0.03, ["archSquare"] = 2.8, ["crease"] = 26,
            },
            Paints = ["#c9b98f", "#2f4a35", "#e4e2da", "#2f5a86", "#7a2f22", "#6f7a68"],
        },
        new("minibus", "Minibus", "Buses", "van", "90s", new()
        {
            ["length"] = 5.35, ["width"] = 1.96, ["height"] = 2.22, ["wheelbase"] = 3.2, ["frontOverhang"] = 0.9, ["wheelRadius"] = 0.345,
            ["screenRun"] = 0.62, ["rearBase"] = 0.9, ["noseCorner"] = 0.2, ["tailCorner"] = 0.1, ["tumblehome"] = 0.13, ["railRound"] = 0.1,
            ["roofCrown"] = 0.045,
        })
        {
            Own = new()
            {
                ["glazed"] = true, ["sideDoor"] = true, ["rows"] = 3, ["seats"] = 11, ["lamps"] = "rect", ["lampInner"] = 0.6, ["grille"] = "bars",
                ["grilleBars"] = 3, ["bumper"] = "plastic", ["rim"] = "cover", ["trim"] = "Trim", ["rubStrip"] = false, ["mirror"] = "box",
                ["archSquare"] = 2.1, ["crease"] = 40,
            },
            Paints = ["#e4e2da", "#c9a227", "#2f5a86", "#7a1f22", "#8d949a", "#2f5a48"],
        },
        new("campervan", "Camper van", "Campers", "van", "80s", new()
        {
            ["length"] = 4.72, ["width"] = 1.88, ["height"] = 1.98, ["wheelbase"] = 2.75, ["frontOverhang"] = 0.86, ["clearance"] = 0.21,
            ["wheelRadius"] = 0.335, ["tyreWidth"] = 0.2, ["screenBase"] = -0.16, ["screenRun"] = 0.44, ["rearBase"] = 0.86, ["rearRun"] = 0.12,
            ["noseCorner"] = 0.22, ["tailCorner"] = 0.16, ["tumblehome"] = 0.15, ["railRound"] = 0.12, ["roofCrown"] = 0.04,
        })
        {
            Own = new()
            {
                ["glazed"] = true, ["sideDoor"] = true, ["galley"] = true, ["seats"] = 2, ["poptop"] = "pop", ["awning"] = "rolled", ["lamps"] = "round",
                ["lampInner"] = 0.66, ["grille"] = "bars", ["grilleBars"] = 4, ["bumper"] = "plastic", ["rim"] = "hubcap", ["trim"] = "Trim",
                ["duo"] = "belt", ["paint2"] = "#ebe4d2", ["rubStrip"] = false, ["mirror"] = "box", ["archSquare"] = 2, ["crease"] = 40,
            },
            Paints = ["#c25a1c", "#3f7f86", "#8f9a3e", "#c79a2e", "#7a2f22", "#4f6f9c"],
        },
        new("motorhome", "Motorhome", "Campers", "pickup", "90s", new()
        {
            ["length"] = 6.6, ["width"] = 1.96, ["height"] = 1.96, ["wheelbase"] = 3.85, ["frontOverhang"] = 0.92, ["clearance"] = 0.3,
            ["wheelRadius"] = 0.36, ["tyreWidth"] = 0.215, ["screenBase"] = 0.3, ["screenRun"] = 0.6, ["cab"] = 1.52, ["noseY"] = 1.06, ["cowlY"] = 1.22,
            ["beltRearY"] = 1.22, ["tailY"] = 1.2, ["charY"] = 0.98, ["lampBottom"] = 0.8, ["lampTop"] = 0.98, ["bumperTop"] = 0.66,
        })
        {
            Own = new()
            {
                ["lamps"] = "rect", ["lampInner"] = 0.62, ["grille"] = "bars", ["grilleBars"] = 3, ["bumper"] = "plastic", ["rim"] = "cover",
                ["trim"] = "Trim", ["rubStrip"] = false, ["mirror"] = "box", ["load"] = "home", ["loadW"] = 2.2, ["loadY"] = 0.76, ["loadTop"] = 3.02,
                ["loadH"] = 0.4, ["axles"] = 1, ["awning"] = "rolled", ["paint2"] = "#a8542a",
            },
            Paints = ["#e8e4d8", "#d8d2c0", "#e3e6e6", "#c9b98f", "#a9b4b8", "#8a9a86"],
        },
        new("traper", "Pickup camper", "Campers", "pickup", "80s", new()
        {
            ["length"] = 5.6, ["width"] = 2, ["height"] = 1.84, ["wheelbase"] = 3.52, ["frontOverhang"] = 0.84, ["clearance"] = 0.36, ["wheelRadius"] = 0.39,
            ["tyreWidth"] = 0.245, ["screenBase"] = 0.62, ["screenRun"] = 0.44, ["cab"] = 1.46, ["rearRun"] = 0.07, ["noseY"] = 1.16, ["cowlY"] = 1.23,
            ["beltRearY"] = 1.23, ["tailY"] = 1.22, ["hoodArc"] = 0.14, ["charY"] = 1, ["charRise"] = 0, ["lampBottom"] = 0.85, ["lampTop"] = 1.02,
            ["bumperTop"] = 0.68, ["tailLampBottom"] = 0.78, ["tailLampTop"] = 1.08, ["noseLean"] = 0, ["noseRound"] = 0, ["noseBow"] = 0.03,
            ["noseCorner"] = 0.1, ["tailCorner"] = 0.06, ["frontTaper"] = 0.02, ["rearTaper"] = 0.01, ["tumblehome"] = 0.19, ["railRound"] = 0.05,
            ["shoulderIn"] = 0.03,
        })
        {
            Own = new()
            {
                ["hood"] = "raised", ["cowl"] = "slots", ["lamps"] = "twin", ["lampInner"] = 0.66, ["grille"] = "gate", ["grilleBars"] = 3,
                ["bumper"] = "blade", ["rim"] = "hubcap", ["trim"] = "Chrome", ["drive"] = "all", ["rubStrip"] = false, ["handle"] = "chrome",
                ["mirror"] = "box", ["camper"] = "cabin", ["awning"] = "rolled", ["crease"] = 24,
            },
            Paints = ["#4f6b46", "#c9a04a", "#7a2a1c", "#3f6f8c", "#8a7a5a", "#d8d2c0"],
        },
        new("skrzat", "Skrzat cab-over", "Work", null, "90s", new()
        {
            ["length"] = 5.95, ["width"] = 1.92, ["height"] = 2.22, ["wheelbase"] = 3.36, ["frontOverhang"] = 1.1, ["clearance"] = 0.3,
            ["wheelRadius"] = 0.375, ["tyreWidth"] = 0.21, ["screenBase"] = -0.74, ["screenRun"] = 0.3, ["cab"] = 1.95, ["rearRun"] = 0.05, ["noseY"] = 1.18,
            ["cowlY"] = 1.26, ["beltRearY"] = 1.26, ["tailY"] = 1.26, ["charY"] = 0.95, ["lampBottom"] = 0.72, ["lampTop"] = 0.88, ["bumperTop"] = 0.62,
            ["noseBow"] = 0.09, ["noseCorner"] = 0.24, ["noseLean"] = 0.05, ["noseRound"] = 0.03, ["tumblehome"] = 0.15, ["railRound"] = 0.1, ["sill"] = 0.1,
            ["archGap"] = 0.05, ["paint2"] = "#e4e2da",
        })
        {
            Like = "dumper",
            Own = new()
            {
                ["lamps"] = "rect", ["lampInner"] = 0.62, ["grille"] = "bars", ["grilleBars"] = 3, ["bumper"] = "plastic", ["rim"] = "steel",
                ["front"] = "none", ["trim"] = "Trim", ["load"] = "box", ["loadW"] = 2.12, ["loadY"] = 0.92, ["loadTop"] = 2.95, ["loadH"] = 0.42,
                ["axles"] = 1, ["fuel"] = "box", ["locker"] = "none", ["topper"] = "none", ["mirror"] = "box", ["drive"] = "rear",
            },
            Paints = ["#e4e2da", "#3f6f9c", "#c9582a", "#4f7a4a", "#d9a51a", "#7f868b"],
        },
        new("laweta", "Flatbed tow truck", "Work", null, "2000s", new()
        {
            ["length"] = 9.35, ["width"] = 2.06, ["height"] = 2.52, ["wheelbase"] = 6, ["frontOverhang"] = 1, ["clearance"] = 0.5, ["wheelRadius"] = 0.49,
            ["tyreWidth"] = 0.27, ["screenBase"] = 0.92, ["screenRun"] = 0.32, ["cab"] = 1.62, ["noseY"] = 1.52, ["cowlY"] = 1.66, ["beltRearY"] = 1.66,
            ["tailY"] = 1.6, ["charY"] = 1.32, ["lampBottom"] = 1.06, ["lampTop"] = 1.24, ["bumperTop"] = 0.88, ["hoodArc"] = 0.26, ["noseBow"] = 0.1,
            ["noseCorner"] = 0.26, ["noseLean"] = 0.05, ["noseRound"] = 0.04, ["frontTaper"] = 0.16, ["tumblehome"] = 0.13, ["sill"] = 0.12,
            ["archGap"] = 0.07,
        })
        {
            Like = "boxtruck",
            Own = new()
            {
                ["lamps"] = "rect", ["lampInner"] = 0.62, ["hood"] = "raised", ["grille"] = "gate", ["grilleBars"] = 3, ["bumper"] = "blade",
                ["rim"] = "steel", ["front"] = "tall", ["visor"] = "visor", ["trim"] = "Chrome", ["load"] = "slide", ["loadW"] = 2.4, ["loadY"] = 1.16,
                ["loadH"] = 0.4, ["axles"] = 1, ["fuel"] = "none", ["locker"] = "both", ["stack"] = "none", ["gear"] = "none", ["topper"] = "beacons",
                ["drive"] = "rear",
            },
            Paints = ["#c9241c", "#d9a51a", "#1f4a7a", "#e4e2da", "#17181a", "#2f6b4a"],
        },
        new("riwiera", "Riwiera convertible", "Open top", "coupe", "modern", new()
        {
            ["length"] = 4.76, ["width"] = 1.89, ["height"] = 1.39, ["wheelbase"] = 2.82, ["frontOverhang"] = 0.88, ["clearance"] = 0.15,
            ["wheelRadius"] = 0.345, ["tyreWidth"] = 0.255, ["screenBase"] = 0.66, ["screenRun"] = 0.72, ["rearBase"] = 0.3, ["rearRun"] = 0.6,
            ["pillarB"] = -0.36, ["noseY"] = 0.77, ["cowlY"] = 0.96, ["beltRearY"] = 0.99, ["tailY"] = 0.95, ["hoodArc"] = 0.24, ["charY"] = 0.8,
            ["charRise"] = 0.02, ["lampBottom"] = 0.61, ["lampTop"] = 0.715, ["bumperTop"] = 0.48, ["tailLampBottom"] = 0.72, ["tailLampTop"] = 0.84,
            ["tailLampInner"] = 0.4, ["rearBumperTop"] = 0.55, ["noseBow"] = 0.15, ["noseCorner"] = 0.28, ["noseLean"] = 0.05, ["noseRound"] = 0.05,
            ["tailBow"] = 0.09, ["tailCorner"] = 0.24, ["tailLean"] = 0.07, ["tailRound"] = 0.04, ["frontTaper"] = 0.08, ["rearTaper"] = 0.06,
            ["tumblehome"] = 0.29, ["shoulderIn"] = 0.075, ["shoulderH"] = 0.07, ["screenBow"] = 0.2,
        })
        {
            Own = new()
            {
                ["top"] = "open", ["cover"] = "cloth", ["leather"] = "tan", ["hood"] = "creases", ["lamps"] = "slim", ["lampInner"] = 0.56,
                ["grille"] = "mesh", ["grilleBars"] = 5, ["bumper"] = "body", ["rim"] = "ten", ["trim"] = "Chrome", ["rubStrip"] = false,
                ["handle"] = "body", ["mirror"] = "pod", ["exhaust"] = 2, ["archSquare"] = 2.1,
            },
            Paints = ["#24476b", "#d5d8d9", "#6d1a24", "#23282d", "#3d5a50", "#a98f6a"],
        },
        new("bryza", "Bryza roadster '92", "Open top", "coupe", "90s", new()
        {
            ["length"] = 3.95, ["width"] = 1.67, ["height"] = 1.22, ["wheelbase"] = 2.27, ["frontOverhang"] = 0.8, ["clearance"] = 0.14,
            ["wheelRadius"] = 0.295, ["tyreWidth"] = 0.19, ["screenBase"] = 0.62, ["screenRun"] = 0.42, ["rearBase"] = 0.12, ["rearRun"] = 0.3,
            ["pillarB"] = -0.5, ["noseY"] = 0.67, ["cowlY"] = 0.82, ["beltRearY"] = 0.83, ["tailY"] = 0.78, ["hoodArc"] = 0.24, ["charY"] = 0.69,
            ["charRise"] = 0, ["lampBottom"] = 0.5, ["lampTop"] = 0.6, ["bumperTop"] = 0.42, ["tailLampBottom"] = 0.56, ["tailLampTop"] = 0.68,
            ["tailLampInner"] = 0.55, ["rearBumperTop"] = 0.46, ["noseBow"] = 0.17, ["noseCorner"] = 0.28, ["noseLean"] = 0.07, ["noseRound"] = 0.07,
            ["tailBow"] = 0.12, ["tailCorner"] = 0.27, ["tailLean"] = 0.07, ["tailRound"] = 0.06, ["frontTaper"] = 0.09, ["rearTaper"] = 0.08,
            ["tumblehome"] = 0.25, ["shoulderIn"] = 0.08, ["shoulderH"] = 0.075, ["screenBow"] = 0.2, ["scallop"] = 0.006,
        })
        {
            Own = new()
            {
                ["top"] = "open", ["cover"] = "humps", ["leather"] = "none", ["hood"] = "dome", ["lamps"] = "popup", ["lampInner"] = 0.62,
                ["grille"] = "none", ["bumper"] = "body", ["rim"] = "five", ["trim"] = "Trim", ["seats"] = 2, ["rubStrip"] = false, ["handle"] = "body",
                ["mirror"] = "pod", ["exhaust"] = 1, ["archSquare"] = 2,
            },
            Paints = ["#b3171b", "#1f4a7a", "#1f4a34", "#e4e3de", "#d9a51a", "#17181a"],
        },
        new("halny", "Halny targa '86", "Open top", "coupe", "80s", new()
        {
            ["length"] = 4.36, ["width"] = 1.8, ["height"] = 1.24, ["wheelbase"] = 2.42, ["frontOverhang"] = 0.92, ["clearance"] = 0.13,
            ["wheelRadius"] = 0.315, ["tyreWidth"] = 0.24, ["screenBase"] = 0.5, ["screenRun"] = 0.6, ["rearBase"] = 0.34, ["rearRun"] = 0.86,
            ["pillarB"] = -0.46, ["doorLean"] = 0.02, ["noseY"] = 0.68, ["cowlY"] = 0.86, ["beltRearY"] = 0.91, ["tailY"] = 0.84, ["wedge"] = 0.06,
            ["hoodArc"] = 0.26, ["charY"] = 0.73, ["charRise"] = 0.01, ["lampBottom"] = 0.5, ["lampTop"] = 0.61, ["bumperTop"] = 0.43,
            ["tailLampBottom"] = 0.6, ["tailLampTop"] = 0.73, ["tailLampInner"] = 0.2, ["rearBumperTop"] = 0.48, ["noseBow"] = 0.12, ["noseCorner"] = 0.2,
            ["noseLean"] = 0.08, ["noseRound"] = 0.03, ["tailBow"] = 0.07, ["tailCorner"] = 0.18, ["tailLean"] = 0.06, ["tailRound"] = 0.02,
            ["frontTaper"] = 0.08, ["rearTaper"] = 0.03, ["tumblehome"] = 0.3, ["roofPeak"] = 0.32, ["roofDropR"] = 0.05, ["shoulderIn"] = 0.06,
            ["flareRear"] = 0.045, ["flareFront"] = 0.025,
        })
        {
            Own = new()
            {
                ["top"] = "targa", ["leather"] = "cream", ["hood"] = "vents", ["lamps"] = "popup", ["lampInner"] = 0.6, ["grille"] = "none",
                ["bumper"] = "body", ["rim"] = "ringed", ["trim"] = "Trim", ["seats"] = 2, ["rubStrip"] = false, ["handle"] = "black", ["mirror"] = "box",
                ["wing"] = "lip", ["exhaust"] = 2, ["archSquare"] = 2.2,
            },
            Paints = ["#c9b27a", "#a3171b", "#e4e2da", "#1f3a5a", "#17181a", "#4f6b46"],
        },
        new("gromada", "Gromada minivan '97", "Buses", "estate", "90s", new()
        {
            ["length"] = 4.74, ["width"] = 1.85, ["height"] = 1.74, ["wheelbase"] = 2.88, ["frontOverhang"] = 0.92, ["clearance"] = 0.18,
            ["wheelRadius"] = 0.33, ["tyreWidth"] = 0.205, ["screenBase"] = 0.3, ["screenRun"] = 0.98, ["rearBase"] = 0.92, ["rearRun"] = 0.2,
            ["pillarB"] = 0, ["doorLean"] = 0.02, ["noseY"] = 0.86, ["cowlY"] = 1.08, ["beltRearY"] = 1.1, ["tailY"] = 1.08, ["hoodArc"] = 0.34,
            ["charY"] = 0.86, ["charRise"] = 0.01, ["lampBottom"] = 0.67, ["lampTop"] = 0.82, ["bumperTop"] = 0.56, ["tailLampBottom"] = 0.88,
            ["tailLampTop"] = 1.14, ["rearBumperTop"] = 0.56, ["noseLean"] = 0.08, ["noseRound"] = 0.05, ["noseBow"] = 0.15, ["noseCorner"] = 0.26,
            ["tailCorner"] = 0.14, ["tailBow"] = 0.05, ["frontTaper"] = 0.06, ["rearTaper"] = 0.03, ["tumblehome"] = 0.2, ["railRound"] = 0.1,
            ["roofPeak"] = 0.5, ["roofDropF"] = 0.08, ["roofDropR"] = 0.04, ["screenBow"] = 0.2,
        })
        {
            Own = new()
            {
                ["sliders"] = true, ["rows"] = 2, ["seats"] = 7, ["lamps"] = "rect", ["lampInner"] = 0.54, ["grille"] = "bars", ["grilleBars"] = 3,
                ["bumper"] = "body", ["rim"] = "five", ["trim"] = "Trim", ["cladding"] = false, ["rubStrip"] = true, ["handle"] = "body", ["mirror"] = "pod",
                ["rack"] = "rails", ["drive"] = "front", ["archSquare"] = 2.1,
            },
            Paints = ["#3f5f7a", "#6d1a24", "#2f4f42", "#b9b4a4", "#4a4f63", "#d5d8d9"],
        },
    ];
}
