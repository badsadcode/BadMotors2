namespace BadMotors.Core;

/// <summary>Things that are pushed, pulled or hitched up. Handles or shafts are at the front; a wheelbarrow is pushed from behind.</summary>
internal static class Carts
{
    private const string Body = "Body";

    public static Drawn Weighs(double mass) => new(new("road", mass) { ListsJoints = false });

    // ---------------------------------------------------------------- wheels and floors

    private static string AddWheel(BodyKit kit, string name, string parent, Vec3 hub, double radius, double width) =>
        kit.AddNode(new(name, parent, hub) { Part = "wheel", Wheel = new(radius, width, hub.X >= 0 ? 1 : -1, hub.Z > 0 ? 0 : 1, 0) });

    /// <summary>Rubber on a steel disc.</summary>
    public static void TyreWheel(BodyKit kit, string name, Vec3 hub, double radius, double width, string parent = Body)
    {
        string part = AddWheel(kit, name, parent, hub, radius, width);
        int segments = (int)Maths.Round(16 + radius * 10);
        Vec3 At(double x) => hub with { X = hub.X + x };
        kit.Tube(part, [At(-width / 2), At(-width * 0.36), At(width * 0.36), At(width / 2)], [radius * 0.86, radius, radius, radius * 0.86], Material.Rubber, segments);
        foreach (int side in Workshop.BothSides)
        {
            kit.Tube(part, [At(side * (width / 2 - 0.004)), At(side * (width / 2 + 0.004))], radius * 0.6, Material.Rim, segments);
            if (kit.Detail > 0) kit.Tube(part, [At(side * width * 0.4), At(side * (width / 2 + 0.02))], radius * 0.2, Material.Mechanical, 8);
        }
    }

    /// <summary>Wooden spokes in an iron tyre. The rim is two hoops, so you look through between the spokes.</summary>
    private static void SpokedWheel(BodyKit kit, string name, Vec3 hub, double radius, double width, string parent = Body)
    {
        string part = AddWheel(kit, name, parent, hub, radius, width);
        int segments = (int)Maths.Round(16 + radius * 10);
        Vec3 At(double x) => hub with { X = hub.X + x };
        Hoop(kit, part, hub, radius * 0.955, radius, width / 2, Material.Mechanical, segments);
        Hoop(kit, part, hub, radius * 0.84, radius * 0.956, width * 0.46, Material.Paint, segments);
        kit.Tube(part, [At(-width * 1.1), At(-width * 0.5), At(width * 0.5), At(width * 1.1)], [radius * 0.11, radius * 0.17, radius * 0.17, radius * 0.11], Material.Paint, 10);
        kit.Tube(part, [At(-width * 1.25), At(width * 1.25)], radius * 0.06, Material.Mechanical, 6);
        int spokes = radius > 0.5 ? 12 : 10;
        for (int i = 0; i < spokes; i++)
        {
            double a = (i + 0.5) / spokes * Math.PI * 2;
            Vec3 Along(double r) => hub + new Vec3(0, Math.Cos(a) * r, Math.Sin(a) * r);
            kit.Strut(part, Along(radius * 0.13), Along(radius * 0.86), width * 0.5, radius * 0.075, Material.Paint, Vec3.Right);
        }
    }

    /// <summary>A flat ring round the hub, square in section.</summary>
    private static void Hoop(BodyKit kit, string part, Vec3 hub, double inner, double outer, double half, Material material, int segments)
    {
        int n = kit.Detail switch { 0 => 9, 1 => 14, _ => segments };
        int[] Ring(double r, double x) => [.. Enumerable.Range(0, n).Select(i =>
        {
            double a = (double)i / n * Math.PI * 2;
            return kit.Car.Mesh.Loose(hub + new Vec3(x, Math.Cos(a) * r, Math.Sin(a) * r));
        })];
        int[][] rings = [Ring(outer, -half), Ring(outer, half), Ring(inner, half), Ring(inner, -half)];
        var made = new List<Face>();
        for (int j = 0; j < 4; j++)
            for (int i = 0; i < n; i++)
            {
                int next = (i + 1) % n;
                int[] a = rings[j], b = rings[(j + 1) % 4];
                double angle = (i + 0.5) / n * Math.PI * 2;
                var away = new Vec3(0, Math.Cos(angle), Math.Sin(angle));
                if (kit.Car.AddFacing([a[i], a[next], b[next], b[i]], material, j switch { 0 => away, 1 => Vec3.Right, 2 => -away, _ => -Vec3.Right }) is { } f) made.Add(f);
            }
        kit.Car.Mesh.Shade(made, 40);
        kit.Claim(made, part);
    }

    private static void PlankFloor(BodyKit kit, double width, double y, double back, double front, double thick = 0.035)
    {
        int n = kit.Fine ? Math.Max(4, (int)Maths.Round(width / 0.16)) : 1;
        double gap = n > 1 ? 0.005 : 0;
        for (int i = 0; i < n; i++) kit.Slab(Body, (-width / 2 + width / n * i + gap, -width / 2 + width / n * (i + 1) - gap), (y - thick, y), (back, front), Material.Wood);
    }

    /// <summary>Sides, front and a tailgate of boards on a plank floor.</summary>
    private static void BoardedSides(BodyKit kit, double width, double y, double height, double back, double front, int boards, double thick, double gap, string gate)
    {
        double middle = (back + front) / 2;
        for (int i = 0; i < boards; i++)
        {
            double at = y + height / boards * (i + 0.5), high = height / boards - gap;
            foreach (int side in Workshop.BothSides) kit.Box(Body, new(side * (width / 2 - thick / 2), at, middle), thick, high, front - back, Material.Paint);
            kit.Box(Body, new(0, at, front - thick / 2), width - thick * 2 - 0.002, high, thick, Material.Paint);
            kit.Box(gate, new(0, at, back + thick / 2), width - thick * 2 - 0.008, high, thick, Material.Paint);
        }
    }

    // ---------------------------------------------------------------- wheelbarrow

    public static Drawn Wheelbarrow(BodyKit kit)
    {
        var d = kit.Car.Design;
        double radius = d.WheelRadius, length = d.Length, w = d.Width, height = d.Height, wheel = length / 2 - radius, y = radius + 0.1;
        string tub = kit.AddNode(new("Tub", Body, new(0, y, 0)) { Part = "tub" });
        TyreWheel(kit, "Wheel_F", new(0, radius, wheel), radius, 0.085);
        foreach (int side in Workshop.BothSides)
        {
            kit.Tube(Body, [new(side * 0.075, radius, wheel), new(side * 0.09, radius + 0.06, wheel - 0.16), new(side * w * 0.36, y + 0.02, 0.05), new(side * w * 0.42, y + 0.08, -length * 0.28), new(side * w * 0.42, y + 0.17, -length / 2)], 0.017, Material.Trim, 7);
            kit.Tube(Body, [new(side * w * 0.42, y + 0.145, -length / 2 + 0.13), new(side * w * 0.42, y + 0.172, -length / 2 - 0.005)], 0.022, Material.Rubber, 8); // the grips
            kit.Tube(Body, [new(side * w * 0.39, y + 0.05, -0.1), new(side * w * 0.36, 0.015, -0.2), new(side * w * 0.36, 0.015, -0.33), new(side * w * 0.41, y + 0.08, -0.36)], 0.015, Material.Trim, 6); // the feet
        }
        kit.Tube(Body, [new(-0.1, radius, wheel), new(0.1, radius, wheel)], 0.014, Material.Mechanical, 6);
        SheetTub(kit, tub, w, y, height);
        Cargo.Load(kit.Car, d.Cargo, new(w * 0.74, 0.52, y + 0.05, 0.03, height - y - 0.02), tub);
        return Weighs(14);
    }

    /// <summary>A tub of sheet metal: an outer and an inner skin that share one rim.</summary>
    private static void SheetTub(BodyKit kit, string tub, double w, double y, double height)
    {
        var mesh = kit.Car.Mesh;
        int[] Skin(double gap, int way)
        {
            (double X, double Y, double Back, double Front)[] levels = [(w * 0.27 - gap, y + 0.035 + gap, -0.17, 0.14), (w * 0.43 - gap, Maths.Lerp(y, height, 0.55), -0.27, 0.31), (w * 0.5 - gap, height, -0.31, 0.43)];
            int[] Loop((double X, double Y, double Back, double Front) l)
            {
                const double cut = 0.07;
                double back = l.Back + gap, front = l.Front - gap;
                (double X, double Z)[] corners = [(l.X - cut, front), (-l.X + cut, front), (-l.X, front - cut), (-l.X, back + cut), (-l.X + cut, back), (l.X - cut, back), (l.X, back + cut), (l.X, front - cut)];
                return [.. corners.Select(c => mesh.Loose(new(c.X, l.Y, c.Z)))];
            }
            int[][] loops = [.. levels.Select(Loop)];
            var made = new List<Face>();
            void Put(int[] corners, Vec3 outwards) { if (kit.Car.AddFacing(corners, Material.Paint, outwards * way) is { } f) made.Add(f); }
            for (int i = 0; i < 2; i++)
                for (int j = 0; j < 8; j++)
                {
                    int next = (j + 1) % 8;
                    int[] corners = [loops[i][j], loops[i][next], loops[i + 1][next], loops[i + 1][j]];
                    Put(corners, new(corners.Sum(v => mesh.Points[v].X / 4), -0.1, corners.Sum(v => mesh.Points[v].Z / 4) - 0.03));
                }
            Put(loops[0], -Vec3.Up);
            mesh.Shade(made, 50);
            kit.Claim(made, tub);
            return loops[2];
        }

        int[] outer = Skin(0, 1), inner = Skin(0.008, -1);
        for (int j = 0; j < 8; j++)
        {
            int next = (j + 1) % 8;
            if (kit.Car.AddFacing([outer[j], outer[next], inner[next], inner[j]], Material.Paint, Vec3.Up) is { } f) kit.Claim([f], tub);
        }
        kit.Tube(tub, [.. outer.Append(outer[0]).Select(v => mesh.Points[v])], 0.011, Material.Paint, 6, caps: false);
    }

    // ---------------------------------------------------------------- carts

    public static Drawn HandCart(BodyKit kit)
    {
        var d = kit.Car.Design;
        double radius = d.WheelRadius, w = d.Width - 0.3, y = radius + 0.17, back = -d.Length / 2, front = d.Length / 2 - 0.85, middle = (back + front) / 2, axle = middle - 0.05, tip = d.Length / 2;
        foreach (int side in Workshop.BothSides)
        {
            SpokedWheel(kit, $"Wheel_{Workshop.Letter(side)}", new(side * (d.Width / 2 - 0.045), radius, axle), radius, 0.055);
            kit.Box(Body, new(side * (w / 2 - 0.05), y - 0.06, (back + tip) / 2), 0.06, 0.08, d.Length, Material.Paint);
            kit.Box(Body, new(side * (w / 2 - 0.12), (y - 0.1 + radius) / 2 + 0.02, axle), 0.09, y - radius, 0.12, Material.Mechanical);
        }
        kit.Tube(Body, [new(-d.Width / 2 + 0.05, radius, axle), new(d.Width / 2 - 0.05, radius, axle)], 0.025, Material.Mechanical, 8);
        kit.Tube(Body, [new(-w / 2, y - 0.05, tip - 0.03), new(w / 2, y - 0.05, tip - 0.03)], 0.022, Material.Wood, 8);
        PlankFloor(kit, w, y, back, front);

        double high = d.Height - y;
        string gate = kit.AddNode(new("Tailgate", Body, new(0, y, back + 0.015)) { Hinge = new(Vec3.Right, -1.6), Part = "trunk" });
        BoardedSides(kit, w, y, high, back, front, kit.Fine ? 2 : 1, 0.026, 0.012, gate);
        if (kit.Detail > 0)
        {
            foreach (int side in Workshop.BothSides)
                foreach (double t in new[] { 0.04, 0.5, 0.96 }) kit.Box(Body, new(side * (w / 2 + 0.01), y + high / 2 - 0.02, Maths.Lerp(back, front, t)), 0.022, high + 0.05, 0.05, Material.Mechanical);
            kit.Strut(Body, new(w * 0.3, y - 0.05, front + 0.1), new(w * 0.3, 0.02, front + 0.22), 0.04, 0.04, Material.Wood);
        }
        bool piled = d.Cargo is "crates" or "barrels" or "logs" or "hay";
        Cargo.Load(kit.Car, d.Cargo, new(w - 0.07, front - back - 0.07, y + 0.002, middle, high * (piled ? 0.01 : 1)), Body);
        return Weighs(55);
    }

    public static Drawn HorseCart(BodyKit kit)
    {
        var d = kit.Car.Design;
        double radius = d.WheelRadius, w = d.Width - 0.42, height = d.Height, y = radius + 0.22, back = -d.Length / 2, front = back + d.Length * 0.52, middle = (back + front) / 2, tip = d.Length / 2;
        foreach (int side in Workshop.BothSides)
        {
            SpokedWheel(kit, $"Wheel_{Workshop.Letter(side)}", new(side * (d.Width / 2 - 0.08), radius, middle), radius, 0.075);
            string shaft = kit.AddNode(new($"Shaft_{Workshop.Letter(side)}", Body, new(side * w * 0.36, y - 0.08, front)) { Part = "shaft" });
            kit.Tube(shaft, [new(side * w * 0.36, y - 0.08, back + 0.3), new(side * w * 0.37, y - 0.07, front), new(side * w * 0.34, y + 0.12, tip * 0.62), new(side * w * 0.31, y + 0.16, tip)], [0.045, 0.045, 0.036, 0.026], Material.Wood, 8);
            if (kit.Detail > 0)
                foreach (int end in new[] { -1, 1 }) kit.Strut(Body, new(side * w * 0.36, y - 0.14, middle), new(side * w * 0.36, y - 0.09, middle + end * 0.42), 0.06, 0.025, Material.Mechanical); // leaf springs
        }
        kit.Box(Body, new(0, radius, middle), w + 0.1, 0.09, 0.09, Material.Wood);
        foreach (int side in Workshop.BothSides) kit.Box(Body, new(side * w * 0.36, (radius + y) / 2 - 0.05, middle), 0.08, y - radius - 0.05, 0.1, Material.Mechanical);
        PlankFloor(kit, w, y, back, front, 0.04);

        double high = height - y;
        string gate = kit.AddNode(new("Tailgate", Body, new(0, y, back + 0.02)) { Hinge = new(Vec3.Right, -1.9), Part = "trunk" });
        BoardedSides(kit, w, y, high, back, front, kit.Fine ? 3 : 1, 0.032, 0.014, gate);
        if (kit.Detail > 0)
            foreach (int side in Workshop.BothSides)
            {
                foreach (double t in new[] { 0.03, 0.35, 0.66, 0.97 }) kit.Box(Body, new(side * (w / 2 + 0.014), y + high / 2, Maths.Lerp(back, front, t)), 0.03, high + 0.06, 0.055, Material.Wood);
                kit.Box(Body, new(side * (w / 2 + 0.05), height + 0.02, middle), 0.14, 0.03, front - back, Material.Wood);
            }
        string bench = kit.AddNode(new("Bench", Body, new(0, height, front - 0.2)) { Part = "seat" });
        kit.Box(bench, new(0, height + 0.06, front - 0.2), w + 0.04, 0.045, 0.34, Material.Wood);
        Cargo.Load(kit.Car, d.Cargo, new(w - 0.09, front - back - 0.5, y + 0.002, middle - 0.2, d.Cargo is "gravel" or "coal" or "sand" ? high : 0), Body);
        return Weighs(260);
    }

    public static Drawn HayWagon(BodyKit kit)
    {
        const double w = 0.98;
        var d = kit.Car.Design;
        double radius = d.WheelRadius, height = d.Height, y = radius + 0.24, back = -d.Length / 2, front = back + d.Length * 0.7, middle = (back + front) / 2, frontAxle = front - 0.62, rearAxle = back + 0.72;
        string turntable = kit.AddNode(new("Steering", Body, new(0, y - 0.12, frontAxle)) { Spin = Vec3.Up, Part = "steering" });
        foreach (var (z, end, part, r) in new[] { (frontAxle, 'F', turntable, radius * 0.88), (rearAxle, 'R', Body, radius) })
        {
            foreach (int side in Workshop.BothSides) SpokedWheel(kit, $"Wheel_{end}{Workshop.Letter(side)}", new(side * (d.Width / 2 - 0.2), r, z), r, 0.07, part);
            kit.Box(part, new(0, r, z), d.Width - 0.5, 0.1, 0.11, Material.Wood);
            kit.Box(part, new(0, (r + y) / 2 - 0.02, z), w, y - r - 0.12, 0.14, Material.Wood);
        }
        string pole = kit.AddNode(new("Pole", turntable, new(0, radius * 0.88, frontAxle)) { Part = "shaft" });
        kit.Strut(pole, new(0, radius * 0.88 + 0.02, frontAxle), new(0, radius * 0.9 + 0.1, d.Length / 2), 0.075, 0.075, Material.Wood);
        kit.Box(Body, new(0, radius + 0.02, middle), 0.09, 0.09, frontAxle - rearAxle, Material.Wood);
        PlankFloor(kit, w, y, back, front, 0.05);

        double top = d.Width / 2 - 0.04;
        foreach (int side in Workshop.BothSides) // sides like ladders, leaning out
        {
            string ladder = kit.AddNode(new($"Ladder_{Workshop.Letter(side)}", Body, new(side * w / 2, y, middle)) { Part = "side" });
            Vec3 At(double t, double z) => new(side * Maths.Lerp(w / 2 + 0.02, top, t), Maths.Lerp(y - 0.03, height, t), z);
            foreach (double t in new[] { 0.04, 1 }) kit.Strut(ladder, At(t, back - 0.05), At(t, front + 0.05), 0.065, 0.065, Material.Paint);
            int rungs = kit.Fine ? 13 : 5;
            for (int i = 0; i <= rungs; i++)
            {
                double z = Maths.Lerp(back + 0.06, front - 0.06, (double)i / rungs);
                kit.Strut(ladder, At(0.04, z), At(1, z), 0.035, 0.035, Material.Paint, new(0, 0, 1));
            }
            if (kit.Detail > 0)
                foreach (double z in new[] { frontAxle, rearAxle }) kit.Strut(ladder, new(side * (w / 2 - 0.05), y - 0.1, z), At(0.7, z), 0.05, 0.05, Material.Wood, new(0, 0, 1));
        }
        foreach (double z in new[] { back + 0.02, front - 0.02 })
            foreach (double t in kit.Detail > 0 ? new[] { 0.12, 0.42, 0.72 } : [0.4]) kit.Box(Body, new(0, Maths.Lerp(y, height, t), z), Maths.Lerp(w, top * 2, t) - 0.04, 0.09, 0.03, Material.Paint);
        Cargo.Load(kit.Car, d.Cargo, new(d.Cargo == "hay" ? d.Width * 0.62 : w - 0.03, front - back - 0.14, y + 0.004, middle), Body);
        return Weighs(480);
    }

    public static Drawn FarmTrailer(BodyKit kit)
    {
        const double wall = 0.04;
        var d = kit.Car.Design;
        double radius = d.WheelRadius, w = d.Width, height = d.Height, y = radius * 2 + 0.16, back = -d.Length / 2, front = back + d.Length * 0.74, middle = (back + front) / 2, high = height - y, length = front - back;
        double frontAxle = front - 0.62, rearAxle = back + 0.85, tip = d.Length / 2;
        string turntable = kit.AddNode(new("Steering", Body, new(0, y - 0.16, frontAxle)) { Spin = Vec3.Up, Part = "steering" });
        foreach (var (z, end, part) in new[] { (frontAxle, 'F', turntable), (rearAxle, 'R', Body) })
        {
            foreach (int side in Workshop.BothSides) TyreWheel(kit, $"Wheel_{end}{Workshop.Letter(side)}", new(side * (w / 2 - 0.17), radius, z), radius, 0.22, part);
            kit.Box(part, new(0, radius, z), w - 0.5, 0.1, 0.1, Material.Trim);
            foreach (int side in Workshop.BothSides)
            {
                kit.Box(part, new(side * 0.46, radius + 0.12, z), 0.08, 0.05, 0.95, Material.Mechanical);
                foreach (double e in new[] { -0.42, 0.42 }) kit.Box(part, new(side * 0.46, (radius + 0.12 + y - 0.16) / 2, z + e), 0.06, y - radius - 0.24, 0.06, Material.Trim);
            }
        }
        kit.Tube(turntable, [new(0, y - 0.24, frontAxle), new(0, y - 0.12, frontAxle)], 0.42, Material.Trim, 14);
        string bar = kit.AddNode(new("Drawbar", turntable, new(0, radius + 0.1, frontAxle + 0.5)) { Part = "coupler" });
        foreach (int side in Workshop.BothSides) kit.Strut(bar, new(side * 0.42, radius + 0.14, frontAxle + 0.42), new(side * 0.04, radius + 0.12, tip - 0.1), 0.07, 0.07, Material.Trim);
        kit.Tube(bar, [new(0, radius + 0.08, tip - 0.05), new(0, radius + 0.16, tip - 0.05)], 0.06, Material.Mechanical, 8);

        foreach (int side in Workshop.BothSides) kit.Box(Body, new(side * 0.46, y - 0.09, middle), 0.08, 0.12, length, Material.Trim);
        string tub = kit.AddNode(new("Dump", Body, new(0, y, back + 0.3)) { Hinge = new(Vec3.Right, -0.75), Part = "dump" });
        string gate = kit.AddNode(new("Tailgate", tub, new(0, height - 0.03, back + wall / 2)) { Hinge = new(Vec3.Right, 0.75), Part = "trunk" });
        kit.Box(tub, new(0, y, middle), w, 0.06, length, Material.Paint);
        foreach (int side in Workshop.BothSides) kit.Slab(tub, (side * (w / 2 - wall), side * w / 2), (y + 0.03, height), (back, front), Material.Paint);
        kit.Slab(tub, (-w / 2 + wall, w / 2 - wall), (y + 0.03, height), (front - wall, front), Material.Paint);
        kit.Slab(gate, (-w / 2 + wall + 0.008, w / 2 - wall - 0.008), (y + 0.035, height), (back, back + wall), Material.Paint);
        if (kit.Detail > 0)
        {
            foreach (int side in Workshop.BothSides)
            {
                for (int i = 0; i <= 4; i++) kit.Box(tub, new(side * (w / 2 + 0.016), y + high / 2, Maths.Lerp(back + 0.04, front - 0.04, i / 4.0)), 0.035, high + 0.04, 0.07, Material.Paint);
                foreach (double q in new[] { 0.33, 0.66 }) kit.Box(tub, new(side * (w / 2 + 0.007), y + high * q, middle), 0.016, 0.03, length - 0.08, Material.Paint);
                string lamp = kit.AddNode(new($"Taillight_{Workshop.Letter(side)}", Body, new(side * (w / 2 - 0.2), y - 0.12, back)) { Light = "tail" });
                kit.Box(lamp, new(side * (w / 2 - 0.2), y - 0.12, back - 0.02), 0.24, 0.1, 0.04, Material.LightTail);
            }
            foreach (double x in new[] { -0.3, 0.3 }) kit.Box(gate, new(x * w, y + high / 2, back - 0.012), 0.06, high - 0.02, 0.025, Material.Paint);
        }
        Cargo.Load(kit.Car, d.Cargo, new(w - wall * 2 - 0.01, length - wall * 2 - 0.02, y + 0.03, middle, high), tub);
        return Weighs(780);
    }
}
