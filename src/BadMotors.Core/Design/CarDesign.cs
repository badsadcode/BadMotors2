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
    /// <summary>The everyday type a character is derived from. For an everyday type: itself.</summary>
    public string Kind { get; set; } = "sedan";
    public string Era { get; set; } = "80s";
    public string Purpose { get; set; } = "civilian";
    public string Paint { get; set; } = "#888888";
    /// <summary>100 is new, 0 a wreck.</summary>
    public double Condition { get; set; } = 100;
    /// <summary>0 is clean, 100 filthy.</summary>
    public double Dirt { get; set; }
    /// <summary>What's painted on it; "auto" leaves that to the job.</summary>
    public string Livery { get; set; } = "auto";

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
    /// <summary>"fit" for doors that people fit through, "drawn" to leave them as the type has them.</summary>
    public string DoorFit { get; set; } = "fit";
    /// <summary>Widths of the doors, along their foot. A recipe can ask for them; a finished design says what they are.</summary>
    public double? FrontDoor { get; set; }
    public double? RearDoor { get; set; }
    /// <summary>How far the pillar of a crew cab stands ahead of its usual place.</summary>
    internal double PillarShift { get; set; }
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

    // ---- choices only some cars have. Those that make no sense on a car are removed by the designer, see Applies
    public string Tails { get; set; } = "wide";
    public string Tow { get; set; } = "none";
    public string Cover { get; set; } = "none";
    public string Topper { get; set; } = "none";
    public string Spear { get; set; } = "none";
    public string Skirts { get; set; } = "none";
    public string Rack { get; set; } = "none";
    public string Bull { get; set; } = "none";
    public string Steps { get; set; } = "none";
    public string Poptop { get; set; } = "none";
    public string Camper { get; set; } = "none";
    public string Awning { get; set; } = "none";
    public string Shell { get; set; } = "complete";
    public string Armour { get; set; } = "none";
    public string Ram { get; set; } = "none";
    public string Spikes { get; set; } = "none";
    public string Blower { get; set; } = "none";
    public string Pipes { get; set; } = "none";
    public string Aerials { get; set; } = "none";
    /// <summary>How far the body is raised above its wheels.</summary>
    public double Lift { get; set; }
    /// <summary>Tyres this much larger than the arches were made for.</summary>
    public double Oversize { get; set; } = 1;
    /// <summary>Height of the tail fins.</summary>
    public double Fin { get; set; }

    // ---- bodies of their own kind
    public bool PanelVan { get; set; }
    /// <summary>A van with windows and seats all the way back.</summary>
    public bool Glazed { get; set; }
    /// <summary>Rows of seats behind the front ones, when there's more than one.</summary>
    public int? Rows { get; set; }
    /// <summary>A van's sliding door, on the right only.</summary>
    public bool SideDoor { get; set; }
    /// <summary>Back doors that slide instead of swinging.</summary>
    public bool Sliders { get; set; }
    /// <summary>A kitchen and a bed in the back of a van.</summary>
    public bool Galley { get; set; }
    /// <summary>Depth of a pickup's bed.</summary>
    public double Bed { get; set; }
    public bool Cladding { get; set; }
    public string EngineAt { get; set; } = "front";
    /// <summary>front, rear or all, or null for what's usual.</summary>
    public string? Drive { get; set; }
    /// <summary>Air for an engine behind the seats.</summary>
    public bool Intakes { get; set; }
    public bool Louvres { get; set; }
    public bool Rollbar { get; set; }
    /// <summary>Army paint: no shine.</summary>
    public bool Matte { get; set; }
    /// <summary>A field car: hardware you can reach with cold hands.</summary>
    public bool Field { get; set; }
    public bool Winch { get; set; }
    public bool RoofRing { get; set; }

    // ---- windows
    /// <summary>A window behind the back door, in cars whose roof doesn't run on to the tail.</summary>
    public bool SixLight { get; set; }
    /// <summary>A coupe's side window that reaches the rear pillar.</summary>
    public bool LongQuarter { get; set; }
    /// <summary>No glass at the back.</summary>
    public bool Blind { get; set; }
    /// <summary>Width of the paint round the rearmost side window and round the rear window, if it isn't the usual.</summary>
    public double? QuarterPane { get; set; }
    public double? RearPane { get; set; }
    /// <summary>Radius of rounded window corners, or 0 for sharp ones.</summary>
    public double SoftGlass { get; set; }
    public bool SplitScreen { get; set; }

    // ---- trimmings
    /// <summary>The ring round a single lamp. Without one the lamp sits in a square of paint.</summary>
    public Material? LampRing { get; set; }
    /// <summary>"fender" for lamps that grow out of a fender.</summary>
    public string? LampOn { get; set; }
    public bool LampPaint { get; set; }
    public bool Blinkers { get; set; }
    public bool Bullets { get; set; }
    public bool BumperPaint { get; set; }
    public bool BrightGrille { get; set; }
    /// <summary>The rain gutter round the roof, or null.</summary>
    public Material? Gutter { get; set; }
    public double GutterLip { get; set; } = 1;
    public bool FenderTrim { get; set; }
    public bool FoldedTop { get; set; } = true;
    /// <summary>How far a spare wheel and the number plate on the tail are off the middle.</summary>
    public double SpareX { get; set; }
    public double PlateX { get; set; }

    // ---- colours of its own
    public string? Canvas { get; set; }
    public string? Paint2 { get; set; }
    public string? WheelPaint { get; set; }

    // ---- free-standing fenders and other old bodies
    /// <summary>none, bolted (flat ones on the side of the body) or round (standing free over the wheels).</summary>
    public string Wings { get; set; } = "none";
    /// <summary>The kind of fender from before the war, or null: blade (a thin curved sheet) or full (a rounded shell).</summary>
    public string? Fender { get; set; }
    /// <summary>A plated shell round the radiator.</summary>
    public bool Radiator { get; set; }
    /// <summary>Width at the radiator and at the tail compared with the cabin, for cars with a fender.</summary>
    public double Prow { get; set; } = 1;
    public double Stern { get; set; } = 1;
    /// <summary>Height of the running board, if it isn't the usual.</summary>
    public double? StepY { get; set; }
    /// <summary>Radius of the opening in a body whose wheels stand beside it.</summary>
    public double? BodyArch { get; set; }
    public double? ArchR { get; set; }
    /// <summary>A cab with the engine under it.</summary>
    public bool Forward { get; set; }
    /// <summary>Its doors reach forward over the front wheels, as they do wherever you sit above them.</summary>
    public bool DoorsOverWheels => Forward || (DoorFit == "fit" && IsPickup && ScreenBase < -0.1);
    public bool Snub { get; set; }
    /// <summary>A body folded from flat plates.</summary>
    public bool Facet { get; set; }

    // ---- trucks
    /// <summary>The body on the frame behind the cab, or null for anything that isn't a truck.</summary>
    public string? Load { get; set; }
    /// <summary>Height of its floor and of its sides, its width, and its top if that isn't the usual.</summary>
    public double LoadY { get; set; }
    public double LoadH { get; set; } = 0.5;
    public double? LoadW { get; set; }
    public double? LoadTop { get; set; }
    /// <summary>Axles at the back.</summary>
    public int Axles { get; set; } = 1;
    /// <summary>Two wheels on each end of the back axles.</summary>
    public bool Twin { get; set; }
    public string Cargo { get; set; } = "none";
    public string Aboard { get; set; } = "none";
    public string Fuel { get; set; } = "none";
    public string Stack { get; set; } = "none";
    public string Gear { get; set; } = "none";
    public string Locker { get; set; } = "none";
    public string Front { get; set; } = "none";
    public string Visor { get; set; } = "none";

    // ---- big rigs, see stage five
    public string Trailer { get; set; } = "none";
    public double TrailerL { get; set; }
    /// <summary>Length of the bunk behind the cab.</summary>
    public double Sleeper { get; set; }
    public double? TallSleeper { get; set; }
    public bool Us { get; set; }
    public bool Quarter { get; set; }
    public string? Dress { get; set; }

    // ---- things that aren't cars
    /// <summary>What draws it, see <see cref="CarType.Shape"/>. Null for a car.</summary>
    public string? Shape { get; set; }
    /// <summary>What kind of semi-trailer it is, see <see cref="SemiPlan.Kind"/>.</summary>
    public string? Carries { get; set; }
    /// <summary>How a train gets its current from above, and what hangs under its floor.</summary>
    public string Current { get; set; } = "none";
    public string Under { get; set; } = "none";
    /// <summary>The number of window bays.</summary>
    public double? Windows { get; set; }
    /// <summary>Width of a crawler track, length of the arm of an excavator, width of a bucket or a blade, and height of a forklift's mast.</summary>
    public double? Shoe { get; set; }
    public double? Arm { get; set; }
    public double? Bucket { get; set; }
    public double? Blade { get; set; }
    public double? Mast { get; set; }
    /// <summary>For aircraft: depth of the wing from front to back, width of the body, and how wide the rotor reaches.</summary>
    public double? Chord { get; set; }
    public double? Body { get; set; }
    public double? Rotor { get; set; }
    /// <summary>How far a boat reaches below the water.</summary>
    public double? Draught { get; set; }
    /// <summary>Where a boat has its name, if it isn't at the stern: on the tower, low along the side, or on the wall above the side.</summary>
    public bool Tower { get; set; }
    public bool Banner { get; set; }
    public bool Broadside { get; set; }
    /// <summary>How long, high or large a part of the vehicle is, where 1 is as usual. See <see cref="Proportion"/>.</summary>
    public double? Nose { get; set; }
    public double? Tail { get; set; }
    public double? Upper { get; set; }
    public double? Turret { get; set; }
    public double? Gun { get; set; }
    public double? Fins { get; set; }
    public double? Engines { get; set; }
    public double? Chimney { get; set; }
    public double? Dish { get; set; }
    public double? Hull { get; set; }
    /// <summary>What a vehicle from the future carries, and how it's fitted out.</summary>
    public string Arms { get; set; } = "none";
    public string Payload { get; set; } = "none";
    public string Thrusters { get; set; } = "four";
    public string TailShape { get; set; } = "twin";
    public string WingShape { get; set; } = "swept";
    public string Fittings { get; set; } = "plain";
    /// <summary>What a pusher has in front of it, and what a barge is loaded with.</summary>
    public string? Push { get; set; }
    public string? Freight { get; set; }
    /// <summary>"paint2" for a machine with rims in its second colour. Usually they have the first.</summary>
    public string? Frame { get; set; }
    public bool Sidecar { get; set; }
    /// <summary>A helicopter with a winch.</summary>
    public bool Rescue { get; set; }
    /// <summary>False for something that only has a number if the recipe gives it one.</summary>
    public bool Numbered { get; set; } = true;
    /// <summary>A bus with a joint in the middle, and one that lives on wires.</summary>
    public bool Bendy { get; set; }
    public bool Trolley { get; set; }
    /// <summary>The number that the recipe asks for, for the blind of a bus.</summary>
    public string? LineNumber { get; set; }
    /// <summary>What its machinery does all day, as a word for a button. Null for the usual ones.</summary>
    public string? Work { get; set; }
    /// <summary>Words on its destination board, which it also wears as a company name.</summary>
    public string? Sign { get; set; }

    /// <summary>How far an aircraft with a tail wheel points up when it stands, in radians.</summary>
    internal double Tilt { get; set; }

    /// <summary>The paint template, when the size of the vehicle doesn't say how large that is.</summary>
    internal PaintSheet? Sheet { get; set; }

    public bool IsPickup => Cab is not null;
    public bool IsTruck => Load is not null;
    public bool IsCoupe => Doors == 2;
    /// <summary>A pickup or truck with a second row of seats.</summary>
    public bool HasCrewCab => IsPickup && Doors == 4;
    public bool RearEngine => EngineAt == "rear";
    public bool RoundWings => Wings == "round";
    /// <summary>No roof at all, or none over the front seats.</summary>
    public bool IsOpen => Top is "open" or "targa";
    /// <summary>A bed or box with sides stands between the back wheels of an old truck; every other body is a wide deck above them.</summary>
    public bool BedBetweenWheels => Load is "planks" or "canvas" or "express";

    public Material TrimMaterial => Trim == "Chrome" ? Material.Chrome : Material.Trim;
    public Material SeatMaterial => Leather == "none" ? Material.Interior : Material.Leather;

    // ---- by name, for sliders and recipes
    private static readonly Dictionary<string, PropertyInfo> ByKey = typeof(CarDesign).GetProperties().Where(p => p.CanWrite).ToDictionary(p => JsonNamingPolicy.CamelCase.ConvertName(p.Name));
    private static readonly CarDesign Plain = new();
    private HashSet<string> _removed = [];

    public static bool IsKnown(string key) => ByKey.ContainsKey(key);

    /// <summary>False for a setting that makes no sense on this car, such as tail fins on a truck.</summary>
    public bool Applies(string key) => ByKey.ContainsKey(key) && !_removed.Contains(key);

    /// <summary>Takes settings off this car. They keep a value that does nothing.</summary>
    public void Remove(params ReadOnlySpan<string> keys)
    {
        foreach (string key in keys)
        {
            ByKey[key].SetValue(this, ByKey[key].GetValue(Plain));
            _removed.Add(key);
        }
    }

    /// <summary>A number by its recipe name, or null if this car doesn't have it.</summary>
    public double? Number(string key) => Applies(key) && ByKey[key].GetValue(this) is { } v and (double or int) ? Convert.ToDouble(v) : null;

    /// <summary>A choice by its recipe name, or null.</summary>
    public string? Choice(string key) => Applies(key) ? ByKey[key].GetValue(this) as string : null;

    public void Set(string key, object value)
    {
        var p = ByKey[key];
        var type = Nullable.GetUnderlyingType(p.PropertyType) ?? p.PropertyType;
        p.SetValue(this, type == value.GetType() ? value : type.IsEnum ? Enum.Parse(type, (string)value) : Convert.ChangeType(value, type));
    }

    public void Set(IEnumerable<KeyValuePair<string, object>> values)
    {
        foreach (var (key, value) in values) Set(key, value);
    }

    public CarDesign Clone()
    {
        var copy = (CarDesign)MemberwiseClone();
        copy._removed = [.. _removed];
        return copy;
    }
}
