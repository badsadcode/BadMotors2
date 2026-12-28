namespace BadMotors.Core;

/// <summary>
/// A design language: what a decade does to a car. `Nudges` are added to the numbers of the type, `Choices` replace what it had.
/// </summary>
/// <param name="Paints">Six colours of the time; the seed picks one, seed 0 takes the first for a sedan, the second for a coupe and so on.</param>
/// <param name="RimSize">Radius of the rim compared with the whole wheel.</param>
public sealed record CarEra(string Id, string Label, double RimSize, string[] Paints, Dictionary<string, double> Nudges, Dictionary<string, object> Choices)
{
    /// <summary>In the order of the calendar.</summary>
    public static readonly CarEra[] All =
    [
        new("20s", "1920s", 0.76, ["#1b1c1d", "#2a3b33", "#4a1f22", "#23303f", "#6a5a3e", "#3b3f42"],
            new() { ["width"] = -0.14, ["height"] = 0.17, ["noseY"] = 0.13, ["cowlY"] = 0.08, ["beltRearY"] = 0.07, ["tailY"] = 0.0, ["lampTop"] = 0.05,
            ["wheelRadius"] = 0.035, ["tyreWidth"] = -0.055, ["screenRun"] = -0.36, ["rearRun"] = -0.3, ["screenBase"] = 0.06, ["noseLean"] = -0.03,
            ["noseRound"] = -0.005, ["tailLean"] = -0.03, ["noseCorner"] = -0.08, ["tailCorner"] = -0.04, ["noseBow"] = -0.06, ["tailBow"] = -0.02,
            ["tumblehome"] = -0.09, ["shoulderIn"] = 0.0, ["shoulderH"] = 0.0, ["hoodCrown"] = 0.02, ["roofCrown"] = 0.012, ["roofDropF"] = -0.02,
            ["roofDropR"] = -0.02, ["screenBow"] = -0.09, ["screenCurve"] = -0.02, ["archLip"] = -0.015, ["scallop"] = -0.01, ["clearance"] = 0.04,
            ["charY"] = 0.06, ["charRise"] = -0.02, ["hoodPeak"] = -0.008, ["hoodDome"] = -0.01, },
            new() { ["bumper"] = "bars", ["lamps"] = "pods", ["lampInner"] = 0.8, ["grille"] = "slots", ["grilleBars"] = 11, ["rim"] = "artillery", ["trim"] = "Chrome",
            ["mirror"] = "round", ["handle"] = "chrome", ["crease"] = 36, ["charSharp"] = false, ["flareFront"] = 0, ["flareRear"] = 0, ["pillarW"] = 0.055,
            ["archSquare"] = 2, ["hood"] = "hinged", ["cowl"] = "none", }),
        new("30s", "1930s", 0.68, ["#3a1518", "#1f3a38", "#1f2a3d", "#8a7f66", "#191b1d", "#4b5a4a"],
            new() { ["width"] = -0.11, ["height"] = 0.1, ["noseY"] = 0.09, ["cowlY"] = 0.04, ["beltRearY"] = 0.03, ["tailY"] = -0.04, ["lampTop"] = 0.05,
            ["wheelRadius"] = 0.025, ["tyreWidth"] = -0.04, ["screenRun"] = -0.26, ["rearRun"] = -0.05, ["noseLean"] = 0.03, ["noseRound"] = 0.05,
            ["tailLean"] = 0.02, ["tailRound"] = 0.04, ["noseCorner"] = 0.0, ["tailCorner"] = 0.05, ["noseBow"] = 0.0, ["tumblehome"] = -0.01,
            ["shoulderIn"] = 0.03, ["shoulderH"] = 0.03, ["hoodCrown"] = 0.02, ["roofCrown"] = 0.025, ["roofDropF"] = 0.01, ["roofDropR"] = 0.03,
            ["screenBow"] = -0.05, ["railRound"] = 0.035, ["archLip"] = -0.012, ["clearance"] = 0.02, ["charY"] = 0.04, ["charRise"] = -0.05,
            ["hoodPeak"] = -0.008, },
            new() { ["bumper"] = "blade", ["lamps"] = "pods", ["lampInner"] = 0.7, ["grille"] = "slots", ["grilleBars"] = 13, ["rim"] = "wire", ["trim"] = "Chrome",
            ["mirror"] = "round", ["handle"] = "chrome", ["crease"] = 44, ["charSharp"] = false, ["flareFront"] = 0, ["flareRear"] = 0, ["pillarW"] = 0.05,
            ["archSquare"] = 2, ["hood"] = "hinged", ["cowl"] = "none", }),
        new("40s", "1940s", 0.58, ["#2c3a33", "#4a1f22", "#23303f", "#6b6450", "#3a3d3c", "#7d7a66"],
            new() { ["rearRun"] = -0.04, ["roofDropF"] = 0.01, ["roofDropR"] = 0.02, ["noseY"] = 0.04, ["tailY"] = -0.04, ["lampTop"] = 0.03, ["width"] = -0.08,
            ["height"] = 0.05, ["tumblehome"] = 0.03, ["screenRun"] = -0.2, ["shoulderIn"] = 0.045, ["shoulderH"] = 0.04, ["noseLean"] = 0.01,
            ["wheelRadius"] = 0.015, ["tyreWidth"] = -0.035, ["noseRound"] = 0.05, ["tailRound"] = 0.03, ["noseCorner"] = 0.05, ["tailCorner"] = 0.05,
            ["noseBow"] = 0.03, ["hoodDome"] = 0.02, ["hoodCrown"] = 0.015, ["roofCrown"] = 0.02, ["archLip"] = -0.01, ["charY"] = 0.02, ["charRise"] = -0.06,
            ["railRound"] = 0.03, },
            new() { ["bumper"] = "blade", ["lamps"] = "round", ["lampInner"] = 0.66, ["grille"] = "mesh", ["grilleBars"] = 9, ["rim"] = "hubcap", ["trim"] = "Chrome",
            ["mirror"] = "round", ["handle"] = "chrome", ["crease"] = 44, ["charSharp"] = false, ["flareFront"] = 0, ["flareRear"] = 0, ["pillarW"] = 0.045,
            ["archSquare"] = 2, ["hood"] = "spine", ["cowl"] = "none", }),
        new("50s", "1950s", 0.58, ["#5fa8a6", "#e8dcc0", "#c9584c", "#9cc2a8", "#7fa9c9", "#1a1b1d"],
            new() { ["rearRun"] = 0.02, ["roofDropF"] = 0.012, ["roofDropR"] = 0.02, ["noseY"] = 0.045, ["tailY"] = -0.01, ["lampTop"] = 0.035, ["width"] = -0.03,
            ["height"] = 0.05, ["tumblehome"] = 0.03, ["screenRun"] = -0.1, ["screenBow"] = 0.05, ["shoulderIn"] = 0.035, ["shoulderH"] = 0.035,
            ["noseLean"] = -0.01, ["wheelRadius"] = 0.012, ["tyreWidth"] = -0.032, ["noseRound"] = 0.04, ["tailRound"] = 0.02, ["noseCorner"] = 0.03,
            ["tailCorner"] = 0.02, ["noseBow"] = 0.02, ["hoodDome"] = 0.018, ["hoodCrown"] = 0.012, ["roofCrown"] = 0.018, ["archLip"] = -0.01, ["charY"] = 0.02,
            ["charRise"] = -0.03, ["railRound"] = 0.025, ["noseDip"] = 0.03, },
            new() { ["bumper"] = "blade", ["lamps"] = "hooded", ["lampInner"] = 0.68, ["grille"] = "big", ["grilleBars"] = 6, ["rim"] = "hubcap", ["trim"] = "Chrome",
            ["mirror"] = "round", ["handle"] = "chrome", ["crease"] = 44, ["charSharp"] = false, ["flareFront"] = 0, ["flareRear"] = 0, ["pillarW"] = 0.042,
            ["archSquare"] = 2, ["hood"] = "spine", ["cowl"] = "slots", }),
        new("60s", "1960s", 0.6, ["#9fb9b0", "#c9b98f", "#7a1f22", "#e4dcc8", "#3f5a73", "#5b6b4d"],
            new() { ["rearRun"] = -0.08, ["roofDropF"] = -0.012, ["roofDropR"] = -0.02, ["noseY"] = 0.02, ["tailY"] = -0.03, ["lampTop"] = 0.03, ["lampBottom"] = -0.01,
            ["width"] = -0.06, ["cowlY"] = -0.01, ["height"] = 0.0, ["tumblehome"] = 0.02, ["screenRun"] = -0.08, ["shoulderIn"] = 0.03, ["shoulderH"] = 0.03,
            ["noseLean"] = -0.02, ["wheelRadius"] = 0.005, ["tyreWidth"] = -0.03, ["noseRound"] = 0.03, ["hoodDome"] = 0.015, ["archLip"] = -0.01,
            ["charY"] = 0.02, ["charRise"] = -0.05, },
            new() { ["bumper"] = "blade", ["lamps"] = "round", ["lampInner"] = 0.62, ["grille"] = "mesh", ["grilleBars"] = 7, ["rim"] = "hubcap", ["trim"] = "Chrome",
            ["mirror"] = "round", ["handle"] = "chrome", ["crease"] = 40, ["flareFront"] = 0, ["flareRear"] = 0, ["pillarW"] = 0.035, ["archSquare"] = 2,
            ["hood"] = "spine", ["cowl"] = "slots", }),
        new("70s", "1970s", 0.61, ["#b5561f", "#c79a2e", "#5e6a35", "#6d3322", "#d8cfb4", "#2f5a6a"],
            new() { ["noseLean"] = -0.045, ["noseY"] = 0.01, ["width"] = -0.04, ["screenRun"] = -0.05, ["roofDropR"] = -0.025, ["roofDropF"] = -0.02, ["rearRun"] = -0.12,
            ["scallop"] = 0.004, ["noseBow"] = -0.035, ["tailBow"] = -0.02, ["noseCorner"] = -0.07, ["tailCorner"] = -0.06, ["noseRound"] = -0.015,
            ["shoulderIn"] = -0.012, ["tyreWidth"] = -0.02, ["tumblehome"] = 0.02, ["hoodPeak"] = 0.004, },
            new() { ["bumper"] = "blade", ["lamps"] = "twin", ["lampInner"] = 0.5, ["grille"] = "bars", ["grilleBars"] = 6, ["rim"] = "steel", ["trim"] = "Chrome",
            ["mirror"] = "box", ["handle"] = "chrome", ["crease"] = 28, ["pillarW"] = 0.04, ["archSquare"] = 2.4, ["rubStrip"] = true, ["hood"] = "raised",
            ["cowl"] = "slots", }),
        new("80s", "1980s", 0.63, ["#8f1d1f", "#c9ccce", "#23395a", "#4a4d50", "#d9d4c4", "#5a2c33"],
            new() { ["noseLean"] = 0.03, ["noseBow"] = -0.04, ["tailBow"] = -0.03, ["noseCorner"] = -0.08, ["tailCorner"] = -0.07, ["noseRound"] = -0.015,
            ["shoulderIn"] = -0.015, ["shoulderH"] = -0.01, ["scallop"] = 0.004, ["roofCrown"] = -0.012, ["hoodCrown"] = -0.01, ["noseY"] = -0.02,
            ["tailY"] = 0.02, ["rearRun"] = -0.1, ["roofDropF"] = -0.02, ["roofDropR"] = -0.025, ["screenBow"] = -0.04, },
            new() { ["bumper"] = "plastic", ["lamps"] = "rect", ["lampInner"] = 0.55, ["grille"] = "bars", ["grilleBars"] = 4, ["rim"] = "cover", ["trim"] = "Trim",
            ["mirror"] = "box", ["handle"] = "black", ["crease"] = 24, ["archSquare"] = 2.8, ["rubStrip"] = true, ["flareFront"] = 0.016, ["flareRear"] = 0.016,
            ["hood"] = "ribs", ["cowl"] = "black", }),
        new("90s", "1990s", 0.65, ["#1f4a4c", "#6b1a2b", "#2b3f78", "#a9adb0", "#27402f", "#5c4a72"],
            new() { ["noseLean"] = 0.05, ["noseRound"] = 0.03, ["noseCorner"] = 0.05, ["tailCorner"] = 0.05, ["screenRun"] = 0.1, ["rearRun"] = -0.04,
            ["tailRound"] = 0.02, ["shoulderIn"] = 0.02, ["shoulderH"] = 0.02, ["roofDropF"] = 0.015, ["roofDropR"] = 0.01, ["noseY"] = -0.03, ["lampTop"] = -0.03,
            ["lampBottom"] = -0.01, ["roofCrown"] = 0.005, },
            new() { ["bumper"] = "body", ["lamps"] = "rect", ["lampWrap"] = 1, ["lampInner"] = 0.56, ["grille"] = "bars", ["grilleBars"] = 2, ["rim"] = "five",
            ["trim"] = "Trim", ["mirror"] = "pod", ["handle"] = "black", ["crease"] = 44, ["charSharp"] = false, ["archSquare"] = 2, ["hood"] = "dome",
            ["cowl"] = "black", }),
        new("2000s", "2000s", 0.7, ["#8d949a", "#1b2a49", "#7d1a1c", "#2a2c2f", "#a8a18e", "#35556e"],
            new() { ["width"] = 0.05, ["height"] = 0.03, ["wheelRadius"] = 0.015, ["tyreWidth"] = 0.015, ["noseLean"] = 0.06, ["noseRound"] = 0.04, ["noseCorner"] = 0.08,
            ["tailCorner"] = 0.06, ["screenRun"] = 0.16, ["screenBase"] = -0.06, ["cowlY"] = 0.02, ["beltRearY"] = 0.04, ["tailY"] = 0.05, ["noseY"] = -0.01,
            ["roofDropF"] = 0.02, ["tailRound"] = 0.02, ["shoulderIn"] = 0.02, ["lampBottom"] = -0.01, ["flareFront"] = 0.012, ["flareRear"] = 0.014, },
            new() { ["bumper"] = "body", ["lamps"] = "swept", ["lampWrap"] = 1, ["lampInner"] = 0.6, ["grille"] = "mesh", ["grilleBars"] = 3, ["rim"] = "ten",
            ["trim"] = "Trim", ["mirror"] = "pod", ["handle"] = "body", ["crease"] = 40, ["archSquare"] = 2, ["hood"] = "creases", ["cowl"] = "black", }),
        new("modern", "Modern", 0.75, ["#d5d8d9", "#23282d", "#8c1c1f", "#1f4470", "#59636a", "#4d5547"],
            new() { ["width"] = 0.09, ["height"] = 0.03, ["wheelRadius"] = 0.035, ["tyreWidth"] = 0.03, ["noseLean"] = 0.03, ["noseRound"] = 0.04, ["noseCorner"] = 0.09,
            ["tailCorner"] = 0.08, ["screenRun"] = 0.18, ["screenBase"] = -0.04, ["cowlY"] = 0.05, ["beltRearY"] = 0.09, ["tailY"] = 0.1, ["noseY"] = 0.03,
            ["charY"] = 0.04, ["charRise"] = 0.03, ["scallop"] = 0.012, ["shoulderIn"] = 0.03, ["roofDropR"] = 0.03, ["roofDropF"] = 0.02, ["flareFront"] = 0.022,
            ["flareRear"] = 0.028, ["tailLampBottom"] = 0.07, ["tailLampTop"] = 0.07, ["lampTop"] = 0.0, ["lampBottom"] = 0.03, ["frontOverhang"] = 0.03,
            ["tumblehome"] = 0.03, ["hoodPeak"] = 0.008, },
            new() { ["bumper"] = "body", ["lamps"] = "slim", ["lampWrap"] = 1, ["lampInner"] = 0.6, ["grille"] = "big", ["grilleBars"] = 5, ["rim"] = "blade",
            ["trim"] = "Trim", ["mirror"] = "pod", ["handle"] = "flush", ["crease"] = 34, ["archSquare"] = 2, ["hood"] = "creases", ["cowl"] = "black", }),
    ];

    /// <summary>The time of bumper guards, before lamps for reversing.</summary>
    public static bool IsBefore1970(string era) => era is "20s" or "30s" or "40s" or "50s" or "60s";

    /// <summary>Before the eighties there was little plastic outside, and lamps had chrome round them.</summary>
    public static bool IsBefore1980(string era) => IsBefore1970(era) || era == "70s";

    public static CarEra Get(string id) => All.FirstOrDefault(e => e.Id == id) ?? throw new FormatException($"Unknown era \"{id}\". There are: {string.Join(", ", All.Select(e => e.Id))}.");
}
