using System.Reflection;
using System.Text.Json;

namespace BadMotors.Core;

/// <summary>
/// Every number and choice the builder needs for one car, in metres unless noted. The values here are the plain 1980s-ish sedan all cars start from;
/// <see cref="Designer"/> turns a recipe into one of these. In recipes, a property goes by its name with a small first letter.
/// </summary>
public sealed class CarDesign
{
    // ---- what it is
    public string Type { get; set; } = "sedan";
    /// <summary>The everyday type this one is derived from. For an everyday type: itself.</summary>
    public string Kind { get; set; } = "sedan";
    public string Era { get; set; } = "80s";
    public string Purpose { get; set; } = "civilian";
    public string Paint { get; set; } = "#888888";

    // ---- bones
    public double Length { get; set; } = 4.5;
    public double Width { get; set; } = 1.74;
    public double Height { get; set; } = 1.41;
    public double Wheelbase { get; set; } = 2.65;
    public double FrontOverhang { get; set; } = 0.82;
    public double Clearance { get; set; } = 0.2;
    public double WheelRadius { get; set; } = 0.325;
    public double TyreWidth { get; set; } = 0.2;
    public int Doors { get; set; } = 4;
    public int Seats { get; set; } = 4;
    public double PillarB { get; set; } = -0.05;
    public double DoorLean { get; set; } = 0.16;
    /// <summary>A hatchback or estate: the roof runs on to the tail.</summary>
    public bool ShortDeck { get; set; }
    /// <summary>Length of a pickup's cab, or null for everything without a bed.</summary>
    public double? Cab { get; set; }

    // ---- side view
    public double NoseY { get; set; } = 0.76;
    public double CowlY { get; set; } = 0.93;
    public double BeltRearY { get; set; } = 0.96;
    public double TailY { get; set; } = 0.95;
    public double BeltDip { get; set; }
    public double HoodArc { get; set; } = 0.14;
    public double ScreenBase { get; set; } = 0.5;
    public double ScreenRun { get; set; } = 0.62;
    public double RearBase { get; set; } = 0.12;
    public double RearRun { get; set; } = 0.5;
    public double RoofPeak { get; set; } = 0.45;
    public double RoofDropF { get; set; } = 0.05;
    public double RoofDropR { get; set; } = 0.06;

    // ---- plan view
    public double FrontTaper { get; set; } = 0.08;
    public double RearTaper { get; set; } = 0.08;
    public double NoseBow { get; set; } = 0.09;
    public double TailBow { get; set; } = 0.06;
    public double NoseCorner { get; set; } = 0.2;
    public double TailCorner { get; set; } = 0.18;

    // ---- sections
    public double SillTuck { get; set; } = 0.05;
    public double Scallop { get; set; } = 0.014;
    public double ShoulderIn { get; set; } = 0.05;
    public double ShoulderH { get; set; } = 0.05;
    public double Tumblehome { get; set; } = 0.25;
    public double BeltLedge { get; set; } = 0.02;
    public double GlassBow { get; set; } = 0.015;
    public double RailRound { get; set; } = 0.05;
    public double RoofCrown { get; set; } = 0.035;
    public double RoofTaper { get; set; } = 0.06;
    public double HoodCrown { get; set; } = 0.03;
    public double HoodPeak { get; set; } = 0.008;
    public double HoodDome { get; set; } = 0.01;
    public double DeckCrown { get; set; } = 0.02;
    public double ScreenBow { get; set; } = 0.14;
    public double RearBow { get; set; } = 0.12;
    public double ScreenCurve { get; set; } = 0.02;
    public double PillarLean { get; set; } = 0.02;

    // ---- the design lines
    public double CharY { get; set; } = 0.76;
    public double CharRise { get; set; } = 0.02;
    public bool CharSharp { get; set; } = true;
    public double Sill { get; set; } = 0.09;
    public double LampBottom { get; set; } = 0.56;
    public double LampTop { get; set; } = 0.69;
    public double BumperTop { get; set; } = 0.5;
    public double TailLampBottom { get; set; } = 0.62;
    public double TailLampTop { get; set; } = 0.79;
    public double RearBumperTop { get; set; } = 0.54;
    public double LampInner { get; set; } = 0.6;
    public double TailLampInner { get; set; } = 0.5;
    public double EndLift { get; set; } = 0.03;
    public double NoseLean { get; set; } = 0.04;
    public double NoseRound { get; set; } = 0.02;
    public double TailLean { get; set; } = 0.05;
    public double TailRound { get; set; } = 0.02;
    public double NoseDip { get; set; }
    public double TailDip { get; set; }
    /// <summary>How much the finished body is blown up: 0 is folded sheet, 1 a balloon.</summary>
    public double Round { get; set; }

    // ---- wheels
    public double ArchGap { get; set; } = 0.04;
    public double ArchLip { get; set; } = 0.035;
    public double ArchSquare { get; set; } = 2.2;
    public double FlareFront { get; set; } = 0.012;
    public double FlareRear { get; set; } = 0.012;
    public double WheelInset { get; set; } = 0.02;
    /// <summary>Edges sharper than this many degrees show as a crease.</summary>
    public double Crease { get; set; } = 32;

    // ---- parts: numbers
    /// <summary>1 when the lamps run round the corner of the body.</summary>
    public double LampWrap { get; set; }
    public double GrilleBars { get; set; } = 5;
    public double PillarW { get; set; } = 0.05;
    public bool RubStrip { get; set; }
    public int Exhaust { get; set; } = 1;
    /// <summary>How far the nose may drop below the top of the wheels.</summary>
    public double Wedge { get; set; }

    // ---- parts: choices, see CarOptions
    public string Bumper { get; set; } = "blade";
    public string Lamps { get; set; } = "rect";
    public string Grille { get; set; } = "bars";
    public string Mouth { get; set; } = "slot";
    public string Rim { get; set; } = "steel";
    /// <summary>Chrome or Trim (black): the material of window frames, lamp rims and mirrors.</summary>
    public string Trim { get; set; } = "Chrome";
    public string Mirror { get; set; } = "box";
    public string Handle { get; set; } = "chrome";
    public string Hood { get; set; } = "none";
    public string Cowl { get; set; } = "none";
    public string Scoop { get; set; } = "none";
    public string Stripes { get; set; } = "none";
    public string Wing { get; set; } = "none";
    public string Top { get; set; } = "hard";
    public string Leather { get; set; } = "none";
    public string Spare { get; set; } = "none";
    public string Duo { get; set; } = "none";
    public string Tyres { get; set; } = "road";

    // ---- only for bodies of later stages. The skin already knows them
    /// <summary>Free-standing fenders from before the war, or null.</summary>
    public string? Fender { get; set; }
    /// <summary>Width at the radiator and at the tail compared with the cabin, for cars with a fender.</summary>
    public double Prow { get; set; } = 1;
    public double Stern { get; set; } = 1;
    /// <summary>Radius of the opening in a body whose wheels stand beside it.</summary>
    public double? BodyArch { get; set; }
    public double? ArchR { get; set; }
    /// <summary>A cab with the engine under it.</summary>
    public bool Forward { get; set; }
    public bool Snub { get; set; }
    /// <summary>A body folded from flat plates.</summary>
    public bool Facet { get; set; }

    public bool IsPickup => Cab is not null;

    public Material TrimMaterial => Trim == "Chrome" ? Material.Chrome : Material.Trim;

    // ---- by name, for sliders and recipes
    private static readonly Dictionary<string, PropertyInfo> ByKey = typeof(CarDesign).GetProperties().Where(p => p.CanWrite).ToDictionary(p => JsonNamingPolicy.CamelCase.ConvertName(p.Name));

    public static bool Has(string key) => ByKey.ContainsKey(key);

    /// <summary>A number by its recipe name, or null if this car doesn't have it.</summary>
    public double? Number(string key) => ByKey.TryGetValue(key, out var p) && p.GetValue(this) is { } v and (double or int) ? Convert.ToDouble(v) : null;

    /// <summary>A choice by its recipe name, or null.</summary>
    public string? Choice(string key) => ByKey.TryGetValue(key, out var p) ? p.GetValue(this) as string : null;

    public void Set(string key, object value)
    {
        var p = ByKey[key];
        var type = Nullable.GetUnderlyingType(p.PropertyType) ?? p.PropertyType;
        p.SetValue(this, type == value.GetType() ? value : Convert.ChangeType(value, type));
    }

    public CarDesign Clone() => (CarDesign)MemberwiseClone();
}
