namespace BadMotors.Core;

/// <summary>
/// Turns a recipe into a design: type, era, the character's own habits, job, seed, then the recipe's own settings,
/// and at last whatever is needed to keep the car possible.
/// </summary>
public static class Designer
{
    /// <summary>What only buses, machines, aircraft and boats have.</summary>
    private static readonly string[] NotOnCars = ["windows", "shoe", "arm", "bucket", "blade", "mast", "chord", "body", "rotor", "draught", "push", "freight",
        .. CarControl.All.Where(c => c.Group == "Proportions").Select(c => c.Key), .. CarOption.All.Where(o => o.Group == "Sci-fi").Select(o => o.Key)];
    /// <summary>Only trucks have these.</summary>
    private static readonly string[] TruckOnly = ["load", "aboard", "cargo", "fuel", "stack", "gear", "locker", "front", "visor"];
    /// <summary>What the Wasteland job bolts on, wherever the car itself has nothing yet.</summary>
    private static readonly (string Key, string Value)[] Scrap = [("armour", "plates"), ("ram", "spiked"), ("spikes", "spikes"), ("blower", "blower"), ("pipes", "side"), ("aerials", "whips"), ("topper", "loot")];
    private static readonly string[] Dusty = ["#7a6a4f", "#3b3a37", "#8a4a2b", "#5a5c48", "#77716a", "#6b2f22"];
    /// <summary>Everything that has to move along when a car is raised on its springs.</summary>
    private static readonly string[] Heights = ["height", "noseY", "cowlY", "beltRearY", "tailY", "charY", "lampTop", "lampBottom", "bumperTop", "tailLampTop", "tailLampBottom", "rearBumperTop"];

    public static CarDesign Design(CarRecipe recipe)
    {
        var era = CarEra.Get(recipe.Era);
        var type = CarType.Get(recipe.Type).In(era);
        Check(recipe, type);
        if (type.Shape is not null) return PlainDesigner.Design(recipe, type, era);

        var d = new CarDesign { Type = type.Id, Kind = type.Kind ?? type.Id, Era = era.Id, Purpose = recipe.Purpose ?? "civilian" };
        d.Set(type.Bones);
        if (!type.IsTruck) d.Remove(TruckOnly);
        if (type.Own?.ContainsKey("trailer") != true) d.Remove("trailer"); // only a tractor pulls one of those
        d.Remove(NotOnCars);
        if (d.Cab is null) d.Remove("cab");
        Dress(d, type, era);
        PutToWork(d);
        (d.Condition, d.Dirt) = type.Aged ?? (d.Purpose == "wasteland" ? (42, 50) : (100, 0));

        long seed = recipe.Seed ?? 0;
        if (seed != 0) Vary(d, new Rng(seed));
        d.Set((recipe.Set ?? []).Where(s => CarDesign.IsKnown(s.Key) && d.Applies(s.Key)));
        (d.Condition, d.Dirt) = (Maths.Clamp(d.Condition, 0, 100), Maths.Clamp(d.Dirt, 0, 100));
        LeaveOut(d, type);
        KeepPossible(d);
        DoorLayout.MakeRoom(d);
        LeaveOutMore(d, type);
        d.Paint = recipe.Paint ?? UsualPaint(d, type, era, seed);
        return d;
    }

    /// <summary>What this version can't build is refused, rather than built as something else.</summary>
    private static void Check(CarRecipe recipe, CarType type)
    {
        CarJob.Get(recipe.Purpose ?? "civilian");
        if (recipe.Lod is < 0 or > 2) throw new FormatException("The level of detail is 0, 1 or 2.");
        if (recipe.Paint is { } paint && !IsColour(paint)) throw new FormatException($"\"{paint}\" isn't a colour. Write it like #8f1d1f.");
        if (recipe.Ink is { } ink && !IsColour(ink)) throw new FormatException($"\"{ink}\" isn't a colour. Write it like #8f1d1f.");
        if (recipe.Art is { } art && !PictureGallery.IsId(art)) throw new FormatException($"\"{art}\" isn't the name of a painted picture.");
        foreach (var (key, value) in recipe.Set ?? [])
        {
            if (CarControl.ByKey.ContainsKey(key))
            {
                if (value is not double number || !double.IsFinite(number)) throw new FormatException($"The setting \"{key}\" has to be a number.");
            }
            else if (CarOption.ByKey.TryGetValue(key, out var option))
            {
                if (!option.Answers.Any(a => a.Id == value as string)) throw new FormatException($"\"{value}\" isn't an answer to \"{key}\" in this version. There are: {string.Join(", ", option.Answers.Select(a => a.Id))}.");
            }
            else throw new FormatException($"The setting \"{key}\" isn't in this version.");
        }
    }

    public static bool IsColour(string text) => text.Length == 7 && text[0] == '#' && text.Skip(1).All(char.IsAsciiHexDigit);

    // ---------------------------------------------------------------- era and job

    /// <summary>What the era does. It changes a plain type a lot, a character only a little.</summary>
    private static void Dress(CarDesign d, CarType type, CarEra era)
    {
        bool character = type.Own is not null, offroader = d.Kind == "offroader";
        double stiff = (d.Kind switch { "offroader" => 0.3, "van" or "pickup" => 0.5, _ => 1 }) * (character ? 0.35 : 1);
        foreach (var (key, nudge) in era.Nudges) d.Set(key, d.Number(key)!.Value + nudge * (IsShape(key) ? stiff : character ? 0.5 : 1));
        d.Set(era.Choices);
        if (CarEra.IsBefore1980(era.Id)) d.Cladding = false;
        if (offroader)
        {
            if (era.Id is not ("90s" or "2000s" or "modern")) d.Bumper = "steel";
            (d.Rim, d.Lamps, d.LampWrap, d.Hood) = ("offroad", "round", 0, "pressed");
        }
        if (!character) return;
        d.Set(type.Own!);
        if (d.Lamps is not ("slim" or "swept" or "quads" or "claws")) d.LampWrap = 0;
    }

    /// <summary>Numbers that shape the body, as opposed to those that give its size.</summary>
    private static bool IsShape(string key) => ContainsAny(key, "Corner", "Bow", "Lean", "Round", "Run", "tumble", "shoulder") || key.EndsWith('Y');

    private static void PutToWork(CarDesign d)
    {
        switch (d.Purpose)
        {
            case "expedition" or "rally": // higher, on other wheels
                d.Clearance += 0.05;
                d.ArchGap += 0.015;
                d.Rim = d.Purpose == "rally" ? "five" : "offroad";
                foreach (string key in Heights) d.Set(key, d.Number(key)!.Value + 0.04);
                break;
            case "police" or "taxi":
                if (d.Era is "40s" or "50s" or "60s" or "70s" or "80s") d.Rim = "steel";
                break;
            case "military":
                (d.Matte, d.Stripes) = (true, "none");
                if (d.Trim == "Chrome") d.Trim = "Trim";
                if (d.Handle == "chrome") d.Handle = "black";
                break;
            case "wasteland":
                (d.Matte, d.Stripes) = (true, "none");
                foreach (var (key, value) in Scrap)
                    if (d.Choice(key) == "none") d.Set(key, value);
                if (d.Tyres is "road" or "white" && !d.IsTruck) (d.Tyres, d.Lift, d.Oversize) = ("tractor", 0.3, 1.35);
                if (d.Choice("stack") == "none") d.Stack = "twin";
                break;
        }
    }

    private static string UsualPaint(CarDesign d, CarType type, CarEra era, long seed)
    {
        if (d.Purpose == "military") return "#4b5036";
        if (d.Purpose == "wasteland" && type.Aged is null) return Dusty[(seed != 0 ? seed : type.Index) % Dusty.Length];
        int pick = seed != 0 ? (int)(new Rng(seed + 77).Next() * 6) : type.Paints is null ? type.Index % 6 : 0;
        return (type.Paints ?? era.Paints)[pick];
    }

    // ---------------------------------------------------------------- seed

    /// <summary>No two seeds give exactly the same car: every number moves a little within its range.</summary>
    private static void Vary(CarDesign d, Rng random)
    {
        foreach (var c in CarControl.All)
        {
            if (c.Fixed || d.Number(c.Key) is not { } usual) continue;
            double roll = random.Next() + random.Next() - 1; // small changes are likelier
            d.Set(c.Key, Math.Min(Math.Max(c.Max, usual), Math.Max(Math.Min(c.Min, usual), usual + roll * (c.Max - c.Min) * Freedom(c.Key))));
        }
    }

    /// <summary>How much of its range a number may move: the size of a car little, its details more.</summary>
    private static double Freedom(string key)
    {
        if (ContainsAny(key, "length", "width", "height", "wheelbase", "clearance", "Radius", "Overhang")) return 0.022;
        if (ContainsAny(key, "Lamp", "lamp", "bumper") || key.EndsWith('Y')) return 0.018;
        return 0.075;
    }

    private static bool ContainsAny(string key, params ReadOnlySpan<string> parts)
    {
        foreach (string part in parts) if (key.Contains(part, StringComparison.Ordinal)) return true;
        return false;
    }

    // ---------------------------------------------------------------- what makes no sense here

    /// <summary>Takes off what this car has no place for, or what its job has something else for.</summary>
    private static void LeaveOut(CarDesign d, CarType type)
    {
        bool civilian = d.Purpose == "civilian", old = d.Wings != "none" || d.Fender is not null, cabOver = d.Cab > 0 && d.ScreenBase < 0;
        if (d.Kind == "van" || cabOver || d.Snub) d.Remove("hood", "cowl"); // too short a nose for any of it
        if (d.IsTruck || d.Bumper is not ("body" or "plastic")) d.Remove("mouth"); // only a moulded bumper has holes in it

        if (!d.PanelVan || d.Wings != "none") d.Remove("poptop");
        else if (!civilian) d.Poptop = "none"; // the other jobs have something on the roof
        if (!d.IsPickup || d.IsTruck || d.Wings != "none") d.Remove("camper");
        else if (!civilian) d.Camper = "none";
        bool lived = d.Camper == "cabin" || d.Load == "home";
        if (!d.Applies("poptop") && !lived) d.Remove("awning");
        if (d.Poptop != "none" || lived) d.Topper = "none";

        // Roof rack, bull bar and side steps: not on trucks and old-timers, and not where the job has its own thing in the same place.
        if (d.IsTruck || old || d.IsPickup || d.Top != "hard" || d.Applies("poptop")) d.Remove("rack");
        else if (d.Purpose is not ("civilian" or "military") || d.Topper != "none") d.Rack = "none";
        if (d.IsTruck || old || d.Kind is not ("suv" or "offroader" or "pickup" or "van")) d.Remove("bull", "steps");
        else
        {
            if (d.Purpose is "police" or "expedition" or "rally" || d.Ram != "none") d.Bull = "none";
            if (d.Purpose == "wasteland" || d.SideDoor) d.Steps = "none";
        }

        if (d.Facet) d.Remove("round"); // flat plate doesn't bulge
        if (type.IsTruck) d.Remove("lift", "oversize", "pipes"); // a truck stands on its own frame
        else
        {
            d.Oversize = Math.Min(2, Math.Max(1, d.Oversize));
            d.Lift = Math.Max(Math.Min(0.9, Math.Max(0, d.Lift)), (d.Oversize - 1) * d.WheelRadius * 0.9); // the axles have to stay under the floor
        }
    }

    /// <summary>The same, for what depends on the finished shape.</summary>
    private static void LeaveOutMore(CarDesign d, CarType type)
    {
        bool old = d.Wings != "none" || d.Fender is not null, hasKit = d.Purpose is "taxi" or "police" or "rescue" or "expedition" or "rally";
        if (d.Load != "slide") d.Remove("aboard");
        if (d.Load == "fifth" || (d.IsTruck && Convert.ToDouble(type.Bones["length"]) > 5.5)) d.Remove("tow"); // lorries have their own trailers
        if (d.Load == "ladder" && d.Topper != "beacons") d.Topper = "none"; // a ladder lies there
        if (d.IsTruck || old || d.IsPickup) d.Remove("fin", "spear", "skirts"); // nowhere to put them
        else if (d.ShortDeck) d.Remove("fin");
        else d.Fin = Math.Min(0.36, Math.Max(0, d.Fin));
        if (d.IsOpen && (d.IsTruck || d.PanelVan)) d.Top = "hard"; // nothing to take off
        if (d.Top == "open" && hasKit) d.Top = "canvas"; // the kit needs a roof to stand on
        if (d.Top == "targa" && hasKit) d.Top = "hard";
        if (d.Top != "open" || d.Fender is not null || d.IsPickup) d.Remove("cover");
    }

    // ---------------------------------------------------------------- limits

    /// <summary>Keeps the car physically possible, whatever the sliders say. The order matters: later limits use earlier results.</summary>
    private static void KeepPossible(CarDesign d)
    {
        // As everywhere here, the lowest value wins if the two limits contradict each other.
        static double Within(double x, double low, double high) => Math.Min(Math.Max(x, low), Math.Max(low, high));

        double arch = d.WheelRadius + d.ArchGap + Math.Max(0.015, d.ArchLip); // from the hub to the outer edge of the wheel opening
        d.ArchLip = Math.Max(0.015, d.ArchLip);
        double wheelTop = d.WheelRadius * 2;
        d.NoseBow = Math.Max(0.01, d.NoseBow);
        d.TailBow = Math.Max(0.005, d.TailBow);
        d.ScreenBow = Math.Max(0.02, d.ScreenBow);
        d.NoseCorner = Math.Max(0.06, d.NoseCorner);
        d.TailCorner = Math.Max(0.06, d.TailCorner);
        d.RoofCrown = Math.Max(0.012, d.RoofCrown);
        if (d.Cab is { } cab)
        {
            d.Cab = Within(cab, 1.15, 2.6);
            d.Length = Math.Max(d.Length, 4.1);
        }
        d.Clearance = Within(d.Clearance, 0.08, Math.Min(d.WheelRadius + 0.1, d.Height * 0.3)); // people have to fit in what's left
        d.Length = Math.Max(d.Length, arch * 4 + 1.45);
        if (d.Fender is null && d.Spare == "fender") d.Spare = "tail"; // nowhere else to put it

        // Round wings stand beside the body: only the axle needs an opening in it.
        d.BodyArch = d.RoundWings ? d.Fender is null ? 0.3 : 0.12 : null;
        if (d.Fender is not null && !d.IsPickup) d.ArchR = d.WheelRadius + d.ArchGap;
        d.FrontOverhang = Within(d.FrontOverhang, (d.BodyArch is { } opening ? opening + d.ArchLip : arch) + d.NoseBow + 0.14, d.Length * 0.35);
        if (d.BodyArch is { } hole) // a short nose that goes further back than its own corners folds the hood over
            d.NoseRound = Math.Min(d.NoseRound, Math.Max(0.02, Math.Min(d.NoseCorner, d.FrontOverhang - d.NoseBow - hole - d.ArchLip - 0.08) + d.NoseBow - d.NoseLean - 0.05));

        // Only a cab-over sits ahead of its wheels, and its curved screen stays behind the nose.
        double ahead = Math.Max(0.2, Math.Min(
            d.FrontOverhang - d.NoseBow - d.NoseCorner - 0.08 - Math.Max(0, d.NoseLean + d.NoseRound - 0.12),
            d.FrontOverhang - d.NoseLean - d.NoseRound - d.ScreenBow - 0.03));
        d.ScreenBase = Within(d.ScreenBase, d.Fender is not null ? 0.3 : d.IsPickup || d.Forward ? -ahead : -0.2, d.Fender is not null ? 1.7 : 1);
        double room = d.IsPickup ? RoomBehindCab(d, arch, Within) : 0;
        d.Wheelbase = Within(d.Wheelbase, d.Cab is { } length ? Math.Max(room, d.ScreenBase + length + arch + 0.1) : arch * 2 + 1.0, d.Length - d.FrontOverhang - arch - d.TailBow - 0.13);

        d.Height = Math.Max(d.Height, wheelTop + d.ArchGap + 0.5); // never lower than a cabin over the wheel arches allows
        d.CowlY = Within(d.CowlY, wheelTop + d.ArchGap + 0.1, d.Height - 0.32);
        d.BeltRearY = Within(d.BeltRearY, wheelTop + d.ArchGap + 0.1, d.Height - 0.32);
        d.NoseY = Within(d.NoseY, wheelTop + 0.03 - d.Wedge, d.CowlY + 0.03);
        d.TailY = Within(d.TailY, wheelTop + 0.05, d.Height - 0.1);
        d.LampTop = Within(d.LampTop, 0.4, d.NoseY - 0.045);
        d.LampBottom = Within(d.LampBottom, d.Clearance + 0.2, d.LampTop - 0.06);
        d.BumperTop = Within(d.BumperTop, d.Clearance + 0.14, d.LampBottom - 0.025);
        d.TailLampTop = Within(d.TailLampTop, 0.5, d.TailY - 0.05);
        d.TailLampBottom = Within(d.TailLampBottom, d.Clearance + 0.2, d.TailLampTop - 0.06);
        d.RearBumperTop = Within(d.RearBumperTop, d.Clearance + 0.14, d.TailLampBottom - 0.025);
        d.CharY = Within(d.CharY, wheelTop + d.ArchGap + 0.03, Math.Min(d.CowlY, d.BeltRearY) - 0.08);

        double rearAxle = d.Length / 2 - d.FrontOverhang - d.Wheelbase;
        d.RearBase = Within(d.RearBase, 0.24 - arch, d.Length / 2 + rearAxle - 0.06); // the rear pillar needs some width of its own
    }

    /// <summary>Makes a pickup or truck long enough for its cab and its back wheels. Returns the least distance from the front axle to the last one.</summary>
    private static double RoomBehindCab(CarDesign d, double arch, Func<double, double, double, double> within)
    {
        double cab = within(d.Cab!.Value, d.Doors == 4 ? 2.05 : arch + 0.67 - d.ScreenBase, 3); // doors fit between the wheel and the back wall
        d.Cab = cab;
        d.Length = Math.Max(d.Length, d.FrontOverhang + d.ScreenBase + cab + arch * 2 + d.TailBow + 0.25);
        if (d.ScreenBase < 0) d.RearRun = Math.Min(d.RearRun, 0.15); // an upright back wall, room for heads
        double behind = d.ScreenBase + cab + BigRig.SleeperLength(d), gap = 2 * d.WheelRadius + 0.14;
        bool two = d.Axles > 1;
        double room = two ? Math.Max(behind + gap + d.WheelRadius + 0.1, 0) : 0; // the middle wheels stay behind the cab, and so does the nose of a trailer
        if (d.Load == "fifth") room = Math.Max(room, behind + 1.15 + (two ? 0.58 * gap : 0.28) + (d.Stack != "none" || d.Gear != "none" ? 0.34 : 0));
        if (d.Load == "slide") // a shorter deck wouldn't reach the road, or hold the smallest car
            d.Length = Math.Max(d.Length, d.FrontOverhang + behind + (d.Aboard == "none" ? 3.7 : Convert.ToDouble(CarType.Get("maluch").Bones["length"]) + 1));
        if (room != 0) d.Length = Math.Max(d.Length, room + d.FrontOverhang + arch + d.TailBow + 0.14);
        return room;
    }
}
