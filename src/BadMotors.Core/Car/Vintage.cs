namespace BadMotors.Core;

/// <summary>
/// What cars had before the body swallowed everything: rounded fenders standing free over the wheels, running boards between them, headlamps on pods, a winch between the ends of the frame.
/// </summary>
internal static class Vintage
{
    // ---------------------------------------------------------------- measures

    /// <summary>How far out the wheels stand, the same in front and at the back: just clear of the narrow body between them.</summary>
    public static double Track(CarBuild car)
    {
        var (d, skin) = (car.Design, car.Skin);
        bool prewar = d.Fender is not null;
        double x = prewar ? 0.2 : 0.4;
        foreach (var p in skin.Band[..car.Columns.Screen].SelectMany(c => c))
            if (Maths.Hypot(p.Z - skin.Places.FrontAxle, p.Y - d.WheelRadius) < d.WheelRadius + 0.03) x = Math.Max(x, p.X);
        return prewar ? Math.Max(x + d.TyreWidth + 0.16, d.Width / 2 + 0.025) - d.WheelInset : x + d.TyreWidth + 0.03 - d.WheelInset;
    }

    public static double BedWidth(CarBuild car) =>
        car.Design.BedBetweenWheels ? Math.Max(0.9, 2 * (Track(car) - car.Design.TyreWidth - 0.05)) : 2 * Track(car) + 0.04;

    public static double BedY(CarDesign d) => d.BedBetweenWheels ? d.LoadY : Math.Max(d.LoadY, d.WheelRadius * 2 + 0.2);

    // ---------------------------------------------------------------- shapes

    /// <summary>A closed skin through rings of points. Its own volume tells which way is out. `material` names the stuff between point k of a ring and the next.</summary>
    public static List<Face> Loft(CarBuild car, IReadOnlyList<Vec3[]> rings, Func<int, Material> material, double smooth)
    {
        var mesh = car.Mesh;
        int[][] ids = [.. rings.Select(r => r.Select(mesh.Loose).ToArray())];
        int n = ids[0].Length;
        var faces = new List<Face?>();
        for (int i = 0; i + 1 < ids.Length; i++)
            for (int k = 0; k < n; k++)
            {
                int j = (k + 1) % n;
                faces.Add(mesh.Add([ids[i][k], ids[i][j], ids[i + 1][j], ids[i + 1][k]], material(k), FaceTag.Plain));
            }
        faces.Add(mesh.Add([.. ids[0].Reverse()], material(0), FaceTag.Plain));
        faces.Add(mesh.Add([.. ids[^1]], material(0), FaceTag.Plain));
        List<Face> all = [.. faces.OfType<Face>()];
        TurnOutwards(mesh, all);
        mesh.Shade(all, smooth);
        return all;
    }

    /// <summary>Turns a closed solid inside out if its volume is negative.</summary>
    public static void TurnOutwards(Mesh mesh, List<Face> solid)
    {
        double volume = 0;
        foreach (var f in solid)
            for (int i = 1; i + 1 < f.Corners.Length; i++)
                volume += Vec3.Dot(mesh.Points[f.Corners[0]], Vec3.Cross(mesh.Points[f.Corners[i]], mesh.Points[f.Corners[i + 1]]));
        if (volume < 0) solid.ForEach(f => f.Flip());
    }

    /// <summary>For each point of a line seen from the side: the direction that leads up and out of it, as (Y, Z).</summary>
    public static (double Y, double Z)[] NormalsOf((double Z, double Y)[] line) => [.. line.Select((_, i) =>
    {
        var (a, b) = (line[Math.Max(0, i - 1)], line[Math.Min(line.Length - 1, i + 1)]);
        double length = Maths.Hypot(b.Z - a.Z, b.Y - a.Y);
        return (-(b.Z - a.Z) / length, (b.Y - a.Y) / length);
    })];

    // ---------------------------------------------------------------- fenders

    /// <summary>The front fender seen from the side, as height by distance from the hub: a shelf over the wheel that sweeps down behind it into the running board.</summary>
    private static Func<double, double> Shelf(CarDesign d)
    {
        double r = d.WheelRadius, top = r * 2 + d.ArchGap + 0.08, y = Math.Min(d.Clearance, top - 0.3), h = top - y;
        return Curves.Flowing([
            (r * 1.2, top - 0.13), (r * 1.12, top - 0.085), (r * 0.6, top - 0.025), (0, top), (-r * 0.45, top - h * 0.1),
            (-r * 0.95, top - h * 0.42), (-r * 1.3, top - h * 0.74), (-r * 1.6, y + 0.05), (-r * 1.8, y + 0.034)]);
    }

    /// <summary>The line a fender follows, front to back. The back one is a plain arch.</summary>
    private static (double Z, double Y)[] FenderLine(CarBuild car, double axle, bool front)
    {
        var d = car.Design;
        double r = d.WheelRadius;
        int n = car.ByDetail(5, 7, 12);
        if (front)
        {
            var shelf = Shelf(d);
            return [.. Enumerable.Range(0, n + 1).Select(i =>
            {
                double u = r * Maths.Lerp(1.2, -1.8, (double)i / n);
                return (axle + u, shelf(u));
            })];
        }
        double q = r + d.ArchGap + 0.02, low = Math.Asin(Math.Max(-0.4, Math.Min(0.6, (d.Clearance - r) / q)));
        return [.. Enumerable.Range(0, n + 1).Select(i =>
        {
            double a = Maths.Lerp(low, Math.PI + 0.12, (double)i / n);
            return (axle + Math.Cos(a) * q, r + Math.Sin(a) * q);
        })];
    }

    public static void Fenders(CarBuild car)
    {
        var (d, skin, x) = (car.Design, car.Skin, car.Columns);
        bool fine = car.Detail.Parts > 1;
        double outer = Track(car) + 0.035;
        double? bed = d.BedBetweenWheels ? BedWidth(car) / 2 - 0.02 : null;
        double Body(double z)
        {
            double least = double.PositiveInfinity;
            foreach (var c in skin.Band[x.NoseEnd..(x.TailEnd + 1)]) if (Math.Abs(c[2].Z - z) < 0.3) least = Math.Min(least, Math.Min(c[1].X, c[3].X));
            return Math.Min(least, outer - 0.12) - 0.04;
        }

        double foot = 0;
        bool deckCoversWheels = d.IsTruck && bed is null;
        foreach (char axle in deckCoversWheels ? "F" : "FR")
        {
            bool front = axle == 'F';
            var line = FenderLine(car, front ? skin.Places.FrontAxle : skin.Places.RearAxle, front);
            var normals = NormalsOf(line);
            if (front) foot = line[^1].Z;
            foreach (int side in CarBuild.BothSides)
            {
                Vec3[][] rings = [.. line.Select((p, i) =>
                {
                    double from = !front && bed is { } b ? b : Body(p.Z), w = outer - from;
                    (double X, double H)[] profile = fine
                        ? [(from, 0), (from + w * 0.5, 0.02), (outer - 0.075, 0.008), (outer - 0.022, -0.022), (outer, -0.085), (outer - 0.016, -0.085), (outer - 0.04, -0.035), (from, -0.025)]
                        : [(from, 0), (from + w * 0.6, 0.015), (outer - 0.03, -0.012), (outer, -0.08), (outer - 0.03, -0.05), (from, -0.025)];
                    double flat = front ? Math.Min(1, 0.12 + (p.Z - foot) / (d.WheelRadius * 0.7)) : 1; // the rolled edge fades out into the running board
                    return profile.Select(q => new Vec3(q.X, p.Y + normals[i].Y * q.H * flat, p.Z + normals[i].Z * q.H * flat).OnSide(side)).ToArray();
                })];
                int top = fine ? 5 : 3;
                CarBuild.Claim(Loft(car, rings, k => k < top ? Material.Paint : Material.Underbody, 46), car.AddNode(new($"Fender_{axle}{CarBuild.Letter(side)}", "Body", Vec3.Zero) { Part = "fender" }));
            }
        }
        RunningBoards(car, foot, outer, bed);
    }

    /// <summary>From the front fender's foot to the back one.</summary>
    private static void RunningBoards(CarBuild car, double foot, double outer, double? bed)
    {
        var (d, skin, x) = (car.Design, car.Skin, car.Columns);
        double reach = d.WheelRadius + d.ArchGap, front = foot + 0.12, y = d.Clearance + 0.012;
        double back = d.IsTruck && bed is null ? skin.Band[x.RearPillar].Min(p => p.Z) - 0.02 : skin.Places.RearAxle + reach * 0.98;
        if (front - back < 0.25) return;
        double inner = Math.Min(bed ?? 9, skin.Band[x.Screen..(x.RearPillar + 1)].Min(c => c[0].X - 0.06)), width = outer - 0.01 - inner;
        foreach (int side in CarBuild.BothSides)
        {
            string part = car.AddNode(new($"Step_{CarBuild.Letter(side)}", "Body", Vec3.Zero) { Part = "step" });
            var middle = new Vec3(side * (inner + outer - 0.01) / 2, y, (front + back) / 2);
            car.Box(part, middle, width, 0.05, front - back, Material.Paint, chamfer: 0.012);
            if (car.Detail.Parts < 2) continue;
            for (int i = 0; i < 3; i++)
                car.Box(part, new(side * Maths.Lerp(inner + width * 0.42, outer - 0.05, i / 2.0), y + 0.028, middle.Z), 0.018, 0.01, front - back - 0.12, Material.Rubber);
        }
    }

    // ---------------------------------------------------------------- lamps and mirrors

    /// <summary>A headlamp on a pod: on the inner slope of the fender if there is one, otherwise beside the nose. Returns the place of its lens and its radius.</summary>
    public static (SurfacePoint Lens, double Radius) PodLamp(CarBuild car, int side, string part)
    {
        var d = car.Design;
        bool round = d.RoundWings, fine = car.Detail.Parts > 1;
        var (centre, r) = PlaceOfPod(car, side);
        int segments = car.ByDetail(6, 8, 14);
        Vec3 At(double o) => centre + new Vec3(0, 0, o);
        // Close up the front stays open: a mirror goes in there.
        Vec3[] points = car.ByDetail<Vec3[]>([At(-0.17), At(-0.005)], [At(-0.2), At(-0.17), At(-0.09), At(-0.005)], [At(-0.205), At(-0.2), At(-0.165), At(-0.09), At(0)]);
        double[] radii = car.ByDetail<double[]>([r * 0.5, r], [r * 0.3, r * 0.62, r * 0.93, r], [0.002, r * 0.32, r * 0.66, r * 0.92, r * 0.97]);
        car.Tube(part, points, radii, Material.Paint, segments, caps: !fine);
        if (round) car.Tube(part, [centre + new Vec3(0, -r - 0.1, -0.07), centre + new Vec3(0, -r * 0.7, -0.07)], [0.05, 0.03], Material.Paint, car.Detail.Parts > 0 ? 6 : 4);
        if (round && fine) // an amber lamp on a stalk, further out
        {
            double x = side * (Track(car) - 0.045), z = centre.Z - 0.12, y = Shelf(d)(z - car.Skin.Places.FrontAxle);
            Vec3 Amber(double o) => new(x, y + 0.085, z + o);
            car.Tube(part, [new(x, y - 0.01, z), new(x, y + 0.05, z)], 0.012, Material.Trim, 4, caps: false);
            car.Tube(part, [Amber(-0.035), Amber(0.012)], [0.03, 0.05], Material.Trim, 8);
            car.Tube(part, [Amber(0.01), Amber(0.026), Amber(0.036)], [0.046, 0.04, 0.02], Material.LightIndicator, 8);
        }
        return (new(centre, Vec3.Ahead), r);
    }

    private static (Vec3 Centre, double Radius) PlaceOfPod(CarBuild car, int side)
    {
        var (d, skin) = (car.Design, car.Skin);
        double r = Math.Min(0.115, Math.Max(d.RoundWings ? 0.112 : 0.075, (d.LampTop - d.LampBottom) * 0.5));
        if (!d.RoundWings) return (skin.BandAt(3.4, 3.6, side).Point + new Vec3(0, 0, 0.09), r);
        double z = Math.Min(skin.Places.Nose - 0.04, skin.Places.FrontAxle + d.WheelRadius * 1.02), nose = 0; // beside the grille, on the front of the fender
        foreach (var p in skin.Band[..car.Columns.Screen].SelectMany(c => c[3..6])) if (p.Z > z - 0.2) nose = Math.Max(nose, p.X);
        r = Math.Max(0.055, Math.Min(r, (Track(car) + 0.035 - nose - 0.03) / 2)); // a wide nose leaves less room
        return (new(side * (nose + r + 0.035), Shelf(d)(z - 0.07 - skin.Places.FrontAxle) + r + 0.045, z), r);
    }

    /// <summary>A round lamp in a painted collar that grows out of the corner of the fender, its top level with the fender's.</summary>
    public static (SurfacePoint Lens, double Radius) HoodedLamp(CarBuild car, int side, string part)
    {
        var (d, skin) = (car.Design, car.Skin);
        bool fine = car.Detail.Parts > 1;
        double r = Math.Min(0.11, Math.Max(0.07, (d.NoseY - d.BumperTop) * 0.3)), collar = r * 1.26;
        var q = skin.BandAt(3.5, 5, side).Point;
        double y = q.Y + d.ShoulderH * 0.5 - collar, x = Math.Min(Math.Abs(q.X), skin.Band[5][4].X - collar * 0.8) * side;
        double inner = 3.5; // a pointed nose must not swallow the lamp's inner half
        while (inner > 0.5 && Math.Abs(skin.BandAt(inner, 4).Point.X) > Math.Abs(x) - r * 0.8) inner -= 0.1;
        double face = Math.Max(skin.BandAt(3.5, 4, side).Point.Z, skin.BandAt(inner, 4, side).Point.Z - 0.035);
        Vec3 At(double o) => new(x, y, face + o);
        car.Tube(part, fine ? [At(-0.24), At(-0.08), At(0.02), At(0.045), At(0.05)] : [At(-0.2), At(0.05)],
            fine ? [collar * 0.8, collar, collar, collar * 0.95, r * 0.98] : [collar * 0.85, collar], Material.Paint, car.ByDetail(6, 10, 16), caps: !fine);
        return (new(At(fine ? 0.042 : 0.052), Vec3.Ahead), r);
    }

    /// <summary>A round mirror on a long arm that starts at the door's hinge.</summary>
    public static void ArmMirror(CarBuild car, int side, Vec3 foot, string part)
    {
        int segments = car.Detail.Parts > 1 ? 10 : 6;
        var centre = foot + new Vec3(side * 0.17, 0.2, 0.07);
        Vec3 At(double o) => centre + new Vec3(0, 0, o);
        car.Tube(part, [foot, foot + new Vec3(side * 0.05, 0.02, 0.03), At(0.02)], 0.009, Material.Trim, 4);
        car.Tube(part, [At(0.035), At(0.02), At(-0.012)], [0.03, 0.078, 0.086], Material.Trim, segments);
        car.Tube(part, [At(-0.011), At(-0.014)], 0.076, Material.Chrome, segments);
    }

    // ---------------------------------------------------------------- nose and roof

    /// <summary>Three broad painted slats and a post over a dark opening.</summary>
    public static void Slats(CarBuild car)
    {
        if (car.Detail.Parts < 2) return;
        Vec3 At(double column, double row) => car.Skin.BandAt(Math.Abs(column), row, column < 0 ? -1 : 1).Point;
        Vec3 low = At(0, 3), high = At(0, 4);
        double h = (high.Y - low.Y) / 3;
        for (int i = 0; i < 3; i++)
            car.Sweep("Grille", [.. new[] { -1.93, -1, 0, 1, 1.93 }.Select(c => new Station(At(c, 3 + (i + 0.5) / 3) + new Vec3(0, 0, -0.012), Vec3.Ahead))],
                [(-0.012, -h * 0.2), (0.03, -h * 0.3), (0.036, -h * 0.1), (0.006, h * 0.27)], Material.Paint, 0);
        car.Sweep("Body", [.. new[] { -1.7, 0, 1.7 }.Select(c => new Station(At(c, 2.45), Vec3.Ahead))], // the pressed rib underneath
            [(-0.006, -0.016), (0.014, -0.01), (0.014, 0.01), (-0.006, 0.016)], Material.Paint, 0);
        car.Box("Grille", (low + high) * 0.5 + new Vec3(0, 0, -0.02), 0.07, high.Y - low.Y, 0.02, Material.Paint);
    }

    /// <summary>The rain gutter round the edge of the roof, and the strip along the top of the fenders.</summary>
    public static void Mouldings(CarBuild car)
    {
        var (d, skin, x) = (car.Design, car.Skin, car.Columns);
        if (d.Gutter is { } gutter && d.Top == "hard")
        {
            double lip = d.GutterLip;
            Station[] side = [.. skin.House.Select((h, j) => new Station((h[3] + h[4]) * 0.5, new Vec3(1, 0, j > 0 ? 0 : 0.8).Unit())).Where((_, j) => j == 0 || j == skin.House.Length - 1 || j % 2 == 0)];
            side[0] = side[0] with { Scale = (1 + lip) / 2 };
            Station[] half = [.. skin.Roof.Take(car.Columns.NoseCorner).Select(c => new Station(c[0] + new Vec3(0, -0.004, 0), Vec3.Ahead, lip)), .. side];
            car.Sweep("Body", [.. half.Skip(1).Reverse().Select(s => new Station(s.Point.OnSide(-1), s.Out.OnSide(-1), s.Scale)), .. half],
                [(-0.014, -0.01), (0.022, -0.012), (0.024, 0.002), (-0.014, 0.012)], gutter, 30);
        }
        if (!d.FenderTrim) return;
        foreach (int side in CarBuild.BothSides)
            foreach (var (from, to) in new[] { (4.6, (double)x.Screen), (x.RearPillar, x.TailEnd + 0.8) })
            {
                int n = Math.Max(3, (int)Math.Ceiling((to - from) / 2));
                car.Sweep("Body", [.. Enumerable.Range(0, n + 1).Select(i =>
                {
                    var q = skin.BandAt(Maths.Lerp(from, to, (double)i / n), 5.72, side);
                    return new Station(q.Point, (q.Normal with { Y = 0.3 }).Unit());
                })], [(-0.006, -0.009), (0.011, 0), (-0.006, 0.009)], Material.Trim, 0);
            }
    }

    /// <summary>Small things that make it a truck of its time: a lamp on each side of the cowl, the radiator's cap on the nose.</summary>
    public static void Trinkets(CarBuild car)
    {
        if (car.Detail.Parts < 2) return;
        var (d, skin, x) = (car.Design, car.Skin, car.Columns);
        double column = car.ColumnAt(x.NoseEnd, x.MiddlePillar, 4.9, skin.Band[x.FrontDoor][5].Z + 0.1);
        foreach (int side in CarBuild.BothSides)
        {
            var q = skin.BandAt(column, 4.9, side).Point;
            Vec3 At(double outwards, double ahead) => q + new Vec3(side * outwards, 0, ahead);
            car.Tube("Body", [At(0, -0.02), At(0.035, 0)], 0.012, Material.Trim, 4, caps: false);
            car.Tube("Body", [At(0.04, -0.035), At(0.04, 0.02)], [0.016, 0.036], Material.Chrome, 7);
            car.Tube("Body", [At(0.04, 0.019), At(0.04, 0.03)], [0.031, 0.02], Material.LightHead, 7);
        }
        if (d.Scoop != "none" || d.Blower != "none") return;
        var nose = skin.Band[0][6];
        car.Tube("Body", [nose + new Vec3(0, -0.02, 0.012), nose + new Vec3(0, 0.022, 0.012), nose + new Vec3(0, 0.034, 0.012)], [0.034, 0.036, 0.022], Material.Trim, 6);
    }

    // ---------------------------------------------------------------- under the nose

    /// <summary>What shows under a high nose: a live front axle on leaf springs.</summary>
    public static void FrontAxle(CarBuild car)
    {
        if (car.Detail.Parts == 0) return;
        var d = car.Design;
        double y = d.WheelRadius, w = Track(car) - d.TyreWidth + 0.02, z = car.Skin.Places.FrontAxle, top = Math.Max(y + 0.06, car.Skin.FloorY - 0.02);
        car.Tube("Body", [new(-w, y, z), new(w, y, z)], 0.045, Material.Underbody, 6);
        car.Box("Body", new(-0.14, y, z), 0.28, 0.28, 0.3, Material.Underbody, chamfer: 0.08);
        foreach (int side in CarBuild.BothSides) car.Tube("Body", [new(side * 0.36, top, z + 0.5), new(side * 0.36, y + 0.06, z), new(side * 0.36, top, z - 0.5)], 0.032, Material.Trim, 4);
    }

    /// <summary>A winch out in the open: a drum of rope between the ends of the frame, its gearbox beside it, and a bumper in two halves so the rope can run out between them.</summary>
    public static void Winch(CarBuild car, string part)
    {
        var d = car.Design;
        double y = Maths.Lerp(d.Clearance, d.BumperTop, 0.5), z = car.Skin.Places.Nose, half = Track(car) - 0.03;
        const double gap = 0.17;
        bool fine = car.Detail.Parts > 1;
        int segments = fine ? 12 : 7;
        foreach (int side in CarBuild.BothSides)
        {
            Station[] face =
            [
                new(new(side * gap, y, z + 0.4), Vec3.Ahead), new(new(side * (half - 0.1), y, z + 0.4), Vec3.Ahead), new(new(side * (half - 0.03), y, z + 0.375), new(side * 0.45, 0, 0.9)),
                new(new(side * half, y, z + 0.31), new(side * 0.9, 0, 0.45)), new(new(side * half, y, z + 0.2), new(side, 0, 0)),
            ];
            car.Sweep(part, car.Detail.Parts > 0 ? face : [face[0], face[2], face[4]], [(-0.03, -0.115), (-0.004, -0.115), (0, -0.1), (0, 0.1), (-0.012, 0.115), (-0.03, 0.115)],
                half - gap > 0.2 ? Material.Paint : Material.Trim, 38);
            car.Box(part, new(side * 0.34, y + 0.01, z + 0.16), 0.07, 0.13, 0.44, Material.Trim);
        }
        if (car.Detail.Parts == 0) return;

        double drumY = y + 0.17, drumZ = z + 0.17;
        Vec3 At(double x) => new(x, drumY, drumZ);
        foreach (double o in new[] { 0.12, -0.1 }) car.Box(part, new(0, y + 0.075, drumZ + o), 0.8, 0.035, 0.045, Material.Trim);
        car.Tube(part, [At(-0.2), At(0.2)], 0.08, Material.WoodPale, segments, caps: false);
        foreach (int side in CarBuild.BothSides) car.Tube(part, [At(side * 0.2), At(side * 0.225)], 0.115, Material.Trim, segments);
        car.Box(part, new(0.31, drumY + 0.005, drumZ), 0.15, 0.19, 0.2, Material.Mechanical, chamfer: 0.045);
        if (!fine) return;
        car.Tube(part, [At(0.38), At(0.45)], [0.05, 0.035], Material.Mechanical, 8);
        car.Box(part, new(-0.27, drumY - 0.02, drumZ), 0.07, 0.13, 0.15, Material.Trim, chamfer: 0.02);

        // the rope's end and its hook
        car.Tube(part, [new(0.03, drumY + 0.03, drumZ + 0.07), new(0.02, y + 0.12, z + 0.4), new(0, y + 0.02, z + 0.42)], 0.011, Material.WoodPale, 4);
        car.Tube(part, [new(0, y + 0.03, z + 0.42), new(0, y - 0.03, z + 0.45), new(0, y - 0.085, z + 0.425), new(0, y - 0.07, z + 0.375), new(0, y - 0.03, z + 0.375)],
            [0.012, 0.017, 0.018, 0.013, 0.006], Material.LightTail, 4);

        // the chain, looped from one frame end over the hook to the other
        const int links = 14;
        Vec3[] chain = [.. Enumerable.Range(0, links + 1).Select(i =>
        {
            double u = (double)i / links, fromMiddle = Math.Abs(2 * u - 1), sag = Math.Sin(fromMiddle * Math.PI) * 0.055;
            return new Vec3(Maths.Lerp(-0.33, 0.33, u), y + 0.1 - (1 - fromMiddle) * 0.1 - sag, z + 0.425);
        })];
        car.Tube(part, chain, [.. chain.Select((_, i) => i % 2 == 1 ? 0.019 : 0.008)], Material.Mechanical, 3);
    }
}
