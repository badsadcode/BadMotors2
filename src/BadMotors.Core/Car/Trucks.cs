namespace BadMotors.Core;

/// <summary>The bed of a truck: width, height of the floor and of the sides, where it begins and ends, and the height of the frame under it.</summary>
internal readonly record struct BedPlace(double Width, double Y, double Sides, double Front, double Back, double Rail)
{
    public double Length => Front - Back;
    public double Middle => (Front + Back) / 2;
}

/// <summary>Where the tail lamps go when the body behind the cab covers their usual place.</summary>
internal sealed record LampPlace(string Part, double Y, double Z);

/// <summary>Trucks: only the cab of the body is kept. Behind it come a frame, axles, and one of many bodies.</summary>
internal static class Trucks
{
    private const string Body = "Body";

    // ---------------------------------------------------------------- the cab

    /// <summary>Everything behind the cab goes, and the cab gets a back wall. This has to happen before anything is cut.</summary>
    public static void KeepCab(CarBuild car)
    {
        var (skin, x) = (car.Skin, car.Columns);
        bool Gone(Face f) => (f.Tag.Patch is Patch.Band or Patch.Under && f.Tag.I >= x.RearPillar) || f.Tag.Patch == Patch.Deck;
        car.Mesh.Faces.RemoveAll(Gone);
        skin.Faces.RemoveAll(Gone);

        // The wall stands a little behind the cut, so that it never lies in one plane with the cabin's own bulkhead.
        static Vec3 Behind(Vec3 p) => p with { Z = p.Z - 0.025 };
        var tag = new FaceTag(Chart: Chart.Rear);
        Vec3[] edge = skin.Band[x.RearPillar], foot = [.. skin.Deck.Select(q => q[0])]; // the foot of the rear screen, from the middle out: slightly crowned
        var made = new List<Face?>();
        for (int r = 0; r + 1 < edge.Length; r++)
        {
            Vec3 a = Behind(edge[r]), b = Behind(edge[r + 1]);
            made.Add(car.AddFacing([a, b, b.OnSide(-1), a.OnSide(-1)], Material.Paint, -Vec3.Ahead, tag));
        }
        made.Add(car.AddFacing([.. foot.Reverse().Select(Behind), .. foot.Skip(1).Select(p => Behind(p).OnSide(-1))], Material.Paint, -Vec3.Ahead, tag));

        void Rim(Vec3 a, Vec3 b, int side)
        {
            bool top = a.X < 0.9 * edge[2].X || a.Y > edge[5].Y;
            made.Add(car.AddFacing([.. new[] { a, b, Behind(b), Behind(a) }.Select(p => p.OnSide(side))], Material.Paint, new(side, top ? 1 : 0, 0), tag));
        }
        foreach (int side in CarBuild.BothSides)
        {
            for (int r = 0; r + 1 < edge.Length; r++) Rim(edge[r], edge[r + 1], side);
            for (int i = 0; i + 1 < foot.Length; i++) Rim(foot[i], foot[i + 1], side);
        }
        CarBuild.Claim(made.OfType<Face>(), Body);
    }

    /// <summary>What sets one cab apart from the next: ribs or a black panel under the windscreen, a sun visor, wipers.</summary>
    public static void Face(CarBuild car)
    {
        var (d, skin) = (car.Design, car.Skin);
        bool fine = car.Detail.Parts > 1;
        if (car.Detail.Parts == 0) return;

        void Strip(double row, int to, (double, double)[] profile, Material material)
        {
            Station[] path = [.. Enumerable.Range(-to, to * 2 + 1).Select(c =>
            {
                var q = skin.BandAt(Math.Abs(c), row, c < 0 ? -1 : 1);
                return new Station(q.Point, (q.Normal with { Y = 0 }).Unit());
            })];
            car.Sweep("Grille", path, profile, material, 0);
        }
        if (d.Front == "ribs" && fine)
            for (int i = 0; i < 4; i++) Strip(Maths.Lerp(4.2, 4.95, i / 3.0), 3, [(-0.01, -0.022), (0.012, -0.014), (0.012, 0.014), (-0.01, 0.022)], Material.Paint);
        if (d.Front == "panel")
        {
            car.Sink(car.Pick(t => t.Patch == Patch.Band && t.I < 4 && t.J == 4), 0.03, 0.012, Material.Trim, Material.Trim, "Grille");
            if (fine) Strip(4.5, 1, [(-0.02, -0.014), (0.012, -0.014), (0.012, 0.014), (-0.02, 0.014)], d.TrimMaterial == Material.Chrome ? Material.Chrome : Material.Rim);
        }

        Vec3[] top = [.. skin.Roof.Select(c => c[0])], foot = [.. skin.Hood.Select(c => c[^1])]; // upper and lower edge of the windscreen
        if (d.Visor == "visor")
        {
            var line = top[..^1];
            Vec3[] across = [.. line.Skip(1).Reverse().Select(p => p.OnSide(-1)), .. line];
            car.Sweep(car.AddNode(new("Visor", Body, Vec3.Zero) { Part = "visor" }), [.. across.Select(p => new Station(p, Vec3.Ahead, 1 - 0.25 * Math.Pow(Math.Abs(p.X / top[^1].X), 3)))],
                [(-0.05, 0.012), (0.02, 0.036), (0.3, -0.05), (0.29, -0.068), (0.02, 0.014), (-0.05, -0.01)], Material.Trim, 30);
        }
        if (fine) Wipers(car, foot, top);
    }

    private static void Wipers(CarBuild car, Vec3[] foot, Vec3[] top)
    {
        var d = car.Design;
        static Vec3 At(Vec3[] line, double x)
        {
            int i = 0;
            while (i < line.Length - 2 && line[i + 1].X < Math.Abs(x)) i++;
            double t = Maths.Clamp((Math.Abs(x) - line[i].X) / (line[i + 1].X - line[i].X), 0, 1);
            return Vec3.Mix(line[i], line[i + 1], t) with { X = x };
        }
        Vec3 On(double x, double up) // a point just in front of the glass; on an old truck the wipers hang from the top
        {
            double v = d.RoundWings ? 0.84 - up * 1.3 : up;
            return Vec3.Mix(At(foot, x), At(top, x), v) + new Vec3(0, 0, 0.03 + d.ScreenCurve * 4 * v * (1 - v));
        }
        double w = foot[^1].X;
        string part = car.AddNode(new("Wipers", Body, Vec3.Zero) { Part = "wiper" });
        foreach (double x in new[] { 0.52, -0.16 })
        {
            car.Tube(part, [On(x * w, 0.03), On((x - 0.2) * w, 0.17)], 0.009, Material.Trim, 4);
            car.Tube(part, [On((x + 0.02) * w, 0.1), On((x - 0.42) * w, 0.23)], 0.008, Material.Rubber, 4);
        }
    }

    // ---------------------------------------------------------------- behind the cab

    /// <summary>Frame, axles, body and tail.</summary>
    public static void FitBody(CarBuild car)
    {
        var (d, skin, z) = (car.Design, car.Skin, car.Skin.Places);
        bool fine = car.Detail.Parts > 1, old = d.RoundWings;
        double cabBack = Math.Min(skin.Band[car.Columns.RearPillar].Min(p => p.Z), skin.Deck[0][0].Z) - 0.07;
        double y = old ? Vintage.BedY(d) : d.LoadY;
        var bed = new BedPlace(old ? Vintage.BedWidth(car) : d.LoadW ?? d.Width, y, d.LoadH, cabBack - BigRig.SleeperLength(d) - (d.Stack != "none" || d.Gear != "none" ? 0.34 : 0), z.Tail + 0.02, Math.Max(d.Clearance + 0.12, y - 0.2));

        double frameEnd = d.Load == "slide" ? SlideBed.FrameEnd(bed) : bed.Back;
        foreach (int side in CarBuild.BothSides) car.Box(Body, new(side * 0.4, bed.Rail, (bed.Front + 0.5 + frameEnd) / 2), 0.09, 0.18, bed.Front + 0.5 - frameEnd, Material.Underbody);
        foreach (double axle in d.Axles > 1 ? [z.RearAxle, Wheels.MiddleAxle(car)] : new[] { z.RearAxle })
        {
            car.Box(Body, new(0, d.WheelRadius, axle), old ? bed.Width + 0.1 : bed.Width - 0.6, 0.12, 0.12, Material.Underbody);
            if (fine) car.Box(Body, new(0, d.WheelRadius, axle), 0.32, 0.3, 0.34, Material.Underbody, chamfer: 0.09);
        }
        if (car.Detail.Parts > 0)
        {
            TruckGear.UnderBed(car, d.Load == "fifth" ? bed with { Front = cabBack } : bed); // tanks go under a sleeper too
            TruckGear.BehindCab(car, bed);
            if (d.Dress is not null) BigRig.Dress(car);
        }

        LampPlace? lamps = null;
        switch (d.Load)
        {
            case "dump": WorkBodies.Tipper(car, bed); break;
            case "mixer": WorkBodies.Mixer(car, bed); break;
            case "crane": WorkBodies.Crane(car, bed); break;
            case "press": lamps = new RefuseBody(car, bed).Build(); break;
            case "ladder": lamps = new FireLadder(car, bed).Build(); break;
            case "rockets": RocketRack.Build(car, bed); break;
            case "home": lamps = Motorhome.Build(car, bed); break;
            case "fifth": lamps = BigRig.Build(car, bed, cabBack); break;
            case "slide": lamps = SlideBed.Build(car, bed); break;
            default: PlainBodies.Build(car, bed); break;
        }
        FitTail(car, bed, lamps ?? new(Body, y - 0.16, bed.Back), frameEnd);
        car.AddFixed("RearWindow");
    }

    /// <summary>Lamps, plate, mud flaps and bumper hang under the tail.</summary>
    private static void FitTail(CarBuild car, BedPlace bed, LampPlace lamps, double frameEnd)
    {
        var d = car.Design;
        var (w, y, back) = (bed.Width, bed.Y, bed.Back);
        bool fine = car.Detail.Parts > 1, slides = d.Load == "slide";
        foreach (int side in CarBuild.BothSides)
        {
            string part = car.AddNode(new($"Taillight_{CarBuild.Letter(side)}", lamps.Part, Vec3.Zero) { Light = "tail" });
            if (d.RoundWings && car.Detail.Parts > 0) // one small round lamp on a stalk
            {
                Vec3 At(double z) => new(side * (w / 2 - 0.1), y - 0.17, back + z);
                car.Tube(part, [At(0.06), At(0.01), At(-0.035)], [0.022, 0.05, 0.056], Material.Paint, fine ? 9 : 6);
                car.Tube(part, [At(-0.03), At(-0.045), At(-0.055)], [0.046, 0.044, 0.026], Material.LightTail, fine ? 9 : 6);
                continue;
            }
            double x = side * (w / 2 - 0.24);
            car.Box(part, new(x, lamps.Y, lamps.Z + 0.03), 0.3, 0.13, 0.05, Material.Trim);
            car.Box(part, new(x + side * 0.05, lamps.Y, lamps.Z), 0.15, 0.09, 0.03, Material.LightTail);
            car.Box(part, new(x - side * 0.08, lamps.Y, lamps.Z), 0.08, 0.09, 0.03, Material.LightIndicator);
            if (car.Detail.Parts > 0) car.Box(Body, new(side * (w / 2 - 0.1 - d.TyreWidth / 2), y - 0.32, car.Skin.Places.RearAxle - d.WheelRadius - 0.1), d.TyreWidth + 0.06, 0.5, 0.015, Material.Rubber);
        }
        car.Box(car.AddFixed("Bumper_Rear"), new(0, bed.Rail - (slides ? 0.3 : 0.02), frameEnd + 0.02), w * 0.55, 0.14, 0.07, Material.Trim);
        if (fine) car.Box(Body, new(0, y - (slides ? 0.32 : 0.13), frameEnd - 0.005), 0.44, 0.11, 0.012, Material.Plate);
    }
}
