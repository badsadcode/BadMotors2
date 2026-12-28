namespace BadMotors.Core;

/// <summary>The inside of the cabin: its lining, the seals round the doors, the seats, the dashboard and the steering wheel.</summary>
internal static class Cabin
{
    /// <summary>
    /// The lining is the skin's own inside, floor and wheel wells too. It's made while the skin is still in one piece.
    /// It runs from the foot of the windscreen to the foot of the rear one, or to the tail when the back is one with the cabin.
    /// </summary>
    public static void Line(CarBuild car)
    {
        if (!car.Detail.Opens) return;
        var (d, mesh, x) = (car.Design, car.Mesh, car.Columns);
        bool openBack = d.ShortDeck || d.PanelVan;
        int end = openBack ? x.Last : x.RearPillar;
        bool InCabin(FaceTag t) => t.Patch is Patch.Side or Patch.Roof or Patch.Screen or Patch.Rear || (t.Patch == Patch.Deck && openBack) || (t.Patch is Patch.Band or Patch.Under && t.I >= x.Screen && t.I < end);
        bool IsWindowEdge(Face f) => f.Normals is null && f.Tag.Patch != Patch.Under;
        var skin = mesh.Faces.Where(f => f.Material != Material.Glass && InCabin(f.Tag)).ToList();
        double front = d.Fender is not null ? car.Skin.Places.ScreenFoot + 0.05 : car.Skin.Band[x.Screen].Take(5).Min(p => p.Z);
        car.Lining = mesh.Line([.. skin.Where(f => !IsWindowEdge(f))], [.. skin.Where(IsWindowEdge)], car.WallDepth, Material.Interior, front);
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
        double dash = DashZ(car);
        car.Box("Body", new(0, d.CowlY - 0.075, dash), skin.House[car.FrontDoorStart - x.Screen][1].X * 2 - (d.DoorsOverWheels ? 0.12 : 0.06), 0.19, 0.34, Material.Interior, chamfer: 0.04);

        double seatY = floor + (d.Height > 1.6 ? 0.3 : 0.2);
        bool roundTwoSeater = d.Round != 0 && d.Seats == 2;
        double seats = Math.Max(Math.Min(dash - 0.72, skin.ShoulderZ(x.MiddlePillar) + 0.42), roundTwoSeater ? skin.Places.RearFoot + 0.72 : -9);
        var (front, bench) = SeatRows(car, seats);
        double back = roundTwoSeater ? 0.42 : 0.56;
        Seat(car, "Seat_FL", new(driver, seatY, front), 0.5, back);
        Seat(car, "Seat_FR", new(-driver, seatY, front), 0.5, back);
        if ((!d.PanelVan || d.Glazed) && (!d.IsPickup || d.HasCrewCab) && d.Seats > 2)
        {
            int rows = d.Rows ?? 1;
            for (int row = 0; row < rows; row++)
            {
                double z = d.HasCrewCab ? Math.Max(seats - 0.9, skin.Places.RearFoot + 0.42)
                    : d.Rows is not null ? Maths.Lerp(seats - 0.86, Math.Min(seats - 1.0, skin.Places.Tail + 0.52), (double)row / Math.Max(1, rows - 1))
                    : bench;
                Seat(car, row > 0 ? $"Seat_Row_{row + 2}" : "Seat_Rear", new(0, seatY, z), Math.Min(halfWidth * 1.75, skin.FloorHalfWidth * 2 - 0.07), 0.5);
            }
        }
        if (d.Galley) Campers.LivingRoom(car, floor, halfWidth, seats);
        SteeringWheel(car, new(driver, d.CowlY - 0.03, dash - 0.27));
        if (d.PanelVan && !d.Glazed) Bulkhead(car, floor, halfWidth, Math.Min(skin.ShoulderZ(x.MiddlePillar) - 0.12, seats - 0.5));
    }

    private static double DashZ(CarBuild car)
    {
        var (d, skin, x) = (car.Design, car.Skin, car.Columns);
        double dash = skin.ShoulderZ(car.FrontDoorStart) - (d.DoorsOverWheels ? 0.3 : 0.1);
        // A truck's door begins far back: there the whole workplace moves forward until the seats are inside.
        return d.IsPickup && d.ScreenBase < 0 ? Math.Max(dash, Math.Min(skin.ShoulderZ(x.Screen) - 0.3, skin.ShoulderZ(x.MiddlePillar) + 1.18)) : dash;
    }

    /// <summary>Where the front seats and the bench behind them go. In a very short car the front ones move up a little and the bench back over the axle, until there's room for knees.</summary>
    public static (double Front, double Rear) SeatRows(CarBuild car, double front)
    {
        var d = car.Design;
        double bench = Math.Max(front - 0.82, car.Skin.Places.RearAxle + (d.ShortDeck ? 0.32 : 0.42));
        double missing = d.Seats > 2 && !d.HasCrewCab && d.Rows is null ? Math.Max(0, 0.58 - (front - bench)) : 0, forward = Math.Min(d.Top == "open" ? 0.16 : 0.12, missing);
        return (front + forward, bench - Math.Min(0.27, missing - forward));
    }

    private static void Seat(CarBuild car, string name, Vec3 at, double width, double backHeight)
    {
        const double tilt = 0.24;
        var material = car.Design.SeatMaterial;
        double height = Math.Min(backHeight, car.Design.Height - at.Y - 0.28);
        car.AddNode(new(name, "Body", at) { Part = "seat" });
        car.Box(name, at, width, 0.16, 0.5, material, chamfer: 0.035);
        car.Box(name, new(at.X, at.Y + 0.04 + height / 2, at.Z - 0.26 - tilt * height * 0.4), width * 0.96, height, 0.13, material, chamfer: 0.06,
            frame: new(Vec3.Right, new Vec3(0, 1, -tilt).Unit(), new Vec3(0, tilt, 1).Unit()));
    }

    /// <summary>The wall behind the seats of a van.</summary>
    private static void Bulkhead(CarBuild car, double floor, double half, double at)
    {
        double top = car.Design.Height - 0.12;
        Vec3[] Sheet(double z) => [new(-half, floor, z), new(half, floor, z), new(half * 0.93, top, z), new(-half * 0.93, top, z)];
        CarBuild.Claim(car.Mesh.Prism(Sheet(at), Sheet(at - 0.02), Material.Interior), "Body");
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
