namespace BadMotors.Core;

/// <summary>The inside of the cabin: its lining, the seals round the doors, the seats, the dashboard and the steering wheel.</summary>
internal static class Cabin
{
    /// <summary>
    /// The lining is the skin's own inside, floor and wheel wells too. It's made while the skin is still in one piece, and runs from the foot of the windscreen to the foot of the rear one.
    /// </summary>
    public static void Line(CarBuild car)
    {
        if (!car.Detail.Opens) return;
        var (mesh, x) = (car.Mesh, car.Columns);
        bool InCabin(FaceTag t) => t.Patch is Patch.Side or Patch.Roof or Patch.Screen or Patch.Rear || (t.Patch is Patch.Band or Patch.Under && t.I >= x.Screen && t.I < x.RearPillar);
        bool IsWindowEdge(Face f) => f.Normals is null && f.Tag.Patch != Patch.Under;
        var skin = mesh.Faces.Where(f => f.Material != Material.Glass && InCabin(f.Tag)).ToList();
        double front = car.Skin.Band[x.Screen].Take(5).Min(p => p.Z);
        car.Lining = mesh.Line([.. skin.Where(f => !IsWindowEdge(f))], [.. skin.Where(IsWindowEdge)], CarBuild.WallDepth, Material.Interior, front);
    }

    public static void Furnish(CarBuild car)
    {
        foreach (var (face, source) in car.Lining.Faces) // a door takes its lining along
            face.Part = source?.Part is { } p && (p.StartsWith("Door") || p.StartsWith("Trunk")) ? p : "Body";
        if (car.Include.Interior && car.Detail.Opens)
        {
            Seal(car);
            Fit(car);
            return;
        }
        var hidden = car.Lining.Faces.Select(f => f.Face).Where(f => f.Part == "Body").ToHashSet();
        car.Mesh.Faces.RemoveAll(hidden.Contains);
    }

    /// <summary>Door seals: a narrow strip just behind each joint in the lining, because edges that only touch still sparkle on screen.</summary>
    private static void Seal(CarBuild car)
    {
        var mesh = car.Mesh;
        var body = new HashSet<(int, int)>();
        foreach (var (f, _) in car.Lining.Faces.Where(f => f.Face.Part == "Body"))
            for (int i = 0; i < f.Corners.Length; i++) body.Add((f.Corners[i], f.Corners[(i + 1) % f.Corners.Length]));
        foreach (var (f, _) in car.Lining.Faces.Where(f => f.Face.Part != "Body"))
            for (int i = 0; i < f.Corners.Length; i++)
            {
                int a = f.Corners[i], b = f.Corners[(i + 1) % f.Corners.Length];
                if (!body.Contains((b, a))) continue;
                var n = mesh.FlatNormal(f);
                Vec3 p = mesh.Points[a] - n * 0.002, q = mesh.Points[b] - n * 0.002, across = Vec3.Cross(n, q - p).Unit() * 0.007;
                if (mesh.Add([mesh.Loose(p - across), mesh.Loose(q - across), mesh.Loose(q + across), mesh.Loose(p + across)], Material.Interior, FaceTag.Hidden) is { } strip) strip.Part = "Body";
            }
    }

    private static void Fit(CarBuild car)
    {
        var (d, skin, x) = (car.Design, car.Skin, car.Columns);
        double floor = skin.FloorY + 0.06, halfWidth = d.Width / 2 - 0.13, driver = halfWidth * 0.5;

        // The dashboard follows the foot of the windscreen, from door to door.
        double dash = skin.ShoulderZ(x.FrontDoor) - 0.1;
        car.Box("Body", new(0, d.CowlY - 0.075, dash), skin.House[x.FrontDoor - x.Screen][1].X * 2 - 0.06, 0.19, 0.34, Material.Interior, chamfer: 0.04);

        double seatY = floor + (d.Height > 1.6 ? 0.3 : 0.2);
        var (front, rear) = SeatRows(car, Math.Max(Math.Min(dash - 0.72, skin.ShoulderZ(x.MiddlePillar) + 0.42), -9));
        Seat(car, "Seat_FL", new(driver, seatY, front), 0.5, 0.56);
        Seat(car, "Seat_FR", new(-driver, seatY, front), 0.5, 0.56);
        Seat(car, "Seat_Rear", new(0, seatY, rear), Math.Min(halfWidth * 1.75, skin.FloorHalfWidth * 2 - 0.07), 0.5);
        SteeringWheel(car, new(driver, d.CowlY - 0.03, dash - 0.27));
    }

    /// <summary>In a very short car the front seats move up a little and the bench back over the axle, until there's room for knees.</summary>
    private static (double Front, double Rear) SeatRows(CarBuild car, double front)
    {
        double bench = Math.Max(front - 0.82, car.Skin.Places.RearAxle + 0.42);
        double missing = Math.Max(0, 0.58 - (front - bench)), forward = Math.Min(0.12, missing);
        return (front + forward, bench - Math.Min(0.27, missing - forward));
    }

    private static void Seat(CarBuild car, string name, Vec3 at, double width, double backHeight)
    {
        const double tilt = 0.24;
        var material = car.Design.Leather == "none" ? Material.Interior : Material.Leather;
        double height = Math.Min(backHeight, car.Design.Height - at.Y - 0.28);
        car.AddNode(new(name, "Body", at) { Part = "seat" });
        car.Box(name, at, width, 0.16, 0.5, material, chamfer: 0.035);
        car.Box(name, new(at.X, at.Y + 0.04 + height / 2, at.Z - 0.26 - tilt * height * 0.4), width * 0.96, height, 0.13, material, chamfer: 0.06,
            frame: new(Vec3.Right, new Vec3(0, 1, -tilt).Unit(), new Vec3(0, tilt, 1).Unit()));
    }

    private static void SteeringWheel(CarBuild car, Vec3 at)
    {
        const string name = "SteeringWheel";
        const int segments = 12;
        var mesh = car.Mesh;
        car.AddNode(new(name, "Body", at) { Part = "steering" });
        Vec3 axis = new Vec3(0, 0.42, -1).Unit(), up = Vec3.Cross(axis, Vec3.Right);
        int[] Ring(double r, double forward) => [.. Enumerable.Range(0, segments).Select(i =>
        {
            double a = (double)i / segments * Math.PI * 2;
            return mesh.Loose(at + (axis * forward + (Vec3.Right * (Math.Cos(a) * r) + up * (Math.Sin(a) * r))));
        })];
        int[][] rings = [Ring(0.19, 0), Ring(0.175, 0.012), Ring(0.16, 0), Ring(0.175, -0.012)];
        var rim = new List<Face>();
        for (int k = 0; k < 4; k++)
            for (int i = 0; i < segments; i++)
            {
                int j = (i + 1) % segments, next = (k + 1) % 4;
                if (mesh.Add([rings[k][i], rings[k][j], rings[next][j], rings[next][i]], Material.Trim, FaceTag.Plain) is { } f) rim.Add(f);
            }
        mesh.Shade(rim, 90);
        CarBuild.Claim(rim, name);
        car.Box(name, at, 0.33, 0.035, 0.02, Material.Trim, frame: new(Vec3.Right, up, axis));
    }
}
