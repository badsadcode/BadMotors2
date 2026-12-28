namespace BadMotors.Core;

/// <summary>The wheels: a turned tyre and a turned rim, with spokes or slots.</summary>
internal static class Wheels
{
    private readonly record struct Wheel(CarBuild Car, string Part, Vec3 Hub, int Side, double Radius, double Width)
    {
        /// <summary>Distance from the hub to the outer face of the tyre.</summary>
        public double Outer => Width / 2;
        public double Rim => Radius * Car.Design.Rim switch { "offroad" => 0.56, "painted" => 0.6, "ringed" => 0.54, _ => CarEra.Get(Car.Design.Era).RimSize };

        /// <summary>A turned shape round the hub, as (distance from the hub outwards, radius).</summary>
        public List<Face> Turn((double X, double Radius)[] profile, Func<int, Material> material, double smooth)
        {
            int side = Side;
            var faces = Car.Mesh.Lathe(Hub, [.. profile.Select(p => (p.X * side, p.Radius))], Car.Detail.Wheel, material, smooth);
            CarBuild.Claim(faces, Part);
            if (side < 0) faces.ForEach(f => f.Flip());
            return faces;
        }

        public void Turn((double X, double Radius)[] profile, Material material, double smooth) => Turn(profile, _ => material, smooth);
    }

    public static void Fit(CarBuild car)
    {
        var (d, skin, x) = (car.Design, car.Skin, car.Columns);
        foreach (var (axle, z, arch) in new[] { ('F', skin.Places.FrontAxle, x.FrontArch), ('R', skin.Places.RearAxle, x.RearArch) })
            foreach (int side in CarBuild.BothSides)
            {
                double face = skin.Band[arch + car.Detail.Arch / 2][0].X; // the body right above the wheel
                var hub = new Vec3(side * (face - d.WheelInset - d.TyreWidth / 2), d.WheelRadius, z);
                bool front = axle == 'F';
                string part = car.AddNode(new($"Wheel_{axle}{CarBuild.Letter(side)}", "Body", hub) { Part = "wheel", Wheel = new(d.WheelRadius, d.TyreWidth, side, front ? 0 : 1, front ? 0.6 : 0) });
                Make(car, part, hub, side);
            }
        if (d.Spare == "tail" && car.Detail.Parts > 0) Spare(car);
    }

    /// <summary>A spare wheel on the tail: an ordinary wheel, made in the middle of the world and then turned to face backwards.</summary>
    private static void Spare(CarBuild car)
    {
        var (d, mesh) = (car.Design, car.Mesh);
        double y = Math.Min(d.TailY - 0.05, Math.Max(d.WheelRadius + d.Clearance, d.TailY - d.WheelRadius * 0.55));
        var at = new Vec3(0, y, car.Skin.Places.Tail - d.TyreWidth / 2 - 0.05);
        string part = car.AddNode(new("Spare", "Trunk", at) { Part = "spare" });
        int firstFace = mesh.Faces.Count, firstPoint = mesh.Points.Count;
        Make(car, part, Vec3.Zero, 1);

        static Vec3 Turned(Vec3 p) => new(p.Z, p.Y, -p.X);
        for (int v = firstPoint; v < mesh.Points.Count; v++) mesh.Points[v] = Turned(mesh.Points[v]) + at;
        foreach (var f in mesh.Faces.Skip(firstFace)) f.Normals = f.Normals?.Select(Turned).ToArray();
        car.Box("Trunk", at + new Vec3(0, 0, 0.1), 0.26, 0.2, d.TyreWidth + 0.02, Material.Trim);
    }

    private static void Make(CarBuild car, string part, Vec3 hub, int side)
    {
        var wheel = new Wheel(car, part, hub, side, car.Design.WheelRadius, car.Design.TyreWidth);
        Tyre(wheel);
        if (car.Design.Rim is "five" or "ten" or "blade" && car.Detail.Parts > 0) Spoked(wheel); else Pressed(wheel);
    }

    private static void Tyre(Wheel wheel)
    {
        double w = wheel.Outer, r = wheel.Rim, R = wheel.Radius;
        int parts = wheel.Car.Detail.Parts;
        (double, double)[] profile = parts > 0
            ? [(w - 0.016, r), (w, Maths.Lerp(r, R, 0.42)), (w - 0.008, R - 0.03), (w - 0.032, R), (-w + 0.032, R), (-w + 0.008, R - 0.03), (-w + 0.016, r)]
            : [(w - 0.01, r), (w - 0.02, R), (-w + 0.02, R), (-w + 0.01, r)];
        wheel.Turn(profile, _ => Material.Rubber, wheel.Car.Design.Rim == "offroad" ? 20 : 42).ForEach(f => f.Flip());
        if (wheel.Car.Design.Tyres != "white" || parts == 0) return;
        (double, double)[] outer = parts > 1 && wheel.Part != "Spare" ? [(w - 0.0005, r + (R - r) * 0.62)] : [];
        wheel.Turn([.. outer, (w + 0.0035, Maths.Lerp(r, R, 0.42)), (w - 0.0135, r + (R - r) * 0.12)], Material.Plate, 60);
    }

    /// <summary>Rims pressed from one plate, with or without a cap.</summary>
    private static void Pressed(Wheel wheel)
    {
        double w = wheel.Outer, r = wheel.Rim;
        string look = wheel.Car.Design.Rim;
        // Materials from the outer ring inwards; the last one is used for all rings that are left.
        Material[] materials = look switch
        {
            "ringed" => [Material.Rim, Material.Rim, Material.Trim],
            "painted" => [Material.Paint, Material.Paint, Material.Paint, Material.Paint, Material.Chrome],
            "hubcap" => [Material.Chrome, Material.Paint2, Material.Trim, Material.Chrome],
            "cover" => [Material.Rim],
            _ => [Material.Rim, Material.Rim, Material.Rim, Material.Rim, Material.Chrome],
        };
        (double, double)[] profile = look switch
        {
            "cover" => [(w - 0.014, r), (w - 0.006, r * 0.94), (w - 0.012, r * 0.55), (w - 0.022, r * 0.3), (w - 0.016, 0)],
            "hubcap" => [(w - 0.012, r), (w - 0.016, r * 0.92), (w - 0.035, r * 0.76), (w - 0.03, r * 0.7), (w - 0.002, r * 0.4), (w + 0.008, 0)],
            "ringed" => [(w - 0.012, r), (w - 0.018, r * 0.9), (w - 0.06, r * 0.82), (w - 0.035, r * 0.5), (w - 0.03, 0)],
            _ => [(w - 0.012, r), (w - 0.018, r * 0.9), (w - 0.055, r * 0.82), (w - 0.03, r * 0.6), (w - 0.034, r * 0.3), (w - 0.012, r * 0.24), (w - 0.008, 0)],
        };
        wheel.Turn(profile, k => materials[Math.Min(k, materials.Length - 1)], 30);
        if (wheel.Car.Detail.Parts < 2 || look == "hubcap") return;
        if (look == "ringed") // a black hub sticking out
        {
            Vec3[] axis = [.. new[] { w - 0.03, w + 0.012, w + 0.03, w + 0.05 }.Select(x => wheel.Hub + new Vec3(x * wheel.Side, 0, 0))];
            CarBuild.Claim(wheel.Car.Mesh.Tube(axis, [r * 0.3, r * 0.27, r * 0.17, r * 0.15], Material.Trim, 10), wheel.Part);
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
