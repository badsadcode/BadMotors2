namespace BadMotors.Core;

/// <summary>The cab of a machine: a small body of bays with a door on the left, a seat and levers. It may stand off the middle, on its own side of the house.</summary>
/// <param name="X">Its middle.</param>
/// <param name="Half">Half its width.</param>
/// <param name="Floor">Height of the floor.</param>
/// <param name="Top">Height of the roof.</param>
/// <param name="Front">Its front end, as Z.</param>
/// <param name="Length">From front to back.</param>
/// <param name="SteeringWheel">False where levers do all the work.</param>
internal sealed record DriversCab(double X, double Half, double Floor, double Top, double Front, double Length, bool SteeringWheel = false)
{
    private double Belt => Maths.Lerp(Floor, Top, 0.42);

    /// <returns>Edges where the skin gapes.</returns>
    public int Build(BodyKit kit, string part)
    {
        var on = kit.Onto(part);
        int open = Shell(on, kit.Car, part);
        if (kit.Car.Detail.Opens) Furnish(kit, part);
        if (!kit.Fine) return open;
        kit.Tube(part, [new(X - 0.2, Floor + 0.3, Front + 0.012), new(X + 0.12, Belt + 0.45, Front - 0.018)], 0.011, Material.Trim, 4); // wiper
        foreach (int side in CarBuild.BothSides)
            RoundLamp.Draw(on, $"Headlight_C{CarBuild.Letter(side)}", new(X + side * (Half - 0.14), Top + 0.05, Front - 0.24), 0.06, 1, Material.LightHead, Material.Trim);
        return open;
    }

    /// <summary>It's built in the middle, like every body of bays, and then moved to its side.</summary>
    private int Shell(BodyKit on, Workshop car, string part)
    {
        var mesh = car.Mesh;
        int points = mesh.Points.Count;
        HashSet<Face> before = [.. mesh.Faces];
        HashSet<string> known = [.. car.Nodes.Keys];

        double eaves = Top - 0.17;
        double[] rake = [0, 0, 0, 0.07, 0.1, 0.16, 0.18];
        var body = new BayBody(on, new()
        {
            Front = Front,
            Profile = [(Half, Floor), (Half, Floor + 0.2), (Half, Belt), (Half - 0.03, eaves), (Half - 0.06, Top - 0.07), (Half * 0.6, Top - 0.01), (0, Top)],
            Windows = (2, 3),
            DoorWindows = (1, 3),
            Bays = [new(0.13), new(Length * 0.5, BayKind.Door, BayKind.Window), new(0.08), new(Length * 0.5 - 0.31, BayKind.Window), new(0.1)],
            Nose = new() { Cuts = [-1, -0.88, 0.88, 1], Windows = [[1]], Rows = (1, 3), Rake = row => rake[row] },
            Tail = new() { Cuts = [-1, -0.8, 0.8, 1], Windows = [[1]] },
            Paint = (_, _) => Material.Paint,
            Lined = true,
            Frame = 0.045,
            Doors = BayDoors.Hinged,
        });

        for (int i = points; i < mesh.Points.Count; i++) mesh.Points[i] = mesh.Points[i] with { X = mesh.Points[i].X + X };
        foreach (var f in mesh.Faces) if (!before.Contains(f) && f.Part is null or "Body") f.Part = part;
        foreach (var node in car.Nodes.Values) if (!known.Contains(node.Name) && node.Pivot != Vec3.Zero) node.Pivot = node.Pivot with { X = node.Pivot.X + X };
        return body.OpenEdges;
    }

    /// <summary>A seat, two consoles with a lever each, and pedals.</summary>
    private void Furnish(BodyKit kit, string part)
    {
        double z = Front - Length * 0.56, y = Floor + 0.05;
        string seat = kit.AddNode(new("Seat_Driver", part, new(X, y, z)) { Part = "seat" });
        kit.Box(seat, new(X, y + 0.2, z), 0.34, 0.3, 0.34, Material.Plastic);
        kit.Box(seat, new(X, y + 0.42, z), 0.48, 0.12, 0.46, Material.Seat, 0.04);
        kit.Box(seat, new(X, y + 0.8, z - 0.24), 0.46, 0.66, 0.1, Material.Seat, 0.04);
        foreach (int side in CarBuild.BothSides)
        {
            double x = X + side * Math.Min(0.33, Half - 0.12), pedal = X + side * 0.09;
            kit.Box(part, new(x, y + 0.36, z + 0.06), 0.12, 0.5, 0.5, Material.Plastic, 0.03);
            if (!kit.Fine) continue;
            kit.Tube(part, [new(x, y + 0.6, z + 0.24), new(x, y + 0.8, z + 0.27)], [0.012, 0.024], Material.Trim, 6);
            kit.Tube(part, [new(pedal, y, Front - 0.3), new(pedal, y + 0.34, Front - 0.38)], 0.012, Material.Mechanical, 5);
            kit.Box(part, new(pedal, y + 0.05, Front - 0.26), 0.12, 0.03, 0.24, Material.Mechanical);
        }
        if (SteeringWheel)
        {
            kit.Tube(part, [new(X, y, Front - 0.3), new(X, y + 0.72, Front - 0.46)], 0.04, Material.Plastic, 6);
            MachineKit.SteeringWheel(kit, part, new(X, y + 0.74, Front - 0.47), 0.19, 0.5);
        }
        kit.Box(part, new(X + Half - 0.13, y + 0.75, Front - 0.22), 0.1, 0.26, 0.05, Material.Plastic);
    }
}
