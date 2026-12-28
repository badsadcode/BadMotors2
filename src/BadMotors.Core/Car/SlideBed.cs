namespace BadMotors.Core;

/// <summary>A flatbed tow truck: the deck slides back along a frame and then tips until its tail lies on the road. A whole car can stand on it.</summary>
internal static class SlideBed
{
    private const string Body = "Body", Frame = "Tilt", Deck = "Bed";
    /// <summary>Length of the thin end of the deck.</summary>
    private const double Wedge = 0.5;

    /// <summary>The truck's own frame ends here: behind it the deck comes down.</summary>
    public static double FrameEnd(BedPlace at) => at.Back + 0.4;

    public static LampPlace Build(CarBuild car, BedPlace at)
    {
        var kit = new BodyKit(car);
        var (w, y, front, back) = (at.Width, at.Y, at.Front, at.Back);
        double half = w / 2, slide = Maths.Fixed(at.Length * 0.5, 3);
        var hub = new Side(FrameEnd(at), y - 0.12);
        Side foot = new(hub.Z + Math.Min(0.5, at.Length * 0.08), at.Rail - 0.16), head = new(hub.Z + Math.Min(1.9, at.Length * 0.46), y - 0.13);
        var range = BodyKit.FitRange(foot, head, hub, -TipAngle(hub.Z - back + slide, y - 0.085 - hub.Y, hub.Y), 0);
        double low = range.Min;

        car.AddNode(new(Frame, Body, hub.At(0)) { Part = "tilting frame", Joint = new(Vec3.Right, low, 0), Cycle = [0, 0, 0, low, low, low, 0, 0, 0] });
        car.AddNode(new(Deck, Frame, new(0, y, at.Middle)) { Part = "bed", Joint = new(Vec3.Ahead, -slide, 0, Slides: true), Cycle = [0, 0, -slide, -slide, -slide, -slide, -slide, 0, 0] });
        foreach (int side in CarBuild.BothSides) kit.Box(Frame, new(side * 0.27, y - 0.13, (hub.Z + front - 0.1) / 2), 0.09, 0.1, front - 0.1 - hub.Z, Material.Trim);
        kit.Pin(Frame, hub, 0.44, 0.045);
        if (kit.Detail > 0) kit.Ram("Tilt", Body, foot, Frame, head, hub, range, 0, 0.065);

        MakeDeck(kit, at, half);
        double wedge = back + Wedge, end = front - 0.5;
        car.AddSpace(new(Deck, new(0, y, (wedge + end) / 2), w - 0.1, 2.2, end - wedge) { Kind = "deck" });
        MakeGuard(kit, at, half);

        // the winch, the car, and the rope between them
        double winch = front - 0.32, ropeY = y + 0.15;
        if (kit.Detail > 0)
        {
            kit.Tube(Deck, [new(-0.2, ropeY, winch), new(0.2, ropeY, winch)], 0.075, Material.Mechanical, 10);
            foreach (int side in CarBuild.BothSides) kit.Box(Deck, new(side * 0.23, y + 0.13, winch), 0.05, 0.27, 0.26, Material.Paint, chamfer: 0.02);
            kit.Box(Deck, new(0.34, ropeY, winch), 0.18, 0.17, 0.17, Material.Trim, chamfer: 0.03);
        }
        Vec3? towEye = CarryCar(car, at, winch - 0.22, back + 0.02);
        if (kit.Detail > 0)
        {
            kit.Tube(Deck, [new(0, ropeY + 0.06, winch), towEye ?? new(0, y + 0.03, winch - 0.45)], 0.012, Material.Trim, 4);
            if (towEye is null) // the hook lies on the deck
                kit.Tube(Deck, [new(0, y + 0.03, winch - 0.45), new(0, y + 0.03, winch - 0.56), new(0.05, y + 0.03, winch - 0.6), new(0.08, y + 0.03, winch - 0.54)], 0.016, Material.LightIndicator, 5);
        }
        return new(Body, y - 0.32, FrameEnd(at) - 0.03);
    }

    /// <summary>How far the deck has to tip until its tail is just above the road, found by halving.</summary>
    private static double TipAngle(double overhang, double drop, double hubY)
    {
        const double road = 0.02;
        double low = 0, high = 0.8;
        for (int i = 0; i < 30; i++)
        {
            double a = (low + high) / 2;
            if (hubY + drop * Math.Cos(a) - overhang * Math.Sin(a) > road) low = a; else high = a;
        }
        return low;
    }

    /// <summary>Steel plate with a rim, thin at the tail so that a low car can drive up.</summary>
    private static void MakeDeck(BodyKit kit, BedPlace at, double half)
    {
        var (w, y, front, back) = (at.Width, at.Y, at.Front, at.Back);
        double wedge = back + Wedge, length = front - wedge, middle = (front + wedge) / 2;
        kit.Box(Deck, new(0, y - 0.04, middle), w, 0.08, length, Material.Rim);
        kit.Plate(Deck, [new(wedge, y), new(back, y - 0.055), new(back, y - 0.085), new(wedge, y - 0.08)], -half, half, Material.Rim);
        foreach (int side in CarBuild.BothSides)
        {
            kit.Box(Deck, new(side * (half - 0.02), y - 0.015, middle), 0.07, 0.17, length - 0.01, Material.Paint);
            if (kit.Fine) foreach (double z in BodyKit.Spread(wedge + 0.3, front - 0.4, 3)) kit.Box(Deck, new(side * (half + 0.018), y - 0.03, z), 0.012, 0.05, 0.1, Material.LightIndicator);
        }
        if (kit.Detail == 0) return;
        foreach (double z in BodyKit.Spread(wedge + 0.1, front - 0.7, kit.Fine ? 9 : 5)) kit.Box(Deck, new(0, y + 0.004, z), w - 0.16, 0.012, 0.035, Material.Mechanical); // ribs to grip
        foreach (int side in CarBuild.BothSides) kit.Box(Deck, new(side * half * 0.52, y + 0.006, middle), 0.05, 0.014, length - 0.7, Material.Trim); // slots for the straps
    }

    /// <summary>A guard of bars behind the cab, with two lamps on it.</summary>
    private static void MakeGuard(BodyKit kit, BedPlace at, double half)
    {
        double y = at.Y, top = Math.Min(kit.Car.Design.Height - 0.2, y + 0.95), z = at.Front - 0.05;
        void Bar(Vec3 a, Vec3 b, double radius = 0.03) => kit.Tube(Deck, [a, b], radius, Material.Paint, 6);
        foreach (int side in CarBuild.BothSides)
        {
            double x = side * (half - 0.1);
            Bar(new(x, y, z), new(x, top, z));
            if (kit.Detail > 0) Bar(new(x, top - 0.1, z), new(x, y, z - 0.45));
        }
        Bar(new(-half + 0.07, top, z), new(half - 0.07, top, z), 0.036);
        if (kit.Detail == 0) return;
        foreach (double q in new[] { 0.33, 0.66 }) Bar(new(-half + 0.1, Maths.Lerp(y, top, q), z), new(half - 0.1, Maths.Lerp(y, top, q), z), 0.02);
        if (kit.Fine) foreach (double x in BodyKit.Spread(-half + 0.45, half - 0.45, 3)) Bar(new(x, y, z), new(x, top, z), 0.016);
        foreach (int side in CarBuild.BothSides) kit.Tube(Deck, [new(side * half * 0.55, top + 0.09, z + 0.03), new(side * half * 0.55, top + 0.09, z - 0.05)], [0.05, 0.075], Material.LightHead, 9);
    }

    // ---------------------------------------------------------------- the car on it

    /// <summary>
    /// Stands a whole car on the deck as a single part, one level of detail lighter than the truck. One that's too long gives way to a Maluch, and that to nothing.
    /// Returns where the rope is hooked on.
    /// </summary>
    private static Vec3? CarryCar(CarBuild car, BedPlace at, double nose, double tail)
    {
        if (car.Design.Aboard == "none") return null;
        foreach (string id in new[] { car.Design.Aboard, "maluch" })
        {
            var type = CarType.Get(id);
            if (Convert.ToDouble(type.Bones["length"]) > nose - tail || Convert.ToDouble(type.Bones["width"]) > at.Width - 0.12) continue;
            var other = CarBuilder.Build(new CarRecipe { Type = id, Era = type.Home ?? "90s", Lod = Math.Min(2, 3 - car.Detail.Parts) }.With("doorFit", car.Design.DoorFit));
            double z = nose - other.Max.Z;
            string carried = car.AddNode(new("Carried", Deck, new(0, at.Y, z)) { Part = "car" });
            foreach (var part in other.Parts)
                foreach (var p in part.Primitives) Copy(car, p, part.Node.Pivot + new Vec3(0, at.Y + 0.012 - other.Min.Y, z), carried);
            return new(0, at.Y + other.Design.Clearance + 0.1, nose - 0.02);
        }
        return null;
    }

    private static void Copy(CarBuild car, Primitive p, Vec3 move, string part)
    {
        // `Frame` is paint without a template: the car keeps a colour of its own.
        var material = p.Material switch { Material.Paint => Material.Frame, Material.Paint2 => Material.Plate, var same => same };
        var known = new Dictionary<int, int>();
        static Vec3 At(IReadOnlyList<float> values, int i) => new(values[i * 3], values[i * 3 + 1], values[i * 3 + 2]);
        for (int i = 0; i < p.Indices.Length; i += 3)
        {
            int[] corners = [p.Indices[i], p.Indices[i + 1], p.Indices[i + 2]];
            foreach (int c in corners)
                if (!known.ContainsKey(c)) known[c] = car.Mesh.Loose(At(p.Positions, c) + move);
            if (car.Mesh.Add([.. corners.Select(c => known[c])], material, FaceTag.Plain, [.. corners.Select(c => At(p.Normals, c))]) is { } f) f.Part = part;
        }
    }

    /// <summary>The colour of the car on the deck: the first of its own that stands out from the truck.</summary>
    public static string PaintOfCarried(CarDesign d)
    {
        static double[] Rgb(string colour) => [.. new[] { 1, 3, 5 }.Select(i => (double)Convert.ToInt32(colour.Substring(i, 2), 16))];
        double[] truck = Rgb(d.Paint);
        string[] all = (d.Aboard == "none" ? null : CarType.Get(d.Aboard).Paints) ?? ["#d9a51a", "#24476b"];
        return all.FirstOrDefault(c => Rgb(c).Zip(truck).Sum(p => (p.First - p.Second) * (p.First - p.Second)) > 110 * 110) ?? all[0];
    }
}
