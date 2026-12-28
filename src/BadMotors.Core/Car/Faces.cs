namespace BadMotors.Core;

/// <summary>
/// Grilles, lamps and air intakes with a shape of their own. The plain ones fill cells of the nose; these are drawn as seen from the front and laid over the paint, so any outline fits any nose.
/// Each is a dark sheet a few millimetres off the metal, a raised frame that makes it look sunk, and bars. Nothing is cut, so nothing can gape.
/// </summary>
internal static class Faces
{
    /// <summary>A place on the nose, seen from the front, for u (across) and v (up) from 0 to 1.</summary>
    private delegate (double X, double Y) Outline(double u, double v);

    /// <param name="Across">Cells of the sheet from side to side.</param>
    /// <param name="High">Cells of the sheet from bottom to top.</param>
    private sealed record Look(int Across, int High)
    {
        /// <summary>How far the whole thing stands off the nose.</summary>
        public double Lift { get; init; } = 0.005;
        public double FrameWidth { get; init; } = 0.022;
        public double FrameHeight { get; init; } = 0.024;
        /// <summary>Material of the frame, or null for none.</summary>
        public Material? Ring { get; init; } = Material.Chrome;
        public Material Fill { get; init; } = Material.Trim;
        public int BarsUp { get; init; }
        public int BarsAcross { get; init; }
        public Material Bar { get; init; } = Material.Chrome;
        public double BarHalf { get; init; } = 0.011;
        /// <summary>It lies on the shape that was drawn before it.</summary>
        public bool Over { get; init; }
        public string Part { get; init; } = "Grille";
    }

    // ---------------------------------------------------------------- what cars have

    /// <summary>Draws the grille if it's one of those with their own shape.</summary>
    public static bool Grille(CarBuild car)
    {
        var d = car.Design;
        double Y(double row) => car.Skin.BandAt(0, row).Point.Y;
        double lamps = car.Skin.BandAt(2, 3.5).Point.X; // where the lamps begin
        int bars = (int)Maths.Round(d.GrilleBars);
        var black = d.TrimMaterial;
        Outline Box(double half, double low, double high, double wider = 1) => (u, v) => ((2 * u - 1) * half * Maths.Lerp(1, wider, v), Maths.Lerp(low, high, v));

        switch (d.Grille)
        {
            case "horseshoe":
            {
                double low = Y(1.62), high = Y(5.6), half = Math.Min(lamps * 0.72, (high - low) * 0.46);
                static double Width(double v) => v < 0.35
                    ? Maths.Lerp(0.78, 1, Math.Sqrt(1 - Math.Pow(1 - v / 0.35, 2)))
                    : Math.Max(0.42, Math.Pow(1 - Math.Pow((v - 0.35) / 0.66, 2.6), 0.5));
                Draw(car, (u, v) => ((2 * u - 1) * half * Width(v), Maths.Lerp(low, high, v)),
                    new(4, 8) { FrameWidth = 0.03, FrameHeight = 0.03, BarsUp = 5, BarsAcross = 6, Bar = Material.Plastic, BarHalf = 0.005 });
                return true;
            }
            case "nostrils":
            {
                double low = Y(1.45), high = Y(4.9), half = Math.Min(lamps * 0.72, (high - low) * 0.72);
                foreach (int side in CarBuild.BothSides)
                    Draw(car, (u, v) =>
                    {
                        double cut = Math.Max(0, 1 - Math.Min(v, 1 - v) / 0.16) * 0.16; // corners cut off
                        return (side * Maths.Lerp(0.028 + cut * half * 0.4, half * Maths.Lerp(0.86, 1, v) - cut * half, u), Maths.Lerp(low, high, v));
                    }, new(3, 6) { FrameWidth = 0.018, FrameHeight = 0.026, Ring = black, BarsUp = Math.Min(8, bars + 3), Bar = Material.Plastic, BarHalf = 0.007 });
                car.GrilleStand = car.LastLift + 0.045; // the number plate hangs in front of these
                return true;
            }
            case "temple":
            {
                double low = Y(2.1), high = Y(5.75);
                Draw(car, Box(Math.Min(lamps * 0.8, (high - low) * 0.72), low, high), new(2, 3) { Lift = 0.03, FrameWidth = 0.032, FrameHeight = 0.022, BarsUp = 13, BarHalf = 0.008 });
                return true;
            }
            case "crate":
                Draw(car, Box(lamps * 0.9, Y(2.12), Y(4.85), 1.04), new(6, 3) { FrameWidth = 0.026, FrameHeight = 0.028, BarsUp = 9, BarsAcross = Math.Min(6, bars + 1), BarHalf = 0.007 });
                return true;
            case "gate":
                Draw(car, Box(lamps * 0.95, Y(2.15), Y(4.9)),
                    new(4, 2) { FrameWidth = 0.03, FrameHeight = 0.022, Ring = Material.Paint, BarsAcross = 3, Bar = black, BarHalf = Math.Min(0.026, (Y(4.9) - Y(2.15)) * 0.07) });
                return true;
            default:
                return false;
        }
    }

    /// <summary>`quads` is a row of small square lamps, `claws` a dark blade that climbs outwards with a bent light in it.</summary>
    public static void Lamp(CarBuild car, int side, string part)
    {
        var (d, skin) = (car.Design, car.Skin);
        double inner = skin.BandAt(2.05, 3.5).Point.X, outer = skin.BandAt(d.LampWrap != 0 ? 4.5 : 3.95, 3.5).Point.X;
        double bottom = skin.BandAt(2, 3).Point.Y, top = skin.BandAt(4, 4).Point.Y, height = top - bottom;
        double X(double u) => side * Maths.Lerp(inner, outer, u);
        var lens = new Look(1, 1) { Over = true, Ring = null, Fill = Material.LightHead, Part = part };
        if (d.Lamps == "quads")
        {
            int count = car.Detail.Parts > 0 ? 4 : 1;
            double middle = (bottom + top) / 2, half = Math.Max(0.022, height * 0.3), gap = car.Detail.Parts > 0 ? 0.1 : 0;
            Draw(car, (u, v) => (X(u), middle + (v - 0.5) * half * 2.7), new(4, 1) { FrameWidth = 0.008, FrameHeight = 0.008, Ring = Material.Trim, Part = part });
            for (int i = 0; i < count; i++)
            {
                int at = i;
                Draw(car, (u, v) => (X((at + gap + u * (1 - 2 * gap)) / count), middle + (v - 0.5) * half * 2), lens);
            }
            return;
        }
        double Low(double u) => Maths.Lerp(bottom - height * 0.35, top - height * 0.1, Math.Pow(u, 1.4));
        double High(double u) => Maths.Lerp(bottom + height * 0.4, top + height * 0.5, Math.Pow(u, 0.8));
        Draw(car, (u, v) => (X(u), Maths.Lerp(Low(u), High(u), v)), new(5, 1) { FrameWidth = 0.008, FrameHeight = 0.01, Ring = Material.Trim, Part = part });
        Draw(car, (u, v) => (X(0.06 + u * 0.88), Maths.Lerp(Low(0.06 + u * 0.88), High(0.06 + u * 0.88), 0.58 + v * 0.3)), lens with { Across = 4 });
        Draw(car, (u, v) => (X(Maths.Lerp(0.42, 0.62, u) - v * 0.07), Maths.Lerp(Low(0.52), High(0.52), 0.14 + v * 0.44)), lens);
    }

    /// <summary>Air intakes low in the corners of a moulded bumper, wide at the outside.</summary>
    public static void Intakes(CarBuild car, string part)
    {
        double X(double column) => car.Skin.BandAt(column, 1.5).Point.X;
        double Y(double row) => car.Skin.BandAt(3, row).Point.Y;
        double inner = X(2.25), outer = X(4.35), low = Y(1.06), high = Y(1.94);
        foreach (int side in CarBuild.BothSides)
            Draw(car, (u, v) => (side * Maths.Lerp(inner, outer, u), Maths.Lerp(Maths.Lerp(low, high, 0.05), Maths.Lerp(Maths.Lerp(low, high, 0.4), high, Math.Pow(u, 0.7)), v)),
                new(4, 2) { FrameWidth = 0.012, FrameHeight = 0.018, Ring = car.Design.Bumper == "body" ? Material.Paint : Material.Plastic, BarsAcross = 2, Bar = Material.Plastic, BarHalf = 0.007, Part = part });
    }

    // ---------------------------------------------------------------- how they're drawn

    /// <summary>The skin behind a point seen from the front.</summary>
    private static SurfacePoint Behind(CarBuild car, double x, double y)
    {
        var skin = car.Skin;
        double Row(double column)
        {
            double low = 0, high = 6;
            for (int k = 0; k < 16; k++)
            {
                double middle = (low + high) / 2;
                if (skin.BandAt(column, middle).Point.Y < y) low = middle; else high = middle;
            }
            return (low + high) / 2;
        }
        double from = 0, to = car.Columns.NoseEnd, outwards = Math.Abs(x);
        for (int k = 0; k < 16; k++)
        {
            double middle = (from + to) / 2;
            if (skin.BandAt(middle, Row(middle)).Point.X < outwards) from = middle; else to = middle;
        }
        double found = (from + to) / 2;
        return skin.BandAt(found, Row(found), x < 0 ? -1 : 1);
    }

    private static void Draw(CarBuild car, Outline shape, Look look)
    {
        var mesh = car.Mesh;
        bool fine = car.Detail.Parts > 1;
        int nu = fine ? look.Across : Math.Min(look.Across, 4), nv = fine ? look.High : Math.Min(look.High, 3);
        var made = new List<Face>();
        SurfacePoint On(double u, double v, double lift)
        {
            var (x, y) = shape(u, v);
            var q = Behind(car, x, y);
            return new(q.Point + q.Normal * lift, q.Normal);
        }
        Face? Put(int[] corners, Vec3 towards, Material material)
        {
            if (mesh.Add(corners, material, FaceTag.Plain) is not { } f) return null;
            if (Vec3.Dot(mesh.AreaNormal(f), towards) < 0) f.Flip();
            made.Add(f);
            return f;
        }

        double lift = look.Lift + Math.Min(0.05, Bulge(On, nu, nv));
        if (look.Over) lift = Math.Max(lift, car.LastLift + 0.007); else car.LastLift = lift;

        var grid = new (int Id, Vec3 Normal)[nu + 1, nv + 1];
        for (int i = 0; i <= nu; i++)
            for (int j = 0; j <= nv; j++)
            {
                var q = On((double)i / nu, (double)j / nv, lift);
                grid[i, j] = (mesh.Loose(q.Point), q.Normal);
            }
        var sheet = new List<Face?>();
        for (int i = 0; i < nu; i++)
            for (int j = 0; j < nv; j++) sheet.Add(Put([grid[i, j].Id, grid[i + 1, j].Id, grid[i + 1, j + 1].Id, grid[i, j + 1].Id], grid[i, j].Normal, look.Fill));
        mesh.Shade([.. sheet.OfType<Face>()], 40);

        if (car.Detail.Parts > 0 && look.Ring is { } ring) DrawFrame(ring);
        if (fine)
        {
            for (int i = 1; i <= look.BarsUp; i++)
            {
                double u = i / (look.BarsUp + 1.0);
                Bar(t => On(u, t, lift), Vec3.Right, look.BarsUp > 9 ? 2 : nv);
            }
            for (int i = 1; i <= look.BarsAcross; i++)
            {
                double v = i / (look.BarsAcross + 1.0);
                Bar(t => On(t, v, lift), Vec3.Up, nu);
            }
        }
        CarBuild.Claim(made, look.Part);

        // An outer wall, a face and an inner wall round the edge of the sheet.
        void DrawFrame(Material material)
        {
            SurfacePoint[] edge =
            [
                .. Enumerable.Range(0, nu).Select(i => On((double)i / nu, 0, 0)), .. Enumerable.Range(0, nv).Select(j => On(1, (double)j / nv, 0)),
                .. Enumerable.Range(0, nu).Select(i => On(1 - (double)i / nu, 1, 0)), .. Enumerable.Range(0, nv).Select(j => On(0, 1 - (double)j / nv, 0)),
            ];
            int n = edge.Length;
            var middle = edge.Aggregate(Vec3.Zero, (sum, e) => sum + e.Point) * (1.0 / n);
            Vec3[] outwards = [.. edge.Select((e, i) =>
            {
                Vec3 Side(Vec3 along) => Vec3.Cross(along, e.Normal).Unit();
                Vec3 before = Side((e.Point - edge[(i + n - 1) % n].Point).Unit()), after = Side((edge[(i + 1) % n].Point - e.Point).Unit()), both = before + after;
                return both.Length < 1e-4 ? after : both.Unit() * Math.Min(1.5, 1 / Math.Max(0.5, Vec3.Dot(both.Unit(), after)));
            })];
            int way = Vec3.Dot(outwards[0], edge[0].Point - middle) < 0 ? -1 : 1;
            (double Out, double High)[] profile = [(look.FrameWidth, -0.006), (look.FrameWidth * 0.8, lift + look.FrameHeight), (0, lift + look.FrameHeight), (-0.003, lift)];
            int[][] ids = [.. edge.Select((e, i) => profile.Select(p => mesh.Loose(e.Point + (outwards[i] * (p.Out * way) + e.Normal * p.High))).ToArray())];
            var faces = new List<Face?>();
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                var o = outwards[i] * way;
                foreach (var (r, towards) in new[] { (0, o), (1, edge[i].Normal), (2, -o) }) faces.Add(Put([ids[i][r], ids[j][r], ids[j][r + 1], ids[i][r + 1]], towards, material));
            }
            mesh.Shade([.. faces.OfType<Face>()], 38);
        }

        // A bar is a little roof of two faces.
        void Bar(Func<double, SurfacePoint> at, Vec3 side, int steps)
        {
            int[][] line = [.. Enumerable.Range(0, steps + 1).Select(i =>
            {
                var q = at((double)i / steps);
                return new[] { mesh.Loose(q.Point + (side * -look.BarHalf + q.Normal * 0)), mesh.Loose(q.Point + q.Normal * 0.012), mesh.Loose(q.Point + side * look.BarHalf) };
            })];
            var normal = at(0.5).Normal;
            for (int i = 0; i < steps; i++)
                foreach (int r in new[] { 0, 1 }) Put([line[i][r], line[i + 1][r], line[i + 1][r + 1], line[i][r + 1]], normal + side * (r == 1 ? 0.5 : -0.5), look.Bar);
        }
    }

    /// <summary>On a round nose the skin rises between the corners of a flat sheet. This is how far, at most.</summary>
    private static double Bulge(Func<double, double, double, SurfacePoint> on, int nu, int nv)
    {
        var foot = new Vec3[nu + 1, nv + 1];
        for (int i = 0; i <= nu; i++)
            for (int j = 0; j <= nv; j++) foot[i, j] = on((double)i / nu, (double)j / nv, 0).Point;
        double most = 0;
        for (int i = 0; i < nu; i++)
            for (int j = 0; j < nv; j++)
            {
                Vec3[] c = [foot[i, j], foot[i + 1, j], foot[i + 1, j + 1], foot[i, j + 1]];
                foreach (var (a, b, u, v) in new[] { (0, 2, 0.5, 0.5), (1, 3, 0.5, 0.5), (0, 1, 0.5, 0.0), (0, 3, 0.0, 0.5) })
                {
                    var q = on((i + u) / nu, (j + v) / nv, 0);
                    most = Math.Max(most, Vec3.Dot(q.Point - (c[a] + c[b]) * 0.5, q.Normal));
                }
            }
        return most;
    }
}
