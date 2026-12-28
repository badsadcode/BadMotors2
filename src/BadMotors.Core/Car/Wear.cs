namespace BadMotors.Core;

/// <summary>
/// What age does to the parts themselves: lost hubcaps and mirrors, a dead lamp, a door from another car, flat tyres. What it does to the paint is in <see cref="Weather"/>.
/// </summary>
/// <param name="Caps">Wheels that lost their hubcap: FL, FR, RL, RR, and ML and MR for a middle axle.</param>
/// <param name="Lost">Parts that are gone.</param>
/// <param name="Dark">Lamps that are dead.</param>
/// <param name="Odd">Panels from another car, with their colour.</param>
/// <param name="Flat">Wheels with a flat tyre.</param>
/// <param name="Panes">Windows that are gone.</param>
internal sealed record Damage(string[] Caps, List<string> Lost, List<string> Dark, List<(string Part, string Colour)> Odd, List<string> Flat, List<string> Panes)
{
    private static readonly string[] OtherCars = ["#7a1f22", "#23395a", "#c9b98f", "#4a4d50", "#5b6b4d", "#d8d4c6", "#2f5a6a"];

    /// <summary>Everything has a breaking point of its own, so turning the slider down only ever adds damage.</summary>
    public static Damage Of(CarDesign d, long seed)
    {
        double wear = 1 - d.Condition / 100;
        var random = new Rng(seed * 7 + 9001);
        bool Broken(double from, double to) => wear > from + random.Next() * (to - from);
        var (side, other) = random.Next() < 0.5 ? ('L', 'R') : ('R', 'L');

        string[] caps = [.. new[] { "FL", "FR", "RL", "RR", "ML", "MR" }.Where(_ => Broken(0.22, 0.85))];
        var damage = new Damage(caps, [], [], [], [], []);
        // Every question takes its random numbers, whatever the answer. Otherwise one more broken part would change all that follow.
        bool door = Broken(0.4, 0.6);
        string colour = OtherCars[(int)(random.Next() * OtherCars.Length)];
        if (door) damage.Odd.Add(($"Door_F{side}", colour));
        if (Broken(0.62, 0.85)) damage.Odd.Add(("Hood", "#5d5a55"));
        if (Broken(0.38, 0.65)) damage.Lost.Add($"Mirror_{other}");
        if (Broken(0.5, 0.75)) damage.Dark.Add($"Headlight_{side}");
        if (Broken(0.55, 0.85)) damage.Dark.Add($"Taillight_{other}");
        bool bumper = Broken(0.72, 0.92);
        string which = random.Next() < 0.5 ? "Bumper_Front" : "Bumper_Rear";
        if (bumper) damage.Lost.Add(which);
        if (Broken(0.8, 0.95)) damage.Panes.Add($"Window_F{other}");
        if (Broken(0.7, 0.9)) damage.Flat.Add($"Wheel_R{side}");
        if (Broken(0.85, 0.98)) damage.Flat.Add($"Wheel_F{other}");
        return damage;
    }
}

/// <summary>Takes the damage out on the finished car.</summary>
internal static class Wear
{
    public static void Apply(CarBuild car)
    {
        var damage = car.Damage;
        // A moulded bumper is part of the skin: without it there would be a hole.
        var gone = damage.Lost.Where(n => !(car.MouldedBumper && n.StartsWith("Bumper"))).Concat(car.Detail.Opens ? damage.Panes : []).ToHashSet();
        car.Mesh.Faces.RemoveAll(f => f.Part is { } part && gone.Contains(part));
        CarBuild.Paint(car.Mesh.Faces.Where(f => f.Material.IsLamp() && f.Part is { } part && damage.Dark.Contains(part)), Material.LensDead);
        if (damage.Flat.Count > 0) LetAirOut(car, damage.Flat);
    }

    /// <summary>The bottom of a flat tyre spreads, and that corner of the car comes down with it.</summary>
    private static void LetAirOut(CarBuild car, List<string> flat)
    {
        var (d, points) = (car.Design, car.Mesh.Points);
        Vec3 Hub(string wheel) => car.Nodes["Wheel_" + wheel].Pivot;
        double front = Hub("FL").Z, rear = Hub("RL").Z, half = Math.Abs(Hub("FL").X);
        var drop = new[] { "FL", "FR", "RL", "RR" }.ToDictionary(w => "Wheel_" + w, w => flat.Contains("Wheel_" + w) ? d.WheelRadius * 0.13 : 0);

        // How far the body comes down at a place, between its four corners.
        double Sink(double x, double z)
        {
            double t = Math.Max(-0.4, Math.Min(1.4, (z - rear) / (front - rear))), s = Math.Max(-0.2, Math.Min(1.2, (x / half + 1) / 2));
            return (drop["Wheel_FL"] * s + drop["Wheel_FR"] * (1 - s)) * t + (drop["Wheel_RL"] * s + drop["Wheel_RR"] * (1 - s)) * (1 - t);
        }

        var wheels = new Dictionary<int, (string Part, Material Material)>();
        var alone = new HashSet<int>(); // a bin behind the truck keeps its feet on the ground
        foreach (var f in car.Mesh.Faces)
        {
            if (f.Part?.StartsWith("Wheel_") == true)
                foreach (int v in f.Corners) wheels[v] = (f.Part, f.Material);
            if (f.Part is { } part && car.Nodes[part].StandsAlone) alone.UnionWith(f.Corners);
        }

        for (int v = 0; v < points.Count; v++)
        {
            if (alone.Contains(v)) continue;
            var p = points[v];
            if (!wheels.TryGetValue(v, out var wheel))
            {
                points[v] = p with { Y = p.Y - Sink(p.X, p.Z) };
                continue;
            }
            var hub = car.Nodes[wheel.Part].Pivot;
            double down = drop.TryGetValue(wheel.Part, out double own) ? own : Sink(hub.X, hub.Z);
            if (wheel.Material == Material.Rubber && down != 0 && p.Y < hub.Y)
            {
                double floor = down - d.Lift, y = Math.Max(floor, p.Y), spread = Math.Max(0, 1 - (y - floor) / (d.WheelRadius * 0.45));
                p = new(p.X + (p.X - hub.X) * 0.22 * spread, y, p.Z + (p.Z - hub.Z) * 0.05 * spread);
            }
            points[v] = p with { Y = p.Y - down };
        }
        foreach (string wheel in flat) car.Nodes[wheel].IsFlat = true;
        foreach (var n in car.Nodes.Values.Where(n => n.Name != "Body" && !n.StandsAlone))
            n.Pivot = n.Pivot with { Y = n.Pivot.Y - (drop.TryGetValue(n.Name, out double own) ? own : Sink(n.Pivot.X, n.Pivot.Z)) };

        // People and cargo come down with the car.
        Vec3 Sunk(Vec3 p) => p with { Y = p.Y - Sink(p.X, p.Z) };
        for (int i = 0; i < car.Places.Count; i++) car.Places[i] = car.Places[i] with { At = Sunk(car.Places[i].At) };
        for (int i = 0; i < car.Spaces.Count; i++) car.Spaces[i] = car.Spaces[i] with { Floor = Sunk(car.Spaces[i].Floor) };
    }
}
