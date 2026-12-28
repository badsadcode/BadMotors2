namespace BadMotors.Core;

/// <summary>Truck tractors: what stands on the frame behind the cab instead of a load. Sleeper, coupling plate, fenders, air lines, and, if asked for, a whole trailer.</summary>
internal static class BigRig
{
    private const string Body = "Body";
    /// <summary>How far a trailer may turn on its coupling, in radians.</summary>
    private const double WidestTurn = 1.1;

    /// <summary>Length of the box behind the cab where the driver sleeps.</summary>
    public static double SleeperLength(CarDesign d) => d.Load == "fifth" && d.Sleeper > 0.3 ? d.Sleeper : 0;

    /// <summary>As wide as the cab and a little higher.</summary>
    private static void Sleeper(BodyKit kit, double cabBack)
    {
        var d = kit.Car.Design;
        double length = SleeperLength(d);
        if (length == 0) return;
        double half = d.Width / 2 - 0.02, y = d.Clearance + 0.42, taller = d.TallSleeper ?? 0.12, height = d.Height + taller, front = cabBack + 0.04, back = front - length, middle = (front + back) / 2;
        string part = kit.AddNode(new("Sleeper", Body, new(0, y, middle)) { Part = "sleeper" });
        double slope = Math.Min(length * 0.5, (d.TallSleeper ?? 0) * 0.55), top = Math.Min(height, d.Height - 0.02);
        Side[] outline = [new(front, y), new(front, top), new(front - slope - 0.06, height), new(back + 0.06, height), new(back, height - 0.08), new(back, y)];
        kit.Plate(part, outline, -half + 0.07, half - 0.07, Material.Paint);
        foreach (int side in Workshop.BothSides)
            kit.Plate(part, [.. outline.Select(p => new Side(Maths.Lerp(p.Z, middle, 0.02), Math.Min(p.Y, height - 0.06)))], side * (half - 0.08), side * half, Material.Paint);
        if (kit.Detail == 0) return;

        double window = Math.Min(0.62, length * 0.5), glass = Maths.Lerp(d.CowlY, d.Height, 0.42);
        foreach (int side in Workshop.BothSides)
        {
            double x = side * (half + 0.004);
            kit.Box(part, new(x, glass, middle - 0.05), 0.02, 0.36, window, d.TrimMaterial);
            kit.Box(part, new(x + side * 0.004, glass, middle - 0.05), 0.02, 0.3, window - 0.06, Material.GlassDark);
            if (!kit.Fine) continue;
            kit.Box(part, new(x, y + 0.3, middle), 0.02, 0.44, length * 0.74, Material.Paint); // the luggage locker
            kit.Box(part, new(x + side * 0.01, y + 0.44, middle + length * 0.28), 0.02, 0.03, 0.1, Material.Chrome);
            kit.Box(part, new(x, y + 0.02, middle), 0.03, 0.07, length * 0.98, d.TrimMaterial);
        }
    }

    /// <summary>Chrome and lamps for a tractor with a face to show: air cleaners beside the cowl, horns and five amber lamps on the roof.</summary>
    public static void Dress(CarBuild car)
    {
        var (d, skin) = (car.Design, car.Skin);
        var kit = new BodyKit(car);
        bool chrome = d.Dress == "chrome";
        if (chrome) foreach (int side in Workshop.BothSides) AirCleaner(kit, skin.BandAt(car.Columns.FrontDoor - 0.9, 5, side).Point, side);

        double z = skin.Places.RoofFront - 0.16;
        string lamps = kit.AddNode(new("RoofLamps", Body, new(0, d.Height, z)) { Part = "light" });
        foreach (double u in new[] { -0.8, -0.3, 0, 0.3, 0.8 })
            kit.Box(lamps, new(u * skin.RoofX(z), skin.RoofY(z) + 0.005 - Math.Pow(Math.Abs(u), 3) * 0.03, z), 0.09, 0.06, 0.12, Material.LightIndicator);
        if (!chrome || !kit.Fine) return;
        foreach (int side in Workshop.BothSides)
        {
            double x = side * 0.42 * skin.RoofX(z), y = skin.RoofY(z) + 0.07;
            kit.Tube(lamps, [new(x, y, z - 0.62), new(x, y, z - 0.15), new(x, y, z + 0.03)], [0.03, 0.035, 0.08], Material.Chrome, 8);
            kit.Box(lamps, new(x, y - 0.05, z - 0.35), 0.04, 0.07, 0.06, Material.Trim);
        }
    }

    private static void AirCleaner(BodyKit kit, Vec3 cowl, int side)
    {
        var at = cowl with { X = cowl.X + side * 0.13 };
        string part = kit.AddNode(new($"AirCleaner_{Workshop.Letter(side)}", Body, at) { Part = "air cleaner" });
        (double Up, double Radius)[] can = kit.Fine ? [(-0.5, 0.1), (-0.44, 0.17), (0.2, 0.17), (0.3, 0.07), (0.34, 0.07), (0.44, 0.12), (0.47, 0.09)] : [(-0.46, 0.15), (0.22, 0.16), (0.32, 0.07), (0.46, 0.11)];
        kit.Tube(part, [.. can.Select(c => at with { Y = at.Y + c.Up })], [.. can.Select(c => c.Radius)], Material.Chrome, 10);
        kit.Box(part, new(at.X - side * 0.12, at.Y - 0.1, at.Z), 0.12, 0.05, 0.05, Material.Trim);
    }

    /// <summary>The coupling and everything round it. Returns where the tail lamps go.</summary>
    public static LampPlace Build(CarBuild car, BedPlace bed, double cabBack)
    {
        var (d, z) = (car.Design, car.Skin.Places);
        var kit = new BodyKit(car);
        double radius = d.WheelRadius, rail = bed.Rail, height = SemiTrailer.CoupleHeight(radius);
        bool two = d.Axles > 1, alone = d.Trailer == "none";
        double first = two ? Wheels.MiddleAxle(car) : z.RearAxle, kingpin = two ? Maths.Lerp(first, z.RearAxle, 0.42) : z.RearAxle + 0.28;
        Sleeper(kit, cabBack);

        double deck = rail + 0.11, deckFront = bed.Front + 0.1, deckBack = first + radius + 0.12;
        if (deckFront - deckBack > 0.25 && kit.Detail > 0) kit.Slab(Body, (-0.55, 0.55), (deck, deck + 0.02), (deckBack, deckFront), Material.Rim);
        CouplingPlate(kit, height, kingpin, rail, alone);
        if (kit.Detail > 0) Fenders(kit, two ? [first, z.RearAxle] : [z.RearAxle], bed.Width, height);
        if (kit.Fine) AirLines(kit, bed.Front - 0.02, deck, alone ? null : kingpin + 1.06);
        if (!alone) HitchUp(kit, height, kingpin);
        kit.Box(Body, new(0, rail + 0.03, bed.Back + 0.05), bed.Width - 0.1, 0.07, 0.05, Material.Trim); // carries the lamps
        return new(Body, rail + 0.03, bed.Back);
    }

    /// <summary>The "fifth wheel": a plate with a slot towards the back, where the kingpin of a trailer slides in.</summary>
    private static void CouplingPlate(BodyKit kit, double y, double z, double rail, bool alone)
    {
        string part = kit.AddNode(new("FifthWheel", Body, new(0, y, z)) { Part = "coupling", Couples = "fifth wheel" });
        foreach (int side in Workshop.BothSides) kit.Box(part, new(side * 0.4, (rail + y) / 2, z), 0.1, y - rail - 0.04, 0.34, Material.Mechanical);
        kit.Slab(part, (-0.44, 0.44), (y - 0.07, y - 0.006), (z - 0.12, z + 0.42), Material.Mechanical, alone && kit.Detail > 0 ? 0.02 : 0);
        if (!alone) return;
        foreach (int side in Workshop.BothSides)
            kit.FlatPlate(part, [(side * 0.05, z - 0.1), (side * 0.44, z - 0.1), (side * 0.42, z - 0.34), (side * 0.2, z - 0.5), (side * 0.13, z - 0.46)], y - 0.07, y - 0.008, Material.Mechanical);
    }

    /// <summary>Full fenders over the driven wheels, or chromed quarters of one.</summary>
    private static void Fenders(BodyKit kit, double[] axles, double width, double couple)
    {
        var d = kit.Car.Design;
        double radius = d.WheelRadius, outer = width / 2 - 0.08 - d.TyreWidth / 2, wide = d.Twin ? 2 * d.TyreWidth + 0.03 : d.TyreWidth, x = d.Twin ? outer - (d.TyreWidth + 0.03) / 2 : outer;
        double[] full = [0.3, 0.8, 1.3, 1.84, 2.34, 2.84], before = [1.4, 1.8, 2.25, 2.7], after = [0.5, 0.95, 1.4, 1.75], over = [0.35, 0.95, 1.57, 2.2, 2.8];
        foreach (int side in Workshop.BothSides)
            foreach (var (i, z) in axles.Index())
            {
                double[] angles = !d.Quarter ? full : [.. (i > 0 ? after : axles.Length > 1 ? before : over).Select(a => Math.PI - a)];
                string part = kit.AddNode(new($"Mudguard_{Workshop.Letter(side)}", Body, Vec3.Zero) { Part = "fender" });
                kit.Mudguard(part, new(z, radius), Math.Min(radius + 0.05, couple - 0.05 - radius), 0.02, angles, wide / 2 + 0.03, d.Quarter ? Material.Chrome : Material.Plastic, side * x);
            }
    }

    /// <summary>Two hoses and a cable on a stand behind the cab: hung up in loops, or slack to the trailer's front wall.</summary>
    private static void AirLines(BodyKit kit, double z, double deck, double? trailer)
    {
        double top = deck + 0.95;
        kit.Box(Body, new(0, (deck + top) / 2, z), 0.06, top - deck, 0.06, Material.Trim);
        kit.Box(Body, new(0, top, z), 0.4, 0.05, 0.06, Material.Trim);
        foreach (var (x, material) in new[] { (-0.12, Material.LightTail), (0, Material.Trim), (0.12, Material.LightIndicator) })
        {
            Vec3[] line = trailer is { } far
                ? [new(x, top, z), new(x, top - 0.22, Maths.Lerp(z, far, 0.3)), new(x, top - 0.22, Maths.Lerp(z, far, 0.7)), new(x, top - 0.05, far)]
                : [new(x, top, z - 0.02), new(x, top - 0.35, z - 0.13), new(x, top - 0.62, z - 0.08), new(x, top - 0.35, z - 0.03), new(x, top - 0.1, z - 0.06)];
            kit.Tube(Body, line, 0.013, material, 4);
        }
    }

    /// <summary>A trailer on the coupling, all of it on the part `Trailer`, which turns about the kingpin. The tractor's second colour is the trailer's first.</summary>
    private static void HitchUp(BodyKit kit, double y, double z)
    {
        var d = kit.Car.Design;
        int before = kit.Car.Mesh.Faces.Count;
        kit.AddNode(new("Trailer", Body, new(0, y, z)) { Part = "trailer", Bend = new(Vec3.Up, 1, WidestTurn) });
        new SemiTrailer(kit.Onto("Trailer"), new()
        {
            Kind = d.Trailer, Length = d.TrailerL, Width = 2.55, Height = d.Us ? 4.05 : 3.98, WheelRadius = Math.Min(d.WheelRadius, 0.51), CoupleY = y, Kingpin = z, IsAmerican = d.Us,
            Cargo = d.Trailer switch { "flat" => "container", "dump" => "gravel", _ => "none" }, OnTheRoad = true,
        }).Build();
        foreach (var f in kit.Car.Mesh.Faces.Skip(before))
            f.Material = f.Material switch { Material.Paint => Material.Paint2, Material.Paint2 => Material.Paint, var other => other };
    }
}
