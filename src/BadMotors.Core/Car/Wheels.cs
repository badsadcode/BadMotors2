namespace BadMotors.Core;

/// <summary>The wheels: a turned tyre and a turned rim, with spokes or slots.</summary>
internal static class Wheels
{
    private readonly record struct Wheel(CarBuild Car, string Part, Vec3 Hub, int Side, double Radius, double Width)
    {
        /// <summary>The kind of rim. One that lost its cap is a plain steel one.</summary>
        public string Look => Car.Design.Rim is "hubcap" or "cover" && !IsSpare && Car.Damage.Caps.Contains(Part[6..]) ? "steel" : Car.Design.Rim;
        /// <summary>Distance from the hub to the outer face of the tyre.</summary>
        public double Outer => Width / 2;
        public double Rim => Radius * Look switch { "offroad" => 0.56, "painted" => 0.6, "ringed" => 0.54, _ => CarEra.Get(Car.Design.Era).RimSize };
        public bool IsSpare => Part.StartsWith("Spare");
        /// <summary>A spare that stands in a fender, where its back can't be seen.</summary>
        public bool IsSideMount => Part.StartsWith("Spare_");
        /// <summary>One you can look through.</summary>
        public bool IsWire => Look is "artillery" or "wire";

        /// <summary>Wheels that stand free of the body are seen from all sides, so they're rounder.</summary>
        private int Segments => !Car.Design.RoundWings || Car.Detail.Parts < 2 || Car.Design.Tyres == "mud" ? Car.Detail.Wheel
            : Car.Design.Fender is null ? 22 : IsSpare ? 14 : 18;

        /// <summary>A turned shape round the hub, as (distance from the hub outwards, radius).</summary>
        public List<Face> Turn((double X, double Radius)[] profile, Func<int, Material> material, double smooth)
        {
            int side = Side;
            var faces = Car.Mesh.Lathe(Hub, [.. profile.Select(p => (p.X * side, p.Radius))], Segments, material, smooth);
            CarBuild.Claim(faces, Part);
            if (side < 0) faces.ForEach(f => f.Flip());
            return faces;
        }

        public void Turn((double X, double Radius)[] profile, Material material, double smooth) => Turn(profile, _ => material, smooth);

        /// <summary>A place on the wheel: `x` metres outwards from the hub, at an angle and a distance from the axle.</summary>
        public Vec3 At(double x, double angle, double radius) => Hub + new Vec3(Side * x, Math.Cos(angle) * radius, Math.Sin(angle) * radius);
    }

    public static void Fit(CarBuild car)
    {
        var (d, skin, x, places) = (car.Design, car.Skin, car.Columns, car.Skin.Places);
        var axles = new List<(char Axle, double Z)> { ('F', places.FrontAxle), ('R', places.RearAxle) }; // R is always the last one on the road
        if (d.Axles > 1) axles.Add(('M', MiddleAxle(car)));
        var stand = new List<(char, WheelPlace)>();
        foreach (var (axle, z) in axles)
        {
            bool front = axle == 'F';
            double face = skin.Band[(front ? x.FrontArch : x.RearArch) + car.Detail.Arch / 2][0].X; // the body right above the wheel
            double outer = d.RoundWings ? Vintage.Track(car)
                : d.IsTruck && !front ? d.LoadW is { } bed ? bed / 2 - 0.08 : face - 0.05
                : face - d.WheelInset;
            var place = Suspension.Place(car, new(outer - d.TyreWidth / 2, d.WheelRadius, z, d.WheelRadius, d.TyreWidth));
            foreach (int side in CarBuild.BothSides)
            {
                var hub = new Vec3(side * place.X, place.Y, z);
                string part = car.AddNode(new($"Wheel_{axle}{CarBuild.Letter(side)}", "Body", hub) { Part = "wheel", Wheel = new(place.Radius, place.Width, side, front ? 0 : 1, front ? 0.6 : 0) });
                Make(car, part, hub, side, place.Radius, place.Width);
            }
            stand.Add((axle, place));
        }
        Suspension.Axles(car, stand);
    }

    /// <summary>Where the second axle at the back stands, in front of the last one.</summary>
    public static double MiddleAxle(CarBuild car) => car.Skin.Places.RearAxle + car.Design.WheelRadius * 2 + 0.14;

    /// <summary>A spare wheel on the tail: an ordinary wheel, made in the middle of the world and then turned to face backwards.</summary>
    public static void TailSpare(CarBuild car)
    {
        var (d, mesh) = (car.Design, car.Mesh);
        double y = Math.Min(d.TailY - 0.05, Math.Max(d.WheelRadius + d.Clearance, d.TailY - d.WheelRadius * 0.55));
        var at = new Vec3(d.SpareX, y, car.Skin.Places.Tail - d.TyreWidth / 2 - 0.05);
        string part = car.AddNode(new("Spare", "Trunk", at) { Part = "spare" });
        MakeTurned(car, part, at);
        car.Box("Trunk", at + new Vec3(0, 0, 0.1), 0.26, 0.2, d.TyreWidth + 0.02, Material.Trim);
    }

    /// <summary>A wheel that looks backwards, or forwards with way = -1. `thin` squeezes it along the car.</summary>
    public static void MakeTurned(CarBuild car, string part, Vec3 at, int way = 1, double thin = 1)
    {
        var mesh = car.Mesh;
        int firstFace = mesh.Faces.Count, firstPoint = mesh.Points.Count;
        Make(car, part, Vec3.Zero, 1);
        Vec3 Turned(Vec3 p) => new(p.Z * way, p.Y, -p.X * way);
        for (int v = firstPoint; v < mesh.Points.Count; v++)
        {
            var p = Turned(mesh.Points[v]);
            mesh.Points[v] = new(p.X + at.X, p.Y + at.Y, p.Z * thin + at.Z);
        }
        foreach (var f in mesh.Faces.Skip(firstFace)) f.Normals = f.Normals?.Select(Turned).ToArray();
    }

    public static void Make(CarBuild car, string part, Vec3 hub, int side) => Make(car, part, hub, side, car.Design.WheelRadius, car.Design.TyreWidth);

    private static void Make(CarBuild car, string part, Vec3 hub, int side, double radius, double width)
    {
        var d = car.Design;
        bool near = car.Detail.Parts > 0, blocks = d.Tyres is "tractor" or "mud" && near, spare = part.StartsWith("Spare");
        if (d.Load == "fifth" && d.Rim == "steel" && !spare) LorryWheel.Draw(car, part, hub, side, radius, width, d.Twin && !part.StartsWith("Wheel_F"), d.Trailer != "none");
        else
        {
            var wheel = new Wheel(car, part, hub, side, blocks ? radius * 0.92 : radius, width); // the lugs make up the rest of the radius
            Tyre(wheel);
            if (wheel.IsWire && near) LookThrough(wheel);
            else if (d.Rim is "five" or "ten" or "blade" && near) Spoked(wheel);
            else Pressed(wheel);
        }
        if (spare) return;
        if (blocks && d.Tyres == "tractor") Treads.Lugs(car, part, hub, radius, width);
        if (blocks && d.Tyres == "mud") Treads.Blocks(car, part, hub, radius, width);
        if (near && d.Spikes != "none")
            car.Tube(part, [.. new[] { 0, 0.07, 0.26 }.Select(o => hub + new Vec3(side * (width / 2 - 0.04), 0, 0) + new Vec3(side * o, 0, 0))], [0.05, 0.04, 0.003], Material.Scrap, car.Detail.Parts > 1 ? 7 : 4);
    }

    private static void Tyre(Wheel wheel)
    {
        double w = wheel.Outer, r = wheel.Rim, R = wheel.Radius, half = Maths.Lerp(r, R, 0.42);
        var d = wheel.Car.Design;
        int parts = wheel.Car.Detail.Parts;
        (double, double)[] inside = [(-w + 0.016, r)];
        (double, double)[] profile = parts == 0 ? [(w - 0.01, r), (w - 0.02, R), (-w + 0.02, R), (-w + 0.01, r)]
            : d.Fender is not null ? [(w - 0.016, r), (w, half), (w - 0.008, R - 0.03), (w - 0.03, R), (-w + 0.03, R), .. wheel.IsSideMount ? [] : inside]
            : d.Tyres == "mud" ? [(w - 0.016, r), (w, half), (w - 0.02, R), (-w + 0.02, R), .. wheel.IsSpare ? [] : inside]
            : [(w - 0.016, r), (w, half), (w - 0.008, R - 0.03), (w - 0.032, R), (-w + 0.032, R), (-w + 0.008, R - 0.03), .. inside];
        wheel.Turn(profile, _ => Material.Rubber, d.Rim == "offroad" ? 20 : 42).ForEach(f => f.Flip());
        if (d.Twin && wheel.Part.StartsWith("Wheel_") && !wheel.Part.StartsWith("Wheel_F")) // a second tyre behind it
        {
            double x = -wheel.Width - 0.03, middle = Maths.Lerp(r, R, 0.5);
            (double, double)[] second = parts > 0
                ? [(w - 0.016 + x, r), (w + x, middle), (w - 0.03 + x, R), (-w + 0.03 + x, R), (-w + x, middle), (-w + 0.016 + x, r)]
                : [(w + x, r), (w - 0.02 + x, R), (-w + 0.02 + x, R), (-w + x, r)];
            wheel.Turn(second, _ => Material.Rubber, 40).ForEach(f => f.Flip());
        }
        if (d.Tyres != "white" || parts == 0) return;
        (double, double)[] outer = parts > 1 && !wheel.IsSpare ? [(w - 0.0005, r + (R - r) * 0.62)] : [];
        wheel.Turn([.. outer, (w + 0.0035, half), (w - 0.0135, r + (R - r) * 0.12)], Material.Plate, 60);
    }

    /// <summary>Rims pressed from one plate, with or without a cap. From far away the others look like that too.</summary>
    private static void Pressed(Wheel wheel)
    {
        double w = wheel.Outer, r = wheel.Rim;
        var d = wheel.Car.Design;
        string look = wheel.Look;
        Material? plain = look switch // one flat disc will do
        {
            "artillery" => Material.Wood,
            "wire" => Material.Frame,
            "painted" when d.Fender is not null && wheel.Car.Detail.Parts == 0 => Material.Paint,
            _ => null,
        };
        // Materials from the outer ring inwards; the last one is used for all rings that are left.
        Material[] materials = plain is { } only ? [only] : look switch
        {
            "ringed" => [Material.Rim, Material.Rim, Material.Trim],
            "painted" when d.Field => [Material.Paint, Material.Paint, Material.Trim],
            "painted" => [Material.Paint, Material.Paint, Material.Paint, Material.Paint, Material.Chrome],
            "hubcap" => [Material.Chrome, Material.Paint2, Material.Trim, Material.Chrome],
            "cover" => [Material.Rim],
            _ => [Material.Rim, Material.Rim, Material.Rim, Material.Rim, Material.Chrome],
        };
        (double, double)[] profile = plain is not null ? [(w - 0.012, r), (w - 0.03, r * 0.85), (w - 0.012, 0)] : look switch
        {
            "cover" => [(w - 0.014, r), (w - 0.006, r * 0.94), (w - 0.012, r * 0.55), (w - 0.022, r * 0.3), (w - 0.016, 0)],
            "hubcap" => [(w - 0.012, r), (w - 0.016, r * 0.92), (w - 0.035, r * 0.76), (w - 0.03, r * 0.7), (w - 0.002, r * 0.4), (w + 0.008, 0)],
            "ringed" => [(w - 0.012, r), (w - 0.018, r * 0.9), (w - 0.06, r * 0.82), (w - 0.035, r * 0.5), (w - 0.03, 0)],
            _ when d.Field => [(w - 0.012, r), (w - 0.046, r * 0.84), (w - 0.034, r * 0.3), (w - 0.012, r * 0.24), (w - 0.008, 0)],
            _ => [(w - 0.012, r), (w - 0.018, r * 0.9), (w - 0.055, r * 0.82), (w - 0.03, r * 0.6), (w - 0.034, r * 0.3), (w - 0.012, r * 0.24), (w - 0.008, 0)],
        };
        wheel.Turn(profile, k => materials[Math.Min(k, materials.Length - 1)], 30);
        if (wheel.Car.Detail.Parts < 2 || look == "hubcap") return;
        if (look == "ringed") // a black hub sticking out
        {
            wheel.Car.Tube(wheel.Part, [.. new[] { w - 0.03, w + 0.012, w + 0.03, w + 0.05 }.Select(x => wheel.Hub + new Vec3(x * wheel.Side, 0, 0))], [r * 0.3, r * 0.27, r * 0.17, r * 0.15], Material.Trim, 10);
            return;
        }
        bool cover = look == "cover";
        int slots = cover ? 8 : 10;
        for (int i = 0; i < slots; i++)
        {
            double angle = (i + 0.5) / slots * Math.PI * 2;
            if (cover) Slot(wheel, angle, r * 0.76, 0.034, 0.075, w - 0.0065); else Slot(wheel, angle, r * 0.71, 0.028, 0.032, w - 0.041);
        }
    }

    /// <summary>Wheels you can look through: hub, drum, rim and either wooden spokes or crossed wires.</summary>
    private static void LookThrough(Wheel wheel)
    {
        var car = wheel.Car;
        double w = wheel.Outer, r = wheel.Rim;
        bool wood = wheel.Look == "artillery", spare = wheel.IsSpare, close = car.Detail.Parts > 1, fine = close && !spare;
        Vec3[] OnAxle(params double[] xs) => [.. xs.Select(x => wheel.Hub + new Vec3(wheel.Side * x, 0, 0))];
        (double, double)[] inside = wheel.IsSideMount ? [] : [(-w + 0.012, r * 0.93)];
        wheel.Turn([(w - 0.012, r), (w - 0.02, r * 0.91), .. inside], wood ? Material.Trim : Material.Frame, 40);
        wheel.Turn([(-w * 0.3, r * 0.5), (-w * 0.3, 0)], Material.Trim, 0);
        if (fine) car.Tube(wheel.Part, OnAxle(-w * 1.05, -w * 0.3), r * 0.5, Material.Trim, 9); // brake drum
        car.Tube(wheel.Part, fine ? OnAxle(-w * 0.3, w * 0.7, w * 0.95) : OnAxle(-w * 0.3, w * 0.9), fine ? [r * 0.21, r * 0.18, r * 0.1] : [r * 0.21, r * 0.14], wood ? Material.Trim : Material.Chrome, fine ? 8 : 5);

        int count = wood ? close ? 12 : 8 : fine ? 20 : close ? 12 : spare ? 6 : 10;
        for (int i = 0; i < count; i++)
        {
            double a = (double)i / count * Math.PI * 2, b = wood ? a : a + (i % 2 == 1 ? 1 : -1) * Math.Min(0.3, 1.8 / count);
            Vec3 inner = wheel.At(wood ? 0 : i % 4 < 2 ? w * 0.4 : -w * 0.2, a, r * 0.15), outer = wheel.At(wood ? 0 : w * 0.1, b, r * 0.93);
            if (!wood)
            {
                car.Tube(wheel.Part, [inner, outer], 0.0065, Material.Frame, 3, caps: false);
                continue;
            }
            Vec3 across = Vec3.Cross(Vec3.Right, (outer - inner).Unit());
            Vec3[] Section(Vec3 at, double share) => [.. new[] { (1, 1), (-1, 1), (-1, -1), (1, -1) }.Select(c => at + (across * (c.Item1 * share * r) + new Vec3(c.Item2 * 0.017, 0, 0)))];
            CarBuild.Claim(car.Mesh.Solid([.. Mesh.Walls(Section(inner, 0.042), Section(outer, 0.056))], Material.Wood), wheel.Part);
        }
    }

    /// <summary>A dark patch that passes for a hole.</summary>
    private static void Slot(Wheel wheel, double angle, double radius, double half, double width, double x)
    {
        double sin = Math.Sin(angle), cos = Math.Cos(angle);
        int At(double along, double outwards) => wheel.Car.Mesh.Loose(wheel.Hub + new Vec3(
            wheel.Side * (x + 0.002), cos * (radius + outwards) - sin * along, sin * (radius + outwards) + cos * along));
        int[] corners = [At(-width * 0.42, -half), At(width * 0.42, -half), At(width * 0.58, half), At(-width * 0.58, half)];
        if (wheel.Car.Mesh.Add(corners, Material.Trim, FaceTag.Plain) is not { } f) return;
        if (wheel.Car.Mesh.AreaNormal(f).X * wheel.Side < 0) f.Flip();
        f.Part = wheel.Part;
    }

    /// <summary>Cast rims: a deep dark dish with spokes standing in it.</summary>
    private static void Spoked(Wheel wheel)
    {
        double w = wheel.Outer, r = wheel.Rim, depth = w * 0.75;
        string look = wheel.Car.Design.Rim;
        wheel.Turn([(w - 0.012, r), (w - 0.016, r * 0.93), (w - depth, r * 0.88), (w - depth - 0.01, 0)], k => k < 1 ? Material.Rim : Material.Trim, 30);
        wheel.Turn([(w - depth + 0.012, r * 0.7), (w - depth + 0.012, r * 0.2)], Material.Mechanical, 0); // brake disc
        wheel.Turn([(w - 0.05, r * 0.25), (w - 0.022, r * 0.22), (w - 0.018, 0)], Material.Rim, 30); // hub

        var (count, share) = look switch { "five" => (5, 0.2), "ten" => (10, 0.075), _ => (5, 0.14) };
        double width = share * r;
        double[] twists = look == "blade" ? [-0.2, 0.2] : [0];
        for (int i = 0; i < count; i++)
            foreach (double twist in twists)
            {
                double angle = (double)i / count * Math.PI * 2;
                Vec3 At(double radius, int edge, double x, double half)
                {
                    double a = angle + twist * Maths.Clamp((radius - r * 0.15) / r, 0, 1), sin = Math.Sin(a), cos = Math.Cos(a);
                    return wheel.Hub + new Vec3(wheel.Side * x, cos * radius - sin * edge * half, sin * radius + cos * edge * half);
                }
                Vec3[] Outline(double x, double k) =>
                [
                    At(r * 0.14, -1, x, width * 0.5 * k), At(r * 0.14, 1, x, width * 0.5 * k),
                    At(r * 0.945, 1, x + 0.008, width * 0.42 * k), At(r * 0.945, -1, x + 0.008, width * 0.42 * k),
                ];
                Vec3[] a = Outline(w - 0.026, 1), b = Outline(w - 0.055, 1.15);
                CarBuild.Claim(wheel.Car.Mesh.Solid([a, b, [a[0], a[3], b[3], b[0]], [a[1], a[2], b[2], b[1]]], Material.Rim), wheel.Part); // the short ends are never seen
            }
    }
}
