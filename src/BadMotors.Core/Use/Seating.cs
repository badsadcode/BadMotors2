using System.Globalization;
using System.Text.RegularExpressions;

namespace BadMotors.Core;

/// <summary>
/// Finds out where people sit, lie and stand, and how they get out. Seats that are a part of their own are found by their cushion;
/// beds, benches and an operator's place are noted down by whoever draws them.
/// </summary>
internal static partial class Seating
{
    [GeneratedRegex("^(door|hatch|canopy|ramp)$")] private static partial Regex WayOut { get; }
    /// <summary>These open too, but not for people.</summary>
    [GeneratedRegex("^(Trunk|Water_|Container|Door_B[LR]|Door_T[LR]$|Hatch_Rear|Ramp_Upper)")] private static partial Regex NotForPeople { get; }
    [GeneratedRegex("Driver|Pilot|Skipper|^Seat_FL$|^Bench$")] private static partial Regex DriversSeat { get; }
    [GeneratedRegex("^Seat_F([LR])$")] private static partial Regex FrontSeat { get; }
    [GeneratedRegex("^Seat_R(ear|ow)")] private static partial Regex BackSeat { get; }

    /// <summary>All places of a finished car with their names, the driver's first and then from front to back.</summary>
    /// <param name="shape">What kind of vehicle it is. Null for a car.</param>
    /// <param name="on">Where it lives: "air", "water", "rail"... Null for a car.</param>
    public static List<Place> Find(IReadOnlyList<CarPart> parts, IEnumerable<PlaceMark> marks, double width, Surroundings around, string? shape = null, string? on = null)
    {
        List<PlaceMark> places = [.. marks];
        if (shape != "motorbike") // people don't sit in the middle of that one
            foreach (var part in parts.Where(p => p.Node.Part == "seat" && p.Primitives.Count > 0)) places.AddRange(PlacesOn(part, parts));
        places.AddRange(Crews.Of(shape, parts));

        static int Order(bool a, bool b) => (a ? 1 : 0) - (b ? 1 : 0);
        Shapes.SortLikeJavaScript(places, (a, b) =>
        {
            if (Order(Shapes.IsTowed(a.Parent), Shapes.IsTowed(b.Parent)) is not 0 and int towed) return towed;
            if (Order(b.Role == "driver", a.Role == "driver") is not 0 and int driver) return driver;
            if (Maths.Round((b.At.Z - a.At.Z) * 20) is not 0 and double row) return Math.Sign(row);
            return Math.Sign(b.At.X - a.At.X);
        });
        for (int i = places.Count - 1; i > 0; i--) // where a slider has squeezed two seats into one there's room for one person
            if (places.Take(i).Any(p => (p.At - places[i].At).Length < 0.3)) places.RemoveAt(i);

        var exits = new Exits(parts, width / 2, around, on);
        var used = new Dictionary<string, int>();
        var found = new List<Place>();
        foreach (var p in places)
        {
            var (door, exit) = exits.For(p);
            string end = Shapes.IsTowed(p.Parent) ? "_T" : "", name = p.Role is "passenger" or "crew" ? "Place" : $"Place_{char.ToUpperInvariant(p.Role[0])}{p.Role[1..]}";
            int count = used[name + end] = used.GetValueOrDefault(name + end) + 1;
            if (name == "Place" || count > 1) name += $"_{count}";
            found.Add(new(name + end, p.Parent, Shapes.Tidy(p.At), p.Role, p.Pose, Shapes.Tidy(Maths.Clamp(p.Turn, -Math.PI, Math.PI), 4), door, Shapes.Tidy(exit), []));
        }
        return found;
    }

    // ---------------------------------------------------------------- drawn seats

    /// <summary>One or more places on a drawn seat, as many as its width allows.</summary>
    private static IEnumerable<PlaceMark> PlacesOn(CarPart seat, IReadOnlyList<CarPart> parts)
    {
        string name = seat.Node.Name, role = name.Contains("Copilot") ? "copilot" : name.Contains("Gunner") ? "gunner" : DriversSeat.IsMatch(name) ? "driver" : "passenger";
        int i = 0;
        foreach (var (at, turn) in Cushions(seat))
            yield return new(name == "Bench" ? "Body" : seat.Node.Parent!, at, role == "driver" && i++ > 0 ? "passenger" : role, Turn: turn, Door: DoorOf(name, at, parts));
    }

    /// <summary>
    /// The cushion is the highest large level face of a seat. What stands above it is the back, and people look away from that.
    /// </summary>
    private static IEnumerable<(Vec3 At, double Turn)> Cushions(CarPart seat)
    {
        Triangle[] all = [.. seat.Triangles()];
        var level = new List<(Triangle Face, double Y, double Area)>();
        foreach (var t in all)
        {
            var across = Vec3.Cross(t.B - t.A, t.C - t.A);
            double length = across.Length;
            if (across.Y > 0.85 * length && length > 1e-7) level.Add((t, (t.A.Y + t.B.Y + t.C.Y) / 3, length / 2));
        }
        if (level.Count == 0) yield break;

        double AreaNear(double y) => level.Where(f => Math.Abs(f.Y - y) < 0.04).Sum(f => f.Area);
        double most = level.Max(f => AreaNear(f.Y)), high = level.Where(f => AreaNear(f.Y) > most * 0.5).Max(f => f.Y);
        var top = level.Where(f => Math.Abs(f.Y - high) < 0.05).ToList();
        double y = top.Sum(f => f.Y * f.Area) / top.Sum(f => f.Area);
        double x0 = top.Min(f => f.Face.Low(0)), x1 = top.Max(f => f.Face.High(0)), z0 = top.Min(f => f.Face.Low(2)), z1 = top.Max(f => f.Face.High(2));
        double width = x1 - x0, depth = z1 - z0;
        var middle = new Vec3((x0 + x1) / 2, y, (z0 + z1) / 2);

        (double X, double Z) looks = (0, 1);
        Vec3[] back = [.. all.SelectMany(t => new[] { t.A, t.B, t.C }).Where(p => p.Y > y + 0.2)];
        if (back.Length > 0)
        {
            double x = middle.X - (back.Min(p => p.X) + back.Max(p => p.X)) / 2, z = middle.Z - (back.Min(p => p.Z) + back.Max(p => p.Z)) / 2;
            looks = Math.Abs(x) > Math.Abs(z) ? (Math.Sign(x), 0) : (0, z < 0 ? -1 : 1);
        }
        else if (depth > 1.2 && width < 0.8) looks = (-Math.Sign(middle.X), 0); // a long bench along the wall

        double turn = Shapes.Tidy(Math.Atan2(looks.X, looks.Z), 4);
        bool sideways = looks.X != 0;
        double room = sideways ? depth : width;
        int count = sideways ? Math.Max(1, (int)Math.Floor(room / 0.5)) : room > 1.05 ? 3 : room > 0.75 ? 2 : 1;
        for (int i = 0; i < count; i++)
        {
            double off = (0.5 - (i + 0.5) / count) * room;
            yield return (sideways ? middle with { Z = middle.Z + off } : middle with { X = middle.X + off }, turn);
        }
    }

    /// <summary>A car's own door for a seat. Those behind take a rear door if there is one; the nearest would sometimes be the neighbour's.</summary>
    private static string? DoorOf(string seat, Vec3 at, IReadOnlyList<CarPart> parts)
    {
        string? Existing(string name) => parts.Any(p => p.Node.Name == name && p.Node.Part is { } part && WayOut.IsMatch(part)) ? name : null;
        if (FrontSeat.Match(seat) is { Success: true } front) return Existing("Door_F" + front.Groups[1].Value);
        if (seat.Contains("Bench")) return Existing("Ramp") ?? Existing("Door_R");
        if (!BackSeat.IsMatch(seat)) return null;
        var (near, far) = at.X >= 0 ? ('L', 'R') : ('R', 'L');
        return Existing($"Door_R{near}") ?? Existing($"Door_R{far}");
    }

    // ---------------------------------------------------------------- the way out

    /// <summary>For every place its door, and the nearest spot beside that door where somebody can stand. Neighbours who share a door share the spot.</summary>
    private sealed class Exits(IReadOnlyList<CarPart> parts, double half, Surroundings around, string? on)
    {
        private readonly (CarNode Node, Extent Box)[] _doors = [.. parts
            .Where(p => p.Node is { Part: { } part } n && WayOut.IsMatch(part) && (n.Hinge is not null || n.Slide is not null || n.Joint is not null) && (!NotForPeople.IsMatch(n.Name) || n.Parent == "Turret"))
            .Select(p => (p.Node, p.Extent()))];
        private readonly Dictionary<string, Vec3> _found = [];

        public (string? Door, Vec3 Exit) For(PlaceMark place)
        {
            var at = place.At;
            (CarNode Node, Extent Box)? door = null;
            if (place.NoDoor) door = null;
            else if (place.Door is not null) door = _doors.Where(d => d.Node.Name == place.Door).Select(d => ((CarNode, Extent)?)d).FirstOrDefault();
            else if (_doors.Length > 0) door = _doors.MinBy(d => (d.Box.Middle - at - new Vec3(0, 0.3, 0)).Length);

            if (place.Exit is { } known) return (door?.Node.Name, known);
            bool overhead = door?.Node.Part is "hatch" or "canopy";
            double way = new[] { overhead || door is null ? at.X : door.Value.Box.Middle.X, door?.Box.Middle.X ?? 0 }.Where(x => Math.Abs(x) > 0.05).DefaultIfEmpty(1).First();
            int side = Math.Sign(way);
            string key = door is { } used ? used.Node.Name + (overhead ? side : "") : $"{side} {at.Z.ToString("F1", CultureInfo.InvariantCulture)}";
            if (!_found.TryGetValue(key, out var exit)) _found[key] = exit = Outside(place, door, overhead, side);
            return (door?.Node.Name, exit);
        }

        private Vec3 Outside(PlaceMark place, (CarNode Node, Extent Box)? door, bool overhead, int side)
        {
            bool afloat = on == "water";
            if (afloat && door is null) return place.Pose == "stand" ? place.At : new(0, place.At.Y - 0.45, place.At.Z); // on board people get up and walk
            double ground = afloat ? door!.Value.Box.Low.Y : 0;
            if (door is { } d && !overhead)
            {
                var (low, high) = (d.Box.Low, d.Box.High);
                bool ramp = d.Node.Part == "ramp";
                if (ramp || high.X - low.X > high.Z - low.Z) // it's in the front or in the back
                {
                    int end = d.Box.Middle.Z < 0 ? -1 : 1;
                    return around.Walk(new(d.Box.Middle.X, ground, (end > 0 ? high.Z : low.Z) + end * (0.4 + (ramp ? high.Y - low.Y : 0))), 0, end);
                }
                return around.Walk(new(side * (Math.Max(Math.Abs(low.X), Math.Abs(high.X)) + 0.35), ground, d.Box.Middle.Z), side, 0);
            }
            double beside = place.Pose == "ride" ? Math.Abs(place.At.X) + 0.45 : on == "air" ? 0.9 : half + 0.3;
            return around.Walk(new(side * beside, ground, door?.Node.Part == "hatch" ? door.Value.Box.Middle.Z : place.At.Z), side, 0);
        }
    }
}
