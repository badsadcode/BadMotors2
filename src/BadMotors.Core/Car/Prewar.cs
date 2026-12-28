namespace BadMotors.Core;

/// <summary>
/// Cars of the 1920s and 1930s: a narrow hood behind an upright radiator, the wheels out beside it under fenders of their own, a running board between them.
/// The fender is a "blade" (1920s, a thin curved sheet) or "full" (1930s, a rounded shell that reaches down round the wheel).
/// </summary>
internal static class Prewar
{
    private const double Degree = Math.PI / 180;

    // ---------------------------------------------------------------- measures

    private static bool IsFull(CarDesign d) => d.Fender == "full";
    /// <summary>Top of the running board.</summary>
    private static double BoardY(CarDesign d) => Math.Min(d.StepY ?? d.Clearance - 0.1, d.Clearance);
    /// <summary>Radius of the fender round the hub.</summary>
    private static double Around(CarDesign d) => d.WheelRadius + d.ArchGap + (IsFull(d) ? 0.045 : 0.03);
    /// <summary>How far out the fenders come.</summary>
    private static double Reach(CarBuild car) => Vintage.Track(car) + (IsFull(car.Design) ? 0.055 : 0.03);

    /// <summary>The outline of a fender from the side, front to back.</summary>
    private static (double Z, double Y)[] Outline(CarDesign d, double axle, bool front)
    {
        double r = d.WheelRadius, q = Around(d), y = BoardY(d) + 0.012, h = r + q - y;
        bool full = IsFull(d);
        (double, double) On(double angle, double wide = 1) => (axle + Math.Cos(angle * Degree) * q * wide, r + Math.Sin(angle * Degree) * q);
        if (front)
        {
            (double, double)[] over = full ? [On(-14, 1.05), On(12, 1.1), On(38, 1.08), On(64, 1.03), On(90)] : [On(24), On(46), On(68), On(90)];
            (double Z, double H)[] sweep = full ? [(0.5, 0.95), (1.0, 0.66), (1.45, 0.31), (1.85, 0.08), (2.15, 0)] : [(0.5, 0.9), (0.95, 0.56), (1.35, 0.22), (1.7, 0.05), (2.0, 0)];
            return [.. over, .. sweep.Select(s => (axle - s.Z * q, y + h * s.H))];
        }
        double low = Math.Asin(Math.Max(-0.9, Math.Min(0.5, (y - r) / q))) / Degree, end = full ? 200 : 158;
        return [.. new[] { 0, 0.16, 0.32, 0.5, 0.68, 0.84, 1 }.Select(t =>
        {
            double a = Maths.Lerp(low, end, t);
            return On(a, full && a > 100 ? 1 + 0.12 * Math.Min(1, (a - 100) / 70) : 1);
        })];
    }

    /// <summary>A smooth line through all the points, in n pieces.</summary>
    private static (double Z, double Y)[] Through((double Z, double Y)[] points, int n)
    {
        (double Z, double Y) At(int i) => points[Math.Max(0, Math.Min(points.Length - 1, i))];
        return [.. Enumerable.Range(0, n + 1).Select(k =>
        {
            double u = (double)k / n * (points.Length - 1);
            int i = Math.Min(points.Length - 2, (int)Math.Floor(u));
            double t = u - i;
            var (a, b, c, e) = (At(i - 1), At(i), At(i + 1), At(i + 2));
            double Between(double p, double q, double r, double s) => 0.5 * (2 * q + (r - p) * t + (2 * p - 5 * q + 4 * r - s) * t * t + (3 * q - p - 3 * r + s) * Math.Pow(t, 3));
            return (Between(a.Z, b.Z, c.Z, e.Z), Between(a.Y, b.Y, c.Y, e.Y));
        })];
    }

    /// <summary>Height of the front fender's back above z.</summary>
    private static double Crest(CarDesign d, double axle, double z)
    {
        var line = Through(Outline(d, axle, true), 40);
        double best = 0;
        for (int i = 0; i + 1 < line.Length; i++)
            if ((line[i].Z - z) * (line[i + 1].Z - z) <= 0) best = Math.Max(best, Math.Max(line[i].Y, line[i + 1].Y));
        return best;
    }

    /// <summary>Half the width of the nose near z, at its widest.</summary>
    private static double Flank(CarBuild car, double z)
    {
        double x = 0;
        foreach (var p in car.Skin.Band[..(car.Columns.Screen + 1)].SelectMany(c => c[2..6])) if (Math.Abs(p.Z - z) < 0.25) x = Math.Max(x, p.X);
        return x != 0 ? x : 0.3;
    }

    // ---------------------------------------------------------------- fenders and running boards

    public static void Fenders(CarBuild car)
    {
        var (d, skin, x) = (car.Design, car.Skin, car.Columns);
        bool full = IsFull(d), fine = car.Detail.Parts > 1;
        const double thick = 0.016;
        double outer = Reach(car);
        double Beside(double z)
        {
            double least = double.PositiveInfinity;
            foreach (var c in skin.Band[x.NoseEnd..(x.TailEnd + 1)]) if (Math.Abs(c[2].Z - z) < 0.26) least = Math.Min(least, Math.Min(c[1].X, c[3].X));
            return Math.Max(0.12, Math.Min(double.IsInfinity(least) ? 0.3 : least, outer - 0.17) - 0.05);
        }
        // From the body out and round the edge: share of the width, height over the outline.
        (double Share, double H)[] across = full
            ? fine ? [(0, -0.03), (0.42, 0.02), (0.78, 0), (0.96, -0.06), (1, -0.15)] : [(0, -0.03), (0.5, 0.02), (0.88, -0.025), (1, -0.14)]
            : fine ? [(0, 0), (0.5, 0.022), (0.9, 0), (1, -0.055)] : [(0, 0), (0.6, 0.018), (1, -0.045)];

        bool frontOnly = d.IsPickup && car.BedBetween is null;
        foreach (char axle in frontOnly ? "F" : "FR")
        {
            bool front = axle == 'F';
            var line = Through(Outline(d, front ? skin.Places.FrontAxle : skin.Places.RearAxle, front), car.ByDetail(5, 7, 12));
            var normals = Vintage.NormalsOf(line);
            double? bed = !front && d.IsPickup ? car.BedBetween : null;
            foreach (int side in CarBuild.BothSides)
            {
                Vec3[][] rings = [.. line.Select((p, i) =>
                {
                    double from = bed ?? Beside(p.Z), w = outer - from, u = i / (line.Length - 1.0);
                    double flat = front ? Math.Min(1, (1 - u) * 5 + 0.1) : Math.Min(1, u * 5 + 0.25);
                    Vec3 Put(double px, double h) => new Vec3(px, p.Y + normals[i].Y * h * flat, p.Z + normals[i].Z * h * flat).OnSide(side);
                    var outside = across.Select(a => Put(from + w * a.Share, a.H));
                    var inside = across.Select((a, q) => Put(from + w * a.Share - (q > across.Length / 2.0 ? thick : 0), a.H - (q == across.Length - 1 ? 0 : thick)));
                    return outside.Concat(inside.Reverse()).ToArray();
                })];
                CarBuild.Claim(Shell(car.Mesh, rings, across.Length, 48), car.AddNode(new($"Fender_{axle}{CarBuild.Letter(side)}", "Body", Vec3.Zero) { Part = "fender" }));
            }
        }
        RunningBoards(car, outer);
    }

    /// <summary>A closed sheet: every ring holds n points of its outside and then the same n of its inside, backwards.</summary>
    private static List<Face> Shell(Mesh mesh, Vec3[][] rings, int n, double smooth)
    {
        int[][] ids = [.. rings.Select(r => r.Select(mesh.Loose).ToArray())];
        int all = 2 * n;
        var made = new List<Face?>();
        for (int i = 0; i + 1 < ids.Length; i++)
            for (int q = 0; q < all; q++)
            {
                int j = (q + 1) % all;
                made.Add(mesh.Add([ids[i][q], ids[i][j], ids[i + 1][j], ids[i + 1][q]], q < n ? Material.Paint : Material.Underbody, FaceTag.Plain));
            }
        foreach (var (ring, back) in new[] { (ids[0], true), (ids[^1], false) })
            for (int q = 0; q + 1 < n; q++)
            {
                int[] v = [ring[q], ring[q + 1], ring[all - 2 - q], ring[all - 1 - q]];
                if (back) Array.Reverse(v);
                made.Add(mesh.Add(v, Material.Paint, FaceTag.Plain));
            }
        List<Face> faces = [.. made.OfType<Face>()];
        Vintage.TurnOutwards(mesh, faces);
        mesh.Shade(faces, smooth);
        return faces;
    }

    /// <summary>The running boards, and the apron that closes the gap between them and the body.</summary>
    private static void RunningBoards(CarBuild car, double outer)
    {
        var (d, skin, x) = (car.Design, car.Skin, car.Columns);
        double q = Around(d), y = BoardY(d), front = skin.Places.FrontAxle - (IsFull(d) ? 2.0 : 1.86) * q;
        double back = d.IsPickup && car.BedBetween is null ? skin.Band[x.RearPillar].Min(p => p.Z) - 0.02 : skin.Places.RearAxle + q * 0.94;
        if (front - back < 0.2) return;
        // Without a bed in between, the boards run on under the floor to the middle, where nobody looks.
        double inner = Math.Min(car.BedBetween ?? 0, skin.Band[x.FrontDoor..(x.RearPillar + 1)].Min(c => c[0].X)) - 0.05, w = outer - 0.012 - inner;
        double middle = (front + back) / 2, length = front - back;
        foreach (int side in CarBuild.BothSides)
        {
            string part = car.AddNode(new($"Step_{CarBuild.Letter(side)}", "Body", Vec3.Zero) { Part = "step" });
            car.Box(part, new(side * (inner + w / 2), y - 0.017, middle), w, 0.034, length, Material.Paint, chamfer: 0.01);
            if (d.Clearance + 0.04 - y > 0.02) car.Box(part, new(side * (inner + 0.02), (y + d.Clearance + 0.04) / 2, middle), 0.02, d.Clearance + 0.04 - y, length, Material.Paint);
            if (car.Detail.Parts < 2) continue;
            car.Box(part, new(side * (outer - 0.012 - w * 0.36), y + 0.003, middle), w * 0.62, 0.008, length - 0.08, Material.Rubber);
            car.Box(part, new(side * (outer - 0.01), y - 0.014, middle), 0.012, 0.03, length, d.TrimMaterial);
        }
    }

    // ---------------------------------------------------------------- lamps and bumpers

    /// <summary>
    /// A headlamp. Those of the 1920s stand on a bar between the fenders, those of the 1930s beside the grille, and with LampOn "fender" they grow out of the fender.
    /// Returns the place of the lens and its radius.
    /// </summary>
    public static (SurfacePoint Lens, double Radius) HeadLamp(CarBuild car, int side, string part)
    {
        var (d, places) = (car.Design, car.Skin.Places);
        bool full = IsFull(d), grown = d.LampOn == "fender", fine = car.Detail.Parts > 1;
        double outer = Reach(car), r = Math.Min(0.105, (outer - Flank(car, places.Nose - 0.1)) / 2 - 0.02);
        double z = grown ? places.FrontAxle + Around(d) * 0.72 : places.Nose - (full ? 0.05 : 0.0);
        double x = grown ? outer - r - 0.075 : Math.Min(Flank(car, z) + r + 0.05, outer - r);
        double y = grown
            ? Crest(d, places.FrontAxle, z) + r * 0.25
            : Math.Max(Maths.Lerp(d.Clearance, d.NoseY, 0.66), Crest(d, places.FrontAxle, Math.Min(z, places.FrontAxle + Around(d) * 0.9)) + r * 0.6);
        var centre = new Vec3(side * x, y, z);
        var material = d.LampPaint ? Material.Paint : d.TrimMaterial;
        double length = grown ? 2.1 : full ? 1.5 : 1;
        Vec3 At(double o) => centre + new Vec3(0, 0, o);
        car.Tube(part, car.ByDetail<Vec3[]>([At(-0.16 * length), At(-0.004)], [At(-0.19 * length), At(-0.08 * length), At(-0.004)], [At(-0.2 * length), At(-0.17 * length), At(-0.085 * length), At(0)]),
            car.ByDetail<double[]>([r * 0.5, r], [r * 0.35, r * 0.9, r], [r * 0.12, r * 0.5, r * 0.88, r * 0.98]), material, car.ByDetail(6, 9, 11), caps: !fine);
        if (!grown) // a post
        {
            double foot = Math.Max(d.Clearance, Crest(d, places.FrontAxle, z - 0.06) - 0.04), low = y - r * 0.8;
            if (low - foot > 0.02) car.Tube(part, [new(centre.X, foot, z - 0.06), new(centre.X, low, z - 0.06)], [0.02, 0.026], material, fine ? 8 : 4);
        }
        if (!full && side > 0 && car.Detail.Parts > 0 && !grown) // the bar from fender to fender
        {
            double bar = y - r - 0.012, end = outer - 0.1, up = Math.Max(bar, Crest(d, places.FrontAxle, z - 0.06));
            car.Tube("Body", [new(-end, up, z - 0.06), new(-x, bar, z - 0.06), new(0, bar - 0.02, places.Nose + 0.03), new(x, bar, z - 0.06), new(end, up, z - 0.06)], 0.013, d.TrimMaterial, fine ? 6 : 4);
        }
        return (new(centre, Vec3.Ahead), r);
    }

    /// <summary>Small round tail lamps on the rear fenders.</summary>
    public static void TailLamp(CarBuild car, int side, string part)
    {
        var d = car.Design;
        double axle = car.Skin.Places.RearAxle, q = Around(d);
        var line = Through(Outline(d, axle, false), 40);
        int i = Array.FindIndex(line, p => p.Z < axle - q * 0.7 && p.Y < d.WheelRadius + q * 0.72);
        var (z, y) = line[i < 0 ? 40 : i];
        Vec3 At(double o) => new(side * (Reach(car) - 0.12), y + 0.035, z - 0.05 + o);
        int segments = car.Detail.Parts > 1 ? 8 : 5;
        car.Tube(part, [At(0.09), At(0)], [0.02, 0.042], d.TrimMaterial, segments);
        car.Tube(part, [At(0.002), At(-0.014)], [0.035, 0.026], Material.LightTail, segments);
    }

    /// <summary>Bumpers that stand clear of the car on springs: one bar with two guards, or two thin ones. The number plate goes with them.</summary>
    /// <param name="way">1 for the front, -1 for the rear.</param>
    public static void Bumper(CarBuild car, string part, int way)
    {
        var (d, places) = (car.Design, car.Skin.Places);
        bool front = way > 0, fine = car.Detail.Parts > 1;
        void Plate(Vec3 at) { if (fine) car.Box(part, at, 0.4, 0.1, 0.012, Material.Plate); }
        if (d.Bumper == "none")
        {
            if (front) Plate(car.Skin.BandAt(0, 1).Point with { X = 0 } + new Vec3(0, 0.02, 0.035));
            return;
        }

        double half = Reach(car) - 0.02, stand = Around(d) * (IsFull(d) ? 1.12 : 1);
        double z = front ? Math.Max(places.Nose, places.FrontAxle + stand) + 0.08 : Math.Min(places.Tail, places.RearAxle - stand) - 0.08;
        double y = Math.Min(BoardY(d) + 0.09, d.Clearance + 0.06);
        var material = d.Bumper == "steel" ? Material.Trim : d.BumperPaint ? Material.Paint : Material.Chrome;
        int n = fine ? 6 : 4;
        Station[] path = [.. Enumerable.Range(0, n + 1).Select(i =>
        {
            double t = (double)i / n * 2 - 1, a = Math.Abs(t);
            return new Station(new(t * half * way, 0, z + way * (0.05 * (1 - t * t) - 0.05 * Math.Pow(Math.Max(0, (a - 0.72) / 0.28), 2))), new Vec3(0.25 * t * a * way, 0, way).Unit());
        })];
        void Bar(double at, double h) => car.Sweep(part, [.. path.Select(s => s with { Point = s.Point with { Y = at } })],
            fine ? [(-0.012, -h), (0.004, -h), (0.012, -h * 0.4), (0.012, h * 0.4), (0.004, h), (-0.012, h)] : [(-0.012, -h), (0.012, -h), (0.012, h), (-0.012, h)], material, 34);
        bool bars = d.Bumper == "bars";
        if (bars)
        {
            Bar(y + 0.05, 0.022);
            Bar(y - 0.05, 0.022);
        }
        else Bar(y, 0.045);
        if (car.Detail.Parts == 0) return;

        double x = Math.Min(0.36, half * 0.5), back = front ? Math.Min(places.Nose - 0.1, z - 0.1) : Math.Max(places.Tail + 0.1, z + 0.1);
        foreach (int side in CarBuild.BothSides)
        {
            car.Box(part, new(side * x, y, (z + back) / 2), 0.035, 0.05, Math.Abs(z - back) + 0.06, Material.Trim); // spring
            car.Box(part, new(side * x, y + 0.012, z + way * 0.052), 0.04, bars ? 0.16 : 0.18, 0.035, material, chamfer: 0.01); // guard
        }
        if (front) Plate(new(0, y, z + 0.075));
    }

    // ---------------------------------------------------------------- hood, frame and spare wheels

    /// <summary>Upright slits down both sides of the hood.</summary>
    public static void Louvres(CarBuild car)
    {
        var (d, skin, x) = (car.Design, car.Skin, car.Columns);
        double front = skin.Places.Nose - 0.24, back = skin.Places.ScreenFoot + 0.16;
        int n = Math.Min(d.Spare == "fender" ? 6 : 12, (int)Math.Floor((front - back) / 0.055));
        if (car.Detail.Parts < 2 || n < 2 || d.RearEngine) return;
        foreach (int side in CarBuild.BothSides)
            for (int i = 0; i < n; i++)
            {
                double z = Maths.Lerp(front, back, (i + 0.5) / n);
                SurfacePoint[] ends = [.. new[] { 3.1, 3.9 }.Select(row => skin.BandAt(car.ColumnAt(x.NoseEnd, x.FrontDoor, row, z), row, side))];
                Vec3 up = (ends[1].Point - ends[0].Point).Unit(), along = Vec3.Cross(ends[0].Normal, up).Unit(), outwards = Vec3.Cross(along, up);
                Vec3[][] caps = [.. ends.Select(q => new[] { (-0.018, -0.002), (0.016, -0.002), (0.012, 0.02) }.Select(p => q.Point + (along * p.Item1 + outwards * p.Item2)).ToArray())];
                CarBuild.Claim(car.Mesh.Solid([caps[0], caps[1], .. Mesh.Walls(caps[0], caps[1])], Material.Paint), "Body");
            }
    }

    /// <summary>The ends of the frame, sticking out in front below the radiator, with the springs under them.</summary>
    public static void Chassis(CarBuild car)
    {
        if (car.Detail.Parts == 0) return;
        var (d, places) = (car.Design, car.Skin.Places);
        double y = d.Clearance - 0.02, x = Math.Min(0.34, Flank(car, places.FrontAxle) - 0.02), r = d.WheelRadius, front = Math.Max(places.Nose, places.FrontAxle + 0.32), w = Vintage.Track(car) - d.TyreWidth;
        int segments = car.Detail.Parts > 1 ? 6 : 4;
        foreach (int side in CarBuild.BothSides)
        {
            car.Tube("Body", [new(side * x, y + 0.02, places.FrontAxle - 0.55), new(side * x, y + 0.02, places.FrontAxle), new(side * x, y - 0.02, front + 0.03)], 0.032, Material.Trim, segments);
            car.Tube("Body", [new(side * x, y - 0.02, front), new(side * x, r + 0.05, places.FrontAxle), new(side * x, y - 0.02, places.FrontAxle - 0.5)], 0.022, Material.Trim, 4);
        }
        car.Tube("Body", [new(-w, r, places.FrontAxle), new(-0.3, r - 0.05, places.FrontAxle), new(0.3, r - 0.05, places.FrontAxle), new(w, r, places.FrontAxle)], 0.028, Material.Trim, segments);
        car.Tube("Body", [new(-w, r, places.RearAxle), new(w, r, places.RearAxle)], 0.045, Material.Underbody, segments);
    }

    /// <summary>Spare wheels standing in the front fenders, one on each side.</summary>
    public static void SideMounts(CarBuild car)
    {
        var (d, places) = (car.Design, car.Skin.Places);
        double z = places.FrontAxle - Around(d) * 1.32, r = d.WheelRadius, y = Math.Max(BoardY(d) + r + 0.02, Crest(d, places.FrontAxle, z) + r * 0.62);
        double x = Math.Max(Flank(car, z), car.Skin.BandAt(car.Columns.Screen, 4).Point.X) + d.TyreWidth / 2 + 0.015;
        foreach (int side in CarBuild.BothSides)
        {
            var at = new Vec3(side * x, y, z);
            Wheels.Make(car, car.AddNode(new($"Spare_{CarBuild.Letter(side)}", "Body", at) { Part = "spare" }), at, side);
        }
    }

    /// <summary>The folded roof of an open car, lying behind the seats.</summary>
    public static void FoldedTop(CarBuild car)
    {
        if (!car.Design.FoldedTop || car.Detail.Parts == 0) return;
        var h = car.Skin.House[^1][0];
        double x = h.X - 0.02, y = h.Y, z = h.Z - 0.02;
        car.Tube("Body", [new(-x, y + 0.03, z + 0.2), new(-x * 0.98, y + 0.06, z - 0.04), new(-x * 0.5, y + 0.08, z - 0.12), new(0, y + 0.085, z - 0.14), new(x * 0.5, y + 0.08, z - 0.12), new(x * 0.98, y + 0.06, z - 0.04), new(x, y + 0.03, z + 0.2)],
            [0.045, 0.07, 0.085, 0.09, 0.085, 0.07, 0.045], Material.Canvas, car.Detail.Parts > 1 ? 9 : 5);
    }
}
