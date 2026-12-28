namespace BadMotors.Core;

/// <summary>
/// What an ordinary car needs to pull something: a ball behind the bumper, and one of the small trailers on it.
/// The trailer is built by itself, exactly as it stands alone, and then moved here: its body becomes the part `Trailer`, which turns about the ball,
/// and every other part gets `_T` behind its name, so that nothing mixes with the car's own wheels and lamps.
/// </summary>
internal static class Towing
{
    private const string Body = "Body";

    /// <summary>
    /// The last step of a car: the ball goes behind whatever sticks out of the tail. Cars are built standing on their own wheels and lifted later, so everything here is that much lower.
    /// </summary>
    public static Coupling Fit(CarBuild car, IReadOnlyDictionary<Material, string> colours)
    {
        var (d, floor) = (car.Design, car.Skin.FloorY);
        var kit = new BodyKit(car);
        double y = SmallTrailers.BallHeight - d.Lift, reach = 0.95 - d.Lift;
        double tail = car.Mesh.Faces.SelectMany(f => f.Corners).Select(v => car.Mesh.Points[v]).Where(p => p.Y < reach).Min(p => p.Z), z = tail - 0.13, low = Math.Min(floor - 0.02, y - 0.1);
        string ball = kit.AddNode(new("TowBall", Body, new(0, y, z)) { Part = "coupling", Couples = "tow ball" });
        if (car.Detail.Parts > 0)
        {
            // a swan neck from under the floor; on a tall car it drops first
            double under = car.Skin.Places.Tail;
            kit.Tube(ball, [new(0, floor + 0.03, under + 0.42), new(0, low, under + 0.2), new(0, low, z + 0.07), new(0, low + 0.05, z), new(0, y - 0.01, z)], [0.028, 0.028, 0.026, 0.022, 0.017], Material.Mechanical, 7);
            if (car.Detail.Parts > 1) kit.Box(ball, new(0.1, low + 0.03, tail + 0.05), 0.07, 0.07, 0.05, Material.Plastic); // the socket for the lights
        }
        kit.Tube(ball, [new(0, y - 0.028, z), new(0, y - 0.014, z), new(0, y + 0.014, z), new(0, y + 0.028, z)], [0.012, 0.03, 0.03, 0.012], Material.Chrome, 10);
        if (d.Tow != "ball") Pull(car, z, IsDark(colours[Material.Paint2]));
        return new("tow ball", new(0, SmallTrailers.BallHeight, Maths.Fixed(z, 3)));
    }

    private static void Pull(CarBuild car, double ball, bool dark)
    {
        var d = car.Design;
        string id = d.Tow switch { "trailer" => "cartrailer", "boat" => "boattrailer", "hauler" => "carhauler", var same => same };
        var own = new Workshop(Designer.Design(new() { Type = id, Era = CarType.Get(id).Home! }), car.Detail, new Mesh());
        var coupling = VehicleBuilder.Draw(new BodyKit(own)).Coupling!;

        static string NameOf(string part) => part == Body ? "Trailer" : part + "_T";
        static double Raised(string part) => part is "Jockey" or "Leg_L" or "Leg_R" ? 0.2 : 0; // on the move these are wound up
        Vec3 Moved(Vec3 p, double up = 0) => new(p.X, p.Y - d.Lift + up, p.Z + ball - coupling.At.Z);

        // A wide car's corners meet the front of a caravan sooner, so it may not turn as far.
        car.AddNode(new("Trailer", Body, new(0, SmallTrailers.BallHeight - d.Lift, ball)) { Part = "trailer", Bend = new(Vec3.Up, 1, d.Width > 2 ? 0.9 : 1.1) });
        foreach (var n in own.Nodes.Values.Where(n => n.Name != Body)) car.AddNode(n.AtRest(NameOf(n.Name), NameOf(n.Parent!), Moved(n.Pivot, Raised(n.Name))));
        foreach (var p in own.Places) car.Places.Add(p with { Parent = NameOf(p.Parent), At = Moved(p.At) });
        foreach (var s in own.Spaces) car.AddSpace(s with { Parent = NameOf(s.Parent), Floor = Moved(s.Floor) });

        var known = new Dictionary<(int Point, double Up), int>();
        foreach (var f in own.Mesh.Faces)
        {
            double up = Raised(f.Part ?? Body);
            int[] corners = [.. f.Corners.Select(v => known.TryGetValue((v, up), out int id) ? id : known[(v, up)] = car.Mesh.Loose(Moved(own.Mesh.Points[v], up)))];
            var material = f.Material == Material.Paint2 && dark ? Material.Plate : f.Material; // a caravan in a black second colour looks like a hearse
            car.Mesh.Faces.Add(new(corners, material, f.Tag) { Normals = f.Normals, Part = NameOf(f.Part ?? Body) });
        }
    }

    private static bool IsDark(string colour)
    {
        int all = Convert.ToInt32(colour[1..], 16);
        return (all >> 16) * 0.3 + (all >> 8 & 255) * 0.59 + (all & 255) * 0.11 <= 110;
    }
}
