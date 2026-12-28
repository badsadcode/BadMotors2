namespace BadMotors.Core;

/// <summary>
/// Everything to sleep in: a roof that pops up, a high roof, a van's living room, a canopy or a camper on a pickup, and an awning.
/// The boxes are bodies of bays, so their windows are real and there's a home behind them. The motorhome's own box is in <see cref="Motorhome"/>.
/// </summary>
internal static class Campers
{
    private const string Body = "Body";

    // ---------------------------------------------------------------- roofs

    /// <summary>Folds of the canvas under a pop-up roof, and how far that roof opens.</summary>
    private const int Folds = 6;
    private const double PopAngle = 0.4;

    public static void Roof(CarBuild car)
    {
        var (d, skin, z) = (car.Design, car.Skin, car.Skin.Places);
        var kit = new BodyKit(car);
        double front = z.RoofFront - 0.16, back = Math.Max(z.RoofRear + 0.12, front - 2.7);
        double half = Math.Min(skin.RoofX(front - 0.2), skin.RoofX(back)) - 0.05, y = Math.Max(skin.RoofY(front), skin.RoofY((front + back) / 2)) - 0.012;
        if (d.Poptop == "high") HighRoof(car, kit, front, back, half + 0.02, y);
        else PopUpRoof(kit, front, back, half, y);
    }

    /// <summary>One moulding, with small windows in its flanks.</summary>
    private static void HighRoof(CarBuild car, BodyKit kit, double front, double back, double half, double y)
    {
        var z = car.Skin.Places;
        const double height = 0.46;
        double rear = Math.Max(z.RoofRear - 0.02, z.Tail + 0.1), top = y + height;
        Block(kit, Body, [new(z.RoofFront + 0.08, y - 0.05), new(z.RoofFront - 0.1, y + 0.16), new(z.RoofFront - 0.5, top - 0.03), new(z.RoofFront - 0.8, top), new(rear + 0.16, top - 0.02), new(rear + 0.02, top - 0.14), new(rear - 0.02, y - 0.05)],
            half, Material.Paint, 0.16, 0.8);
        if (kit.Detail == 0) return;
        foreach (int side in CarBuild.BothSides)
            foreach (double t in new[] { 0.38, 0.72 }) SidePane(kit, Body, new(side * (half - 0.075), y + 0.17, Maths.Lerp(z.RoofFront - 0.3, rear, t)), 0.5, 0.16);
        Vent(kit, Body, top, Maths.Lerp(front, back, 0.6));
    }

    /// <summary>
    /// Lid and canvas fold down into one another: every fold is a wedge on the lid's own hinge and turns by its share of the angle, like the hood of a pram.
    /// </summary>
    private static void PopUpRoof(BodyKit kit, double front, double back, double half, double y)
    {
        const double step = PopAngle / Folds, tray = 0.05;
        var car = kit.Car;
        double length = front - back, thick = length * Math.Sin(step) + 0.02;
        var hinge = new Vec3(0, y, back);
        kit.Box(Body, new(0, y - tray / 2 + 0.006, (front + back) / 2), half * 2 - 0.06, tray, length - 0.1, Material.Trim);
        string lid = car.AddNode(new("PopTop", Body, hinge) { Part = "pop-up roof", Hinge = new(Vec3.Right, -PopAngle) });
        Block(kit, lid, [new(front + 0.03, y - 0.03), new(front - 0.02, y + thick * 0.8), new(front - 0.1, y + thick * 1.06), new(back + 0.12, y + thick * 0.86), new(back - 0.02, y + thick * 0.4), new(back - 0.02, y - 0.03)],
            half + 0.03, Material.Paint2, 0.07, 0.86);
        if (kit.Detail == 0) return;
        Vent(kit, lid, y + thick * 0.94, Maths.Lerp(front, back, 0.62));

        double wide = half - 0.05, narrow = half - 0.085, far = length - 0.07, near = length - 0.115, cos = Math.Cos(step), sin = Math.Sin(step), low = y + 0.002;
        for (int i = 0; i < Folds; i++)
        {
            double turn = Maths.Fixed(-step * i, 4);
            string part = car.AddNode(new($"Canvas_{i + 1}", Body, hinge) { Part = "canvas", Hinge = new(Vec3.Right, turn != 0 ? turn : -0.0001) });
            Vec3 a = new(wide, low, back + far), b = a.OnSide(-1), c = new(-wide, low, back), e = c.OnSide(-1);
            Vec3 left = new(narrow, low + sin * 0.5 * near, back + near), right = left.OnSide(-1); // the canvas hangs in a little between two hoops
            Vec3 upLeft = new(wide, low + sin * far, back + cos * far), upRight = upLeft.OnSide(-1);
            CarBuild.Claim(car.Mesh.Solid([[a, b, c, e], [e, c, upRight, upLeft], [a, b, right, left], [left, right, upRight, upLeft], [e, a, left], [e, left, upLeft], [c, b, right], [c, right, upRight]], Material.Fabric), part);
        }
    }

    // ---------------------------------------------------------------- pieces

    /// <summary>A side view pulled out across the car: `half` its width, the last `edge` of it narrowing to `scale` of its size.</summary>
    public static void Block(BodyKit kit, string part, Side[] view, double half, Material material, double edge = 0.05, double scale = 0.94)
    {
        var centre = new Side(view.Average(p => p.Z), view.Average(p => p.Y));
        Vec3[] Ring(double x, double size) => [.. view.Select(p => Side.Mix(centre, p, size).At(x))];
        Vec3[][] rings = kit.Detail > 0 ? [Ring(-half, scale), Ring(-half + edge, 1), Ring(half - edge, 1), Ring(half, scale)] : [Ring(-half, 1), Ring(half, 1)];
        var polygons = new List<Vec3[]> { rings[0], rings[^1] };
        for (int i = 0; i + 1 < rings.Length; i++) polygons.AddRange(Mesh.Walls(rings[i], rings[i + 1]));
        CarBuild.Claim(kit.Car.Mesh.Solid(polygons, material, 34), part);
    }

    /// <summary>A window that's only drawn on a wall at the side: a rubber frame with dark glass in it.</summary>
    public static void SidePane(BodyKit kit, string part, Vec3 at, double width, double height)
    {
        kit.Box(part, at, 0.024, height + 0.07, width + 0.07, Material.Trim);
        kit.Box(part, at, 0.034, height, width, Material.GlassDark);
    }

    public static void Vent(BodyKit kit, string part, double y, double z) => kit.Box(part, new(0, y + 0.02, z), 0.42, 0.07, 0.46, Material.Plate, chamfer: 0.025);

    /// <summary>The room over a cab: as wide as the box behind it, with windows in its cheeks. It reaches from `back` to `front`.</summary>
    public static void Alcove(BodyKit kit, double half, double floor, double top, double back, double front)
    {
        double h = top - floor;
        Block(kit, Body, [new(back, floor), new(front - 0.34, floor), new(front - 0.02, floor + h * 0.36), new(front, floor + h * 0.52), new(front - 0.16, top - 0.09), new(front - 0.42, top), new(back, top)], half, Material.Paint, 0.05, 0.95);
        if (kit.Detail > 0 && front - back > 0.95)
            foreach (int side in CarBuild.BothSides)
                SidePane(kit, Body, new(side * (half - 0.006), floor + h * 0.54, Maths.Lerp(back, front, 0.45)), Math.Min(0.62, (front - back) * 0.42), Math.Min(0.26, h * 0.4));
        if (kit.Fine)
            foreach (double x in new[] { -0.55, 0, 0.55 }) kit.Box(Body, new(x * half, top - 0.055, front - 0.2), 0.09, 0.035, 0.05, Material.LightIndicator);
    }

    /// <summary>The awning of a van with a roof to sleep under. It hangs on the side with the door.</summary>
    public static void VanAwning(CarBuild car)
    {
        var (skin, z) = (car.Skin, car.Skin.Places);
        double front = z.RoofFront - 0.25;
        Awning(new(car), new(-skin.RoofX(front) - 0.02, skin.RoofY(z.RoofRear) - 0.09, 0), front, Math.Max(z.RoofRear + 0.1, front - 2.9), -car.Design.Lift);
    }

    /// <summary>Rolled up in its case, or out on two legs. Only X and Y of `at` count.</summary>
    public static void Awning(BodyKit kit, Vec3 at, double front, double back, double ground = 0)
    {
        string state = kit.Car.Design.Awning;
        if (kit.Detail == 0 || state == "none") return;
        double x = at.X, y = at.Y, length = front - back, z = (front + back) / 2;
        string part = kit.Car.AddNode(new("Awning", Body, new(x, y, z)) { Part = "awning" });
        kit.Box(part, new(x - 0.05, y, z), 0.12, 0.12, length, Material.Plate, chamfer: 0.03);
        foreach (double end in new[] { front, back }) kit.Box(part, new(x - 0.05, y, end), 0.13, 0.13, 0.03, Material.Trim);
        if (state != "out") return;

        double x0 = x - 0.08, y0 = y - 0.01, x1 = x - 2.05, y1 = y - 0.36;
        int stripes = Math.Max(5, (int)Maths.Round(length / 0.3) | 1);
        for (int i = 0; i < stripes; i++)
        {
            double p = back + 0.04 + (length - 0.08) * i / stripes, q = back + 0.04 + (length - 0.08) * (i + 1) / stripes;
            var material = i % 2 == 1 ? Material.Plate : Material.Fabric;
            Vec3[] Sheet(double up) => [new(x0, y0 + up, p), new(x0, y0 + up, q), new(x1, y1 + up, q), new(x1, y1 + up, p)];
            CarBuild.Claim(kit.Car.Mesh.Prism(Sheet(0), Sheet(0.012), material), part);
            if (kit.Fine) kit.Box(part, new(x1, y1 - 0.075, (p + q) / 2), 0.012, 0.15, q - p, material);
        }
        kit.Tube(part, [new(x1, y1, back + 0.02), new(x1, y1, front - 0.02)], 0.025, Material.Rim, 7);
        foreach (double q in new[] { front - 0.06, back + 0.06 })
        {
            kit.Tube(part, [new(x1, y1, q), new(x1, ground, q)], 0.018, Material.Rim, 6);
            kit.Tube(part, [new(x0 - 0.02, y - 0.75, q), new(Maths.Lerp(x0, x1, 0.72), Maths.Lerp(y0, y1, 0.72) - 0.02, q)], 0.014, Material.Rim, 5);
        }
    }

    // ---------------------------------------------------------------- furniture

    /// <summary>A bed on its box. `at` is the floor under its middle.</summary>
    public static void Bed(BodyKit kit, Vec3 at, double width, double length)
    {
        const double height = 0.42;
        bool lengthwise = length > width;
        foreach (int side in Math.Min(width, length) > 1.1 ? CarBuild.BothSides : [0]) // a wide one is for two
            kit.Car.Places.Add(new(Body, at + new Vec3(lengthwise ? side * width * 0.25 : 0, height + 0.14, lengthwise ? 0 : side * length * 0.25), Pose: "lie", Turn: lengthwise ? 0 : Math.PI / 2));
        kit.Box(Body, at + new Vec3(0, height / 2, 0), width, height, length, Material.WoodPale);
        kit.Box(Body, at + new Vec3(0, height + 0.07, 0), width - 0.02, 0.14, length - 0.02, Material.Seat, chamfer: 0.04);
    }

    /// <summary>A bench. `back` is 1 when you lean forward on it, -1 when you lean back, 0 without a back.</summary>
    public static void Bench(BodyKit kit, Vec3 at, double width, double depth, int back = 0)
    {
        int places = Math.Max(1, (int)Maths.Round(width / 0.55));
        for (int i = 0; i < places; i++) kit.Car.Places.Add(new(Body, at + new Vec3((0.5 - (i + 0.5) / places) * width, 0.5, -back * 0.05), Turn: back > 0 ? Math.PI : 0));
        kit.Box(Body, at + new Vec3(0, 0.2, 0), width, 0.4, depth, Material.WoodPale);
        kit.Box(Body, at + new Vec3(0, 0.45, 0), width, 0.1, depth, Material.Seat);
        if (back != 0) kit.Box(Body, at + new Vec3(0, 0.72, back * (depth / 2 - 0.05)), width, 0.46, 0.1, Material.Seat, chamfer: 0.03);
    }

    /// <summary>A kitchen: a cupboard with a stove and a sink.</summary>
    public static void Galley(BodyKit kit, Vec3 at, double length, double width = 0.5, double height = 0.86)
    {
        kit.Box(Body, at + new Vec3(0, height / 2, 0), width, height, length, Material.WoodPale);
        kit.Box(Body, at + new Vec3(0, height + 0.015, 0), width + 0.02, 0.03, length + 0.02, Material.Rim);
        if (!kit.Fine) return;
        foreach (double q in new[] { 0.12, 0.36 })
        {
            double z = at.Z + length * (0.5 - q);
            kit.Tube(Body, [new(at.X, at.Y + height + 0.03, z), new(at.X, at.Y + height + 0.042, z)], 0.085, Material.Trim, 9);
        }
        kit.Box(Body, at + new Vec3(0, height + 0.032, -length * 0.26), width * 0.62, 0.012, length * 0.3, Material.Mechanical);
    }

    public static void Table(BodyKit kit, Vec3 at, double width, double depth)
    {
        kit.Box(Body, at + new Vec3(0, 0.72, 0), width, 0.03, depth, Material.WoodPale);
        kit.Tube(Body, [at, at + new Vec3(0, 0.71, 0)], 0.03, Material.Rim, 6);
    }

    /// <summary>A van's living room: a galley along the left wall, and a bench across the back that becomes a bed.</summary>
    public static void LivingRoom(CarBuild car, double floor, double halfWidth, double seats)
    {
        var kit = new BodyKit(car);
        var z = car.Skin.Places;
        double bench = Math.Max(z.Tail + 0.2 + 0.62, z.RearAxle + 0.1), top = car.Design.BeltRearY - floor - 0.06;
        Bench(kit, new(0, floor, bench), Math.Min(halfWidth * 1.8, car.Skin.FloorHalfWidth * 2 - 0.04), 0.62, -1);
        double front = seats - 0.5, back = bench + 0.42;
        if (front - back > 0.4) Galley(kit, new(halfWidth - 0.24, floor, (front + back) / 2), front - back, 0.42, Math.Min(0.86, top));
    }

    // ---------------------------------------------------------------- on a pickup

    public static void OnBed(CarBuild car)
    {
        var (d, skin) = (car.Design, car.Skin);
        var kit = new BodyKit(car);
        double front = skin.Band[car.Columns.RearPillar].Min(p => p.Z) - 0.06, rail = Math.Max(d.BeltRearY, d.TailY) + 0.02;
        if (d.Camper == "canopy") Canopy(car, kit, front, rail);
        else Cabin(car, kit, front, rail);
    }

    /// <summary>A canopy as high as the cab.</summary>
    private static void Canopy(CarBuild car, BodyKit kit, double front, double rail)
    {
        var d = kit.Car.Design;
        double back = car.Skin.Places.Tail, length = front - back, half = d.Width / 2 - 0.08, top = Math.Max(rail + 0.36, d.Height - 0.05), h = top - rail;
        double[] lean = [0, 0.05, h * 0.42, h * 0.55, h * 0.6];
        _ = new BayBody(kit, new()
        {
            Front = front, Name = "_H", Frame = 0.03, Windows = (1, 2), Paint = (_, _) => Material.Paint,
            Profile = [(half, rail), (half - 0.015, rail + 0.07), (half - 0.1, top - 0.12), (half - 0.2, top - 0.03), (0, top)],
            Bays = [new(0.14), new((length - 0.4) / 2, BayKind.Window), new(0.06), new((length - 0.4) / 2, BayKind.Window), new(0.16)],
            Nose = new() { Cuts = [-1, -0.7, 0.7, 1], Windows = [[1]] },
            Tail = new() { Cuts = [-1, -0.86, 0.86, 1], Windows = [[1]], Bow = 0.02, Rake = r => lean[r] },
        });
        if (!kit.Fine) return;
        foreach (int side in CarBuild.BothSides) kit.Box(Body, new(side * (half - 0.3), top - 0.004, Maths.Lerp(front, back, 0.52)), 0.035, 0.035, length * 0.7, Material.Trim);
        kit.Box(Body, new(0, rail + 0.075, back), 0.16, 0.05, 0.05, Material.Trim);
    }

    /// <summary>A whole camper with the bed over the roof of the cab.</summary>
    private static void Cabin(CarBuild car, BodyKit kit, double front, double rail)
    {
        var (d, skin, z) = (car.Design, car.Skin, car.Skin.Places);
        double half = d.Width / 2 + 0.05, top = Math.Max(d.Height + 0.62, rail + 1.2), y0 = rail + 0.035, stripe = y0 + 0.2, belt = stripe + 0.12, glass = Math.Min(belt + 0.5, top - 0.4);
        double back = z.Tail - 0.06, length = front - back, middle = Maths.Lerp(front, back, 0.5);
        if (kit.Detail > 0) // the part that stands between the wheel boxes
        {
            double floor = d.BeltRearY - d.Bed + 0.02;
            kit.Box(Body, new(0, (floor + y0) / 2 + 0.02, (front + z.Tail + 0.16) / 2 - 0.02), Math.Min(skin.FloorHalfWidth - 0.04, 0.62) * 2, y0 - floor + 0.06, front - z.Tail - 0.24, Material.Paint);
            _ = new BayBody(kit, new()
            {
                Front = front, Name = "_H", Frame = 0.045, Windows = (2, 3), Lined = true, Inside = Material.Lining,
                Paint = (row, _) => row == 1 ? Material.Paint2 : Material.Paint,
                Profile = [(half - 0.02, y0), (half, stripe), (half, belt), (half, glass), (half, top - 0.11), (half - 0.08, top - 0.03), (0, top)],
                Bays = [new(0.18), new(length * 0.5 - 0.2, BayKind.Window), new(length * 0.5 - 0.16 - 0.02, BayKind.Window, BayKind.Wall), new(0.2)],
            });
        }
        else
        {
            Block(kit, Body, [new(front, y0), new(front, top), new(back, top), new(back, y0)], half, Material.Paint);
            foreach (int side in CarBuild.BothSides) kit.Box(Body, new(side * half, (belt + glass) / 2, (front + back) / 2), 0.02, glass - belt, length - 0.4, Material.GlassDark);
        }
        Alcove(kit, half - 0.004, Math.Max(Math.Max(skin.RoofY(front), skin.RoofY(z.RoofFront)), d.Height) + 0.04, top - 0.022, front - 0.03, Math.Min(z.RoofFront + 0.25, front + 1.75));
        if (kit.Detail == 0) return;

        const double doorWidth = 0.6;
        double doorHeight = top - y0 - 0.16, doorMiddle = y0 + 0.03 + doorHeight / 2;
        string door = car.AddNode(new("Door_Camper", Body, new(-doorWidth / 2, y0, back)) { Part = "door", Hinge = new(Vec3.Up, 1.75) });
        kit.Box(Body, new(0, doorMiddle, back - 0.004), doorWidth - 0.06, doorHeight - 0.06, 0.012, Material.Interior);
        kit.Box(door, new(0, doorMiddle, back - 0.024), doorWidth, doorHeight, 0.026, Material.Paint);
        var window = new Vec3(0, y0 + doorHeight * 0.7, back - 0.026);
        kit.Box(door, window, 0.36 + 0.07, 0.34 + 0.07, 0.024, Material.Trim);
        kit.Box(door, window, 0.36, 0.34, 0.034, Material.GlassDark);
        kit.Box(door, new(0, Maths.Lerp(stripe, belt, 0.5), back - 0.026), doorWidth - 0.004, belt - stripe, 0.028, Material.Paint2);
        kit.Box(door, new(doorWidth / 2 - 0.07, y0 + doorHeight * 0.4, back - 0.045), 0.05, 0.09, 0.03, Material.Chrome);
        foreach (int side in CarBuild.BothSides) kit.Box(Body, new(side * (half - 0.14), top - 0.2, back - 0.008), 0.12, 0.06, 0.03, Material.LightTail);

        if (car.Detail.Opens)
        {
            car.Places.Add(new(Body, new(half - 0.42, y0 + 0.35, middle), Pose: "lie"));
            kit.Box(Body, new(half - 0.42, y0 + 0.2, middle), 0.52, 0.3, length - 0.5, Material.Seat);
            Galley(kit, new(-half + 0.36, y0 + 0.04, Maths.Lerp(front, back, 0.32)), length * 0.4, 0.42, 0.32);
        }
        Vent(kit, Body, top - 0.005, Maths.Lerp(front, back, 0.3));
        Vent(kit, Body, top - 0.005, Maths.Lerp(front, back, 0.78));
        foreach (int side in CarBuild.BothSides) // the jacks it stands on without the truck
            foreach (double at in new[] { front - 0.12, back + 0.14 })
            {
                double x = side * (half + 0.03);
                kit.Box(Body, new(x, y0 + 0.12, at), 0.07, 0.3, 0.09, Material.Mechanical);
                kit.Tube(Body, [new(x, y0 + 0.02, at), new(x, y0 - 0.2, at)], 0.025, Material.Rim, 6);
            }
        Awning(kit, new(-half, top - 0.16, 0), front - 0.05, back + 0.1, -d.Lift);
    }
}
