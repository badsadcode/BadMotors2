namespace BadMotors.Core;

/// <summary>
/// The people in vehicles that nobody can look into, so no seats are drawn. They sit with their heads just under their hatch.
/// Everything is measured from the drawn parts, so a slider that moves a hatch moves whoever is below it.
/// </summary>
internal sealed class Crews
{
    private const string Body = "Body", Turret = "Turret";

    private readonly IReadOnlyList<CarPart> _parts;
    private readonly List<PlaceMark> _crew = [];

    private Crews(IReadOnlyList<CarPart> parts) => _parts = parts;

    /// <param name="shape">What the vehicle is, see <see cref="CarType.Shape"/>.</param>
    public static List<PlaceMark> Of(string? shape, IReadOnlyList<CarPart> parts)
    {
        var crews = new Crews(parts);
        switch (shape)
        {
            case "tank": crews.Tank(); break;
            case "howitzer": crews.Howitzer(); break;
            case "carrier": crews.Carrier(); break;
            case "scout": crews.Scout(); break;
            case "mrap": crews.MineProofTruck(); break;
            case "apc": crews.TroopCarrier(); break;
            case "halftrack": crews.HalfTrack(); break;
            case "motorbike": crews.Riders(); break;
            case "lander": crews.Lander(); break;
            case "walker": crews.Under("driver", "Hatch", Turret, 1.0); break;
        }
        return crews._crew;
    }

    private Extent? Find(string name) => _parts.FirstOrDefault(p => p.Node.Name == name)?.Extent();
    private Extent Box(string name) => Find(name)!.Value;

    private void Sit(string role, string parent, Vec3 at, string? door = null, string pose = "sit", double turn = 0) => _crew.Add(new(parent, at, role, pose, turn, door));

    /// <summary>Somebody below a hatch, `drop` metres from its lid to the seat.</summary>
    private void Under(string role, string hatch, string parent = Body, double drop = 0.93)
    {
        var lid = Box(hatch);
        Sit(role, parent, new(lid.Middle.X, lid.High.Y - drop, lid.Middle.Z), hatch);
    }

    /// <summary>Two rows that look at each other.</summary>
    private void Troops(double x, double y, IEnumerable<double> rows, string door)
    {
        foreach (double z in rows)
            foreach (int side in CarBuild.BothSides) Sit("passenger", Body, new(side * x, y, z), door, turn: -side * Math.PI / 2);
    }

    private void Tank()
    {
        var (lid, turret) = (Box("Hatch_Commander"), Box(Turret));
        Under("driver", "Hatch_Driver");
        Under("commander", "Hatch_Commander", Turret);
        Sit("gunner", Turret, new(lid.Middle.X, lid.High.Y - 1.12, Math.Min(lid.Middle.Z + 0.75, turret.High.Z - 0.45)), "Hatch_Commander");
        Under("loader", "Hatch_Loader", Turret);
    }

    private void Howitzer()
    {
        var lid = Box("Hatch_Commander");
        Under("driver", "Hatch_Driver");
        Under("commander", "Hatch_Commander", Turret, 1.1);
        Sit("gunner", Turret, new(lid.Middle.X, lid.High.Y - 1.25, lid.Middle.Z + 0.75), "Door_TL");
        Under("loader", "Hatch_Loader", Turret, 1.1);
    }

    /// <summary>A driver and a commander side by side, and a gunner who hangs in the turret.</summary>
    private void Three(string gunnersHatch)
    {
        var turret = Box(Turret);
        Under("driver", "Hatch_FL");
        Under("commander", "Hatch_FR");
        Sit("gunner", Turret, new(0, turret.High.Y - 1.12, turret.Middle.Z - 0.1), gunnersHatch);
    }

    private void Scout() => Three("Hatch_FL");

    private void Carrier()
    {
        Three("Hatch_R");
        var hatch = Box("Hatch_R");
        Troops(0.62, hatch.High.Y - 1.05, new[] { 0.55, 0, -0.55 }.Select(z => hatch.Middle.Z + z), "Hatch_R");
    }

    private void MineProofTruck()
    {
        Extent front = Box("Door_FL"), back = Box("Door_R"), turret = Box(Turret);
        double x = front.Middle.X, y = front.Low.Y + 0.32;
        Sit("driver", Body, new(x * 0.5, y, front.Middle.Z), "Door_FL");
        Sit("commander", Body, new(-x * 0.5, y, front.Middle.Z), "Door_FR");
        Sit("gunner", Turret, new(0, y - 0.32, turret.Middle.Z - 0.15), "Door_R", "stand");
        Troops(x * 0.62, y, new[] { 0.6, 1.2, 1.8 }.Select(z => back.Middle.Z + z), "Door_R");
    }

    /// <summary>The troops have drawn benches.</summary>
    private void TroopCarrier()
    {
        var lid = Box("Hatch_Commander");
        Under("driver", "Hatch_Driver");
        Sit("gunner", Turret, new(0, lid.High.Y - 1.05, lid.Middle.Z), "Hatch_Commander");
    }

    /// <summary>Everybody else has a drawn seat.</summary>
    private void HalfTrack() => Sit("gunner", Turret, new(0, Box("Seat_BenchL").Low.Y, Box(Turret).Middle.Z - 0.45), "Door_R", "stand");

    /// <summary>A driver and a gunner in the cabin. They get out onto the vehicle deck.</summary>
    private void Lander()
    {
        Extent glass = Box("Windshield"), door = Box("Door_FR");
        foreach (int side in CarBuild.BothSides)
            _crew.Add(new(Body, new(glass.Middle.X + side * 0.4, glass.Low.Y - 0.2, glass.High.Z - 1.15), side > 0 ? "driver" : "gunner", Door: "Door_FR") { Exit = new(door.High.X + 0.55, door.Low.Y, door.Middle.Z) });
    }

    private void Riders()
    {
        var seat = Box("Seat");
        double length = seat.High.Z - seat.Low.Z, y = seat.High.Y - 0.03;
        Sit("driver", Body, new(0, y - 0.02, seat.High.Z - length * 0.27), pose: "ride");
        Sit("passenger", Body, new(0, y, seat.High.Z - length * 0.72), pose: "ride");
        if (Find("Sidecar") is { } car) Sit("passenger", "Sidecar", new(car.Middle.X, car.Low.Y + 0.4, car.Low.Z + (car.High.Z - car.Low.Z) * 0.35));
    }
}
