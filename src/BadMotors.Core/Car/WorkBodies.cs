namespace BadMotors.Core;

/// <summary>Working gear for trucks: a tipping tub, a concrete drum and a crane.</summary>
internal static class WorkBodies
{
    private const string Body = "Body";

    /// <summary>A steel tub that tips backwards. Its gate hangs from the upper edge and stays upright while the tub goes up.</summary>
    public static void Tipper(CarBuild car, BedPlace at)
    {
        const double wall = 0.05, up = 0.85;
        const Material paint = Material.Paint2;
        var (w, y, front, back, length, middle) = (at.Width, at.Y, at.Front, at.Back, at.Length, at.Middle);
        bool fine = car.Detail.Parts > 1;
        double foot = y + 0.04, h = Math.Max(0.7, at.Sides * 1.75), lid = Math.Max(foot + h + 0.05, car.Design.Height + 0.14);
        string tub = car.AddNode(new("Dump", Body, new(0, y - 0.04, back + 0.35)) { Hinge = new(Vec3.Right, -up), Part = "dump" });
        string gate = car.AddNode(new("Trunk", tub, new(0, foot + h - 0.03, back + wall / 2)) { Hinge = new(Vec3.Right, up), Part = "trunk" });

        car.Box(tub, new(0, foot, middle), w, 0.08, length, paint);
        foreach (int side in CarBuild.BothSides) car.Box(tub, new(side * 0.4, y - 0.06, middle), 0.1, 0.1, length - 0.1, paint);
        foreach (int side in CarBuild.BothSides)
        {
            car.Box(tub, new(side * (w / 2 - wall / 2), foot + h / 2, middle), wall, h, length, paint);
            car.Box(tub, new(side * (w / 2 - 0.02), foot + h, middle), 0.12, 0.09, length + 0.01, paint);
            if (!fine) continue;
            int ribs = Math.Max(3, (int)Maths.Round(length / 0.62));
            for (int i = 0; i <= ribs; i++) car.Box(tub, new(side * (w / 2 + 0.025), foot + h / 2 - 0.02, Maths.Lerp(front - 0.05, back + 0.05, (double)i / ribs)), 0.06, h - 0.04, 0.09, paint, taper: 0.8);
        }
        // a tall front wall, and a roof over the cab
        car.Box(tub, new(0, (foot + lid) / 2, front - wall / 2), w - wall * 2, lid - foot, wall, paint);
        car.Box(tub, new(0, lid + 0.02, front + 0.34), w * 0.96, 0.05, 0.86, paint);
        if (fine) foreach (double x in new[] { -0.42, -0.14, 0.14, 0.42 }) car.Box(tub, new(x * w, lid + 0.06, front + 0.34), 0.07, 0.05, 0.84, paint);
        foreach (int side in CarBuild.BothSides) car.Box(tub, new(side * w * 0.44, Maths.Lerp(foot + h, lid, 0.5), front - 0.12), 0.06, Math.Max(0.05, lid - foot - h), 0.2, paint);

        car.Box(gate, new(0, foot + h / 2, back + wall / 2), w - wall * 2 - 0.02, h - 0.05, wall, paint);
        if (fine)
        {
            foreach (double x in new[] { -0.3, 0, 0.3 }) car.Box(gate, new(x * w, foot + h / 2, back - 0.02), 0.09, h - 0.1, 0.05, paint);
            car.Box(gate, new(0, foot + h * 0.5, back - 0.022), w - 0.2, 0.09, 0.05, paint);
        }
        car.Tube(Body, [new(0, y - 0.25, front - 0.35), new(0, y, front - 0.35)], 0.12, Material.Mechanical, 8); // the ram
        Cargo.Load(car, car.Design.Cargo, new(w - wall * 2 - 0.01, length - wall * 2 - 0.02, foot + 0.04, middle, h), tub);
    }

    /// <summary>A concrete drum on its stands, with a hopper on top and a chute behind.</summary>
    public static void Mixer(CarBuild car, BedPlace at)
    {
        const double tilt = 0.17;
        var (w, y, front, back) = (at.Width, at.Y, at.Front, at.Back);
        double r = Math.Min(w * 0.47, at.Length * 0.27), zf = front - 0.42, zb = back + 0.62, middle = y + r + 0.1;
        int segments = car.ByDetail(7, 10, 16);
        Vec3 Along(double t) => new(0, middle + (t - 0.45) * (zf - zb) * tilt, Maths.Lerp(zf, zb, t)); // the axis, from the cab to the tail

        car.AddSpace(new(Body, new(0, middle - r, (zf + zb) / 2), r * 2, r * 2, zf - zb) { Kind = "tank", Exact = true, Open = false, Fill = 0.55 });
        double slant = Maths.Hypot(1, tilt);
        string drum = car.AddNode(new("Drum", Body, Along(0.5)) { Spin = new(0, tilt / slant, -1 / slant), Part = "drum" });
        (double T, double Radius)[] profile = [(0, 0.46), (0.04, 0.6), (0.24, 0.95), (0.4, 1), (0.58, 0.95), (0.94, 0.5), (1, 0.44)];
        var shell = car.Mesh.Tube([.. profile.Select(p => Along(p.T))], [.. profile.Select(p => p.Radius * r)], Material.Paint2, segments);
        CarBuild.Claim(shell, drum);
        CarBuild.Paint(shell[(segments * 2)..(segments * 4)], Material.Paint); // a broad band round the belly
        if (car.Detail.Parts > 0) car.Tube(drum, [Along(0.865), Along(0.895)], r * 0.72, Material.Mechanical, segments);
        car.Tube(Body, [Along(-0.03), Along(0.02)], r * 0.3, Material.Mechanical, 8);

        Vec3 rear = Along(0.9), end = Along(1);
        foreach (int side in CarBuild.BothSides) // the stands: a post in front, a frame at the back
        {
            car.Strut(Body, new(side * 0.36, y - 0.1, zf + 0.12), new(side * 0.2, Along(0).Y + 0.05, zf + 0.12), 0.09, 0.09, Material.Trim);
            car.Strut(Body, new(side * 0.5, y - 0.1, rear.Z - 0.05), new(side * r * 0.55, rear.Y - r * 0.52, rear.Z), 0.1, 0.1, Material.Trim);
            car.Strut(Body, new(side * 0.62, y - 0.1, back + 0.12), new(side * 0.42, end.Y + r * 0.55, back + 0.32), 0.07, 0.07, Material.Trim);
            car.Box(Body, new(side * (w / 2 - 0.12), y - 0.05, (front + back) / 2), 0.26, 0.04, at.Length * 0.9, Material.Trim);
        }

        string hopper = car.AddNode(new("Hopper", Body, end) { Part = "hopper" });
        car.Box(hopper, new(0, end.Y + r * 0.62, back + 0.42), 0.86, 0.42, 0.7, Material.Paint2, chamfer: 0.08);
        car.Box(hopper, new(0, end.Y + r * 0.62 + 0.215, back + 0.42), 0.68, 0.01, 0.52, Material.Trim);
        string chute = car.AddNode(new("Chute", Body, new(0, end.Y - 0.1, back + 0.2)) { Hinge = new(Vec3.Up, 0.9), Part = "chute" });
        Vec3 a = new(0, end.Y - 0.12, back + 0.3), b = new(0, y - 0.12, back - 0.5);
        car.Strut(chute, a, b, 0.4, 0.04, Material.Mechanical);
        foreach (int side in CarBuild.BothSides) car.Strut(chute, a + new Vec3(side * 0.2, 0.06, 0), b + new Vec3(side * 0.2, 0.06, 0), 0.03, 0.16, Material.Mechanical);

        if (car.Detail.Parts < 2) return;
        car.Tube(Body, [new(-0.55, y + 0.42, front - 0.18), new(0.55, y + 0.42, front - 0.18)], 0.17, Material.Rim, 12); // water
        for (int i = 0; i < 6; i++) car.Box(Body, new(w * 0.36, y + 0.25 + i * 0.27, back + 0.12 + i * 0.03), 0.34, 0.03, 0.03, Material.Trim); // a ladder
        foreach (double x in new[] { -0.16, 0.16 }) car.Strut(Body, new(w * 0.36 + x, y - 0.05, back + 0.09), new(w * 0.36 + x, y + 1.75, back + 0.27), 0.035, 0.035, Material.Trim);
    }

    /// <summary>A turntable, the driver's box, and a telescopic boom that rests over the cab.</summary>
    public static void Crane(CarBuild car, BedPlace at)
    {
        var d = car.Design;
        var (w, y, front, back, length) = (at.Width, at.Y, at.Front, at.Back, at.Length);
        bool fine = car.Detail.Parts > 1;
        double z = back + length * 0.36, deck = y + 0.2, rest = Math.Max(d.Height + 0.34, deck + 1.1), tip = d.Length / 2 + 0.25;
        car.Box(Body, new(0, y - 0.03, at.Middle), w, 0.12, length, Material.Paint, chamfer: 0.03);
        if (fine) car.Box(Body, new(0, y + 0.034, at.Middle), w - 0.16, 0.012, length - 0.12, Material.Mechanical);
        car.Tube(Body, [new(0, y, z), new(0, deck + 0.02, z)], 0.62, Material.Trim, fine ? 16 : 8);

        var pivot = new Vec3(0, rest - 0.02, z - 0.75);
        string house = car.AddNode(new("Crane", Body, new(0, deck, z)) { Spin = Vec3.Up, Part = "crane" });
        string boom = car.AddNode(new("Boom", house, pivot) { Hinge = new(Vec3.Right, -0.95), Part = "boom" });
        car.Box(house, new(0, deck + 0.1, z - 0.2), 1.5, 0.18, 1.9, Material.Paint2, chamfer: 0.04);
        car.Box(house, new(0, deck + 0.45, z - 1.1), 1.6, 0.62, 0.42, Material.Paint, chamfer: 0.08); // counterweight
        foreach (int side in CarBuild.BothSides)
        {
            Vec3[] Cheek(double x) => [new(side * x, deck + 0.1, z + 0.35), new(side * x, deck + 0.1, z - 0.95), new(side * x, rest + 0.12, z - 0.92), new(side * x, rest + 0.12, z - 0.6)];
            Vec3[] inner = Cheek(0.29), outer = Cheek(0.35);
            CarBuild.Claim(car.Mesh.Solid([inner, .. Mesh.Walls(inner, outer), outer], Material.Paint2), house);
        }

        const double cabX = -0.76, cabHeight = 1.25;
        car.Box(house, new(cabX, deck + 0.19 + cabHeight / 2, z + 0.12), 0.72, cabHeight, 1.15, Material.Paint2, chamfer: 0.05);
        if (car.Detail.Parts > 0)
        {
            car.Box(house, new(cabX, deck + 0.19 + cabHeight * 0.62, z + 0.695), 0.58, cabHeight * 0.56, 0.012, Material.GlassDark);
            foreach (int side in CarBuild.BothSides) car.Box(house, new(cabX + side * 0.36, deck + 0.19 + cabHeight * 0.64, z + 0.16), 0.012, cabHeight * 0.5, 0.8, Material.GlassDark);
        }

        for (int i = car.Detail.Parts > 0 ? 2 : 0; i >= 0; i--) // the lengths of the boom, thinnest first
        {
            double size = 0.44 - i * 0.07, z0 = pivot.Z - 0.15 + i * 0.4, z1 = tip - 0.5 + i * 0.22;
            car.Box(boom, new(0, rest + 0.02, (z0 + z1) / 2), size, size * 1.12, z1 - z0, Material.Paint, chamfer: 0.05);
            if (fine) car.Box(boom, new(0, rest + 0.02, z1 - 0.04), size + 0.03, size * 1.12 + 0.03, 0.09, Material.Trim);
        }
        car.Box(boom, new(0, rest - 0.06, tip + 0.06), 0.2, 0.42, 0.24, Material.Trim, chamfer: 0.04);
        car.Tube(house, [new(0, deck + 0.3, z + 0.5), new(0, rest - 0.2, z + 1.2)], [0.11, 0.08], Material.Mechanical, 8);

        string hook = car.AddNode(new("Hook", boom, new(0, rest - 0.2, tip + 0.1)) { Part = "hook" });
        car.Tube(hook, [new(0, rest - 0.2, tip + 0.1), new(0, rest - 0.42, tip + 0.1)], 0.012, Material.Trim, 4);
        car.Box(hook, new(0, rest - 0.5, tip + 0.1), 0.1, 0.2, 0.2, Material.LightIndicator, chamfer: 0.03);
        car.Tube(hook, [new(0, rest - 0.6, tip + 0.1), new(0, rest - 0.7, tip + 0.1), new(0, rest - 0.77, tip + 0.06), new(0, rest - 0.75, tip - 0.02), new(0, rest - 0.69, tip - 0.03)], 0.024, Material.Trim, 5);

        foreach (double leg in new[] { front - 0.25, back + 0.22 }) // the legs it stands on while it works
            foreach (int side in CarBuild.BothSides)
            {
                double x = side * (w / 2 - 0.06);
                car.Box(Body, new(side * (w / 2 - 0.1), y - 0.18, leg), 0.26, 0.2, 0.26, Material.Paint2);
                car.Tube(Body, [new(x, y - 0.2, leg), new(x, y - 0.62, leg)], 0.06, Material.Mechanical, 8);
                car.Box(Body, new(x, y - 0.65, leg), 0.3, 0.05, 0.3, Material.Trim);
            }
    }
}
