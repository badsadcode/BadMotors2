using System.Text.RegularExpressions;

namespace BadMotors.Core;

public enum ControlKind { Turn, Slide, Spin }

/// <summary>One part that a control moves.</summary>
/// <param name="Low">Where it is when the control is at -1: radians, or metres when it slides. Something that spins doesn't use it.</param>
/// <param name="High">Where it is at 1. For something that spins: how fast it turns beside the others.</param>
public sealed record ControlledPart(string Node, double Low, double High);

/// <summary>
/// Something to work on a car. It gathers the parts that move together, such as a bin and its lid, behind one value:
/// 0 is the pose it was built in, 1 the far end, and -1 the other end if there is one. An arm or a ladder goes up towards 1, and a steering or turning part to the left.
/// For something that spins the value is a speed.
/// </summary>
/// <param name="Use">What it's for: steer, aim, fire, drive, support, tool...</param>
/// <param name="TurnsFreely">True for a turntable that goes all the way round.</param>
/// <param name="FromBothSides">True when the value starts at -1 instead of 0.</param>
/// <param name="By">The places it's worked from, the usual one first. Empty when somebody has to get out for it.</param>
/// <param name="At">Then this is where they stand.</param>
public sealed record Control(string Id, string Use, ControlKind Kind, bool TurnsFreely, bool FromBothSides, IReadOnlyList<ControlledPart> Parts, IReadOnlyList<string> By, Vec3? At)
{
    /// <summary>Where the parts are at a value. For something that spins the value is the angle it has reached.</summary>
    public IEnumerable<(string Node, double Amount)> Moved(double value) =>
        Parts.Select(p => (p.Node, Kind == ControlKind.Spin ? p.High * value : value < 0 ? p.Low * -value : p.High * value));
}

/// <summary>Finds everything there is to work on a finished car, and who works it.</summary>
internal static partial class ControlFinder
{
    /// <summary>Who works something: whoever drives or sits on it, somebody outside, everybody, the crew, or whoever sits nearest to a winch.</summary>
    private enum Worker { Usual, Hand, All, Crew, Winch }

    /// <param name="Id">The control it belongs to, or null when that's called like the part.</param>
    /// <param name="Behind">It steers from behind, so it turns the other way.</param>
    /// <param name="Geared">A steering wheel, which turns round once each way.</param>
    private sealed record Rule(string? Id, string Use, Worker Who = Worker.Usual, bool Spins = false, bool Behind = false, bool Lid = false, bool Geared = false);

    /// <summary>These move by themselves: with the wind, the road or the engine.</summary>
    [GeneratedRegex("^(Vane|Pennant|Flag|Tow_Hook|Bogie|Axle|Idler|Sprocket|Roller|Roll_|Flywheel|Radar|Sensor$|Wheel_|Hull$|Thigh|Shin|Foot|Steering$)")] private static partial Regex MovesAlone { get; }

    /// <summary>By the name of the part; the first match counts. Trains, boats, aircraft and machines have theirs in here too.</summary>
    private static readonly (Regex Name, Rule Rule)[] Rules =
    [
        (new("^Flap_[LR]$"), new("Flaps", "flight")),
        (new("^Aileron_"), new("Ailerons", "roll")),
        (new("^Elevator_|^Stabilizer"), new("Elevators", "pitch")),
        (new("^Planes_"), new(null, "pitch")),
        (new("^Rudder|^Outboard|^Tail_Leg"), new("Steering", "steer", Behind: true)),
        (new("^SteeringWheel$"), new("Steering", "steer", Geared: true)),
        (new("^(Nose_Leg|Steer_[LR]|Fork|Yoke|Front)$"), new("Steering", "steer")),
        (new("^Thruster"), new(null, "steer", Behind: true)),
        (new("^Gear_|^Leg_[FR][LR]$"), new("Gear", "gear")),
        (new("^Leg_[LR]$"), new("Legs", "support", Worker.Hand)),
        (new("^Jack_"), new("Jacks", "support")),
        (new("^Engine_"), new("Engines", "flight")),
        (new("^Pad_"), new("Pads", "flight")),
        (new("^Cannon_L"), new("Cannons_L", "fire")),
        (new("^Cannon_R"), new("Cannons_R", "fire")),
        (new("^Barrel"), new("Barrels", "fire")),
        (new("^Gun"), new("Guns", "aim")),
        (new("^(Turret|Launcher|Rack|Sensor|Kit_Harpoon)$"), new(null, "aim")),
        (new("^(Comb|Bin|Lid)_L$"), new("Bin_Lift_L", "tool", Worker.Hand)),
        (new("^(Comb|Bin|Lid)_R$"), new("Bin_Lift_R", "tool", Worker.Hand)),
        (new(@"^Ladder_\d"), new("Ladder_Reach", "tool")),
        (new("^(Mast_Inner|Carriage)$"), new("Forks", "tool")),
        (new("^(Net|Warp)$"), new("Net", "tool")),
        (new("^Water_Door"), new("Water_Doors", "tool")),
        (new("^Yard"), new("Yards", "sail")),
        (new("^Winch_Hook$"), new(null, "tool", Worker.Winch)),
        (new("^Fan"), new("Fans", "drive", Spins: true)),
        (new("^Propeller"), new("Propellers", "drive", Spins: true)),
        (new("^Rotor"), new("Rotors", "drive", Spins: true)),
        (new("^Oar"), new("Oars", "drive", Worker.Crew, Spins: true)),
        (new("^(Winch|Net_Drum|Capstan|Windlass|Drum)"), new(null, "tool", Spins: true)),
    ];

    /// <summary>What opens on a hinge or slides and still is a tool: everybody stays where they are while it's worked. By the kind of part.</summary>
    private static Rule? LidRule(CarNode n, bool hasRamps) => n.Part switch
    {
        "dump" or "boom" or "shutter" => new(null, "tool", Lid: true),
        "chute" or "pop-up roof" or "slide-out room" => new(null, "tool", Worker.Hand, Lid: true),
        "canvas" => new("PopTop", "tool", Worker.Hand, Lid: true),
        "pump" => new(null, "drive", Worker.All, Lid: true),
        "ramp" when hasRamps => new("Ramps", "ramp", Worker.Hand, Lid: true),
        "ramp" => new(n.Name.Contains("Upper") ? "Ramp" : null, "ramp", Lid: true),
        _ => null,
    };

    private static Rule? RuleFor(CarNode n, string name, Func<string, CarNode?> node, string end)
    {
        if (n.Hinge is not null || n.Slide is not null) return LidRule(n, node("Ramp_L" + end) is not null);
        if ((n.Joint is null && n.Spin is null) || (MovesAlone.IsMatch(name) && !(name == "Sensor" && n.Joint is not null))) return null;
        if (n.Part == "sail" || (name == "Boom" && node("Jib")?.Part == "sail")) return new(null, "sail");
        if (name == "Outboard" && n.Joint is { Axis.X: not 0 }) return new(null, "tool", Worker.Hand); // tipped up for the road
        foreach (var (pattern, rule) in Rules)
            if (pattern.IsMatch(name)) return rule;
        return n.Joint is not null || n.Part is "house" or "crane" ? new(null, "tool") : null;
    }

    /// <summary>All controls. Without `places`, on a car for further away, they only say what moves.</summary>
    /// <param name="around">Null for further away.</param>
    public static List<Control> Find(IReadOnlyList<CarPart> parts, IReadOnlyList<Place> places, Surroundings? around)
    {
        var tree = new Tree(parts);
        var found = new OrderedDictionary<string, List<(CarNode Node, Rule Rule)>>();
        foreach (var part in parts)
        {
            var n = part.Node;
            string end = n.Name.EndsWith("_T") ? "_T" : "", name = n.Name[..^end.Length];
            if (RuleFor(n, name, tree.Node, end) is not { } rule) continue;
            string id = (rule.Id ?? name) + end;
            if (!found.TryGetValue(id, out var known)) found[id] = known = [];
            known.Add((n, rule));
        }
        return [.. found.Select(f => Make(f.Key, f.Value, tree, places, around))];
    }

    /// <summary>One control. Its parts may follow rules of their own: a rudder turns against the nose wheel.</summary>
    private static Control Make(string id, List<(CarNode Node, Rule Rule)> nodes, Tree tree, IReadOnlyList<Place> places, Surroundings? around)
    {
        const double once = 6.2832;
        var (first, rule) = nodes[0];
        List<ControlledPart> parts = [.. nodes.Select(p => p switch
        {
            var (n, own) => own.Spins ? new ControlledPart(n.Name, 0, n.Run ?? 1)
            : own.Geared ? new(n.Name, once, -once)
            : own.Lid ? new(n.Name, 0, Shapes.Tidy(n.Hinge?.Max ?? n.Slide!.Max, 4))
            : Limits(n, own, tree),
        })];
        if (rule.Spins)
        {
            // The slowest one turns once; the others turn as many times as often.
            double most = parts.Max(p => Math.Abs(p.High)), least = parts.Min(p => Math.Abs(p.High));
            double slowest = least > 0 ? least : most;
            parts = [.. parts.Select(p => p with { High = Maths.Round(p.High / slowest) is not 0 and var times ? times : 1 })];
        }
        bool slides = nodes.Any(p => !p.Rule.Geared && (p.Rule.Lid ? p.Node.Slide is not null : p.Node.Joint is { Slides: true }));
        bool free = nodes.Any(p => p.Rule is { Spins: false, Lid: false, Geared: false } && (p.Node.Joint is not { } j || (!j.Slides && j.Max - j.Min > 6.28)));
        var by = around is null ? [] : Workers(id, rule, first, tree, places);
        return new(id, rule.Use, rule.Spins ? ControlKind.Spin : slides ? ControlKind.Slide : ControlKind.Turn, free, !rule.Spins && parts.Any(p => p.Low != 0), parts, by,
            around is null || by.Length > 0 ? null : StandBeside(first, tree, around));
    }

    /// <summary>Both ends of a joint, with the one it's better known by last: up, or to the left.</summary>
    private static ControlledPart Limits(CarNode n, Rule rule, Tree tree)
    {
        var joint = n.Joint ?? new Joint(n.Spin!.Value, -Math.PI, Math.PI);
        double low = Math.Abs(joint.Min) < 1e-6 ? 0 : joint.Min, high = Math.Abs(joint.Max) < 1e-6 ? 0 : joint.Max;
        if (low == 0 || high == 0) return new(n.Name, 0, Shapes.Tidy(low != 0 ? low : high, 4));
        bool lifts = !joint.Slides && Math.Abs(joint.Axis.X) > 0.7 && rule.Use is not ("roll" or "pitch" or "flight" or "gear");
        // Turning about X lowers what's in front of the pivot and lifts what's behind it.
        bool turned = rule.Behind || n.Name.StartsWith("Aileron_R") || n.Name == "Planes_Front" || (lifts && tree.MeanAhead(n) > 0);
        return turned ? new(n.Name, Shapes.Tidy(high, 4), Shapes.Tidy(low, 4)) : new(n.Name, Shapes.Tidy(low, 4), Shapes.Tidy(high, 4));
    }

    private static string[] Workers(string id, Rule rule, CarNode part, Tree tree, IReadOnlyList<Place> places)
    {
        Place? First(string role) => places.FirstOrDefault(p => p.Role == role);
        Place[] pilots = [.. new[] { First("driver"), First("copilot") }.OfType<Place>()];
        Place[] seats = [];
        switch (rule.Who)
        {
            case Worker.Hand: return [];
            case Worker.All: seats = [.. places]; break;
            case Worker.Crew: seats = [.. places.Where(p => p.Role == "crew")]; break;
            case Worker.Winch: seats = [.. places.Where(p => p.Role == "passenger").OrderBy(p => (p.Position - part.Pivot).Length).Take(1)]; break;
            case Worker.Usual when rule.Use is "aim" or "fire":
                seats = [.. new[] { First("gunner") ?? First("operator") ?? (part.Name.StartsWith("Kit") ? First("passenger") : null) ?? First("driver") }.OfType<Place>()];
                break;
            case Worker.Usual: // whoever sits on the machine itself
                string[] carriers = [.. tree.Up(part.Name)];
                seats = [.. places.Where(p => p.Parent is not ("Body" or "Trailer") && carriers.Contains(p.Parent) && p.Role is "operator" or "driver").Take(1)];
                break;
        }
        if (seats.Length == 0 && (id.StartsWith("Turntable") || id.StartsWith("Ladder") || id.StartsWith("Jack")) && First("operator") is { } helper) seats = [helper];
        if (seats.Length == 0) seats = pilots.Length > 1 ? pilots : [.. pilots.Where(p => p.Role == "driver")];
        return [.. seats.Select(p => p.Name).Distinct()];
    }

    /// <summary>Next to the middle of the part, on its own side of the car.</summary>
    private static Vec3 StandBeside(CarNode part, Tree tree, Surroundings around)
    {
        int side = part.Pivot.X < -0.05 ? -1 : 1;
        Vec3[] points = [.. tree.PointsUnder(part.Name)];
        double x = Math.Max(0, points.Max(p => side * p.X)), z = (points.Min(p => p.Z) + points.Max(p => p.Z)) / 2;
        return Shapes.Tidy(around.Walk(new(side * (x + 0.35), 0, z), side, 0));
    }

    /// <summary>The parts of a car and what they hang on.</summary>
    private sealed class Tree(IReadOnlyList<CarPart> parts)
    {
        private readonly Dictionary<string, CarNode> _nodes = parts.ToDictionary(p => p.Node.Name, p => p.Node);

        public CarNode? Node(string name) => _nodes.GetValueOrDefault(name);

        /// <summary>A part's own name and those of everything that carries it.</summary>
        public IEnumerable<string> Up(string name)
        {
            for (var n = Node(name); n is not null; n = n.Parent is null ? null : Node(n.Parent)) yield return n.Name;
        }

        private IEnumerable<CarPart> Under(string name) => parts.Where(p => p.Primitives.Count > 0 && Up(p.Node.Name).Contains(name));
        /// <summary>All points of a part and of what it carries.</summary>
        public IEnumerable<Vec3> PointsUnder(string name) => Under(name).SelectMany(p => p.Points());

        /// <summary>How far in front of its pivot a part has its weight, about.</summary>
        public double MeanAhead(CarNode n) => PointsUnder(n.Name).Select(p => p.Z - n.Pivot.Z).DefaultIfEmpty(1).Average();
    }
}
