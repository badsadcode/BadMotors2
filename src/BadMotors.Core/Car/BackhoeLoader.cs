namespace BadMotors.Core;

/// <summary>A tractor with a wide bucket on two arms in front, a digging arm on a post behind, and two feet to stand on.</summary>
internal sealed class BackhoeLoader(BodyKit kit) : TractorKit(kit)
{
    private const string Lift = "Lift", Bucket = "Bucket", Post = "Swing", Boom = "Boom", Stick = "Stick", Shovel = "Scoop";
    private const int Beats = 12;

    /// <summary>The loader works in the first beats of the day, the digging arm in the later ones.</summary>
    private static double[] Early(params double[] beats) => [.. beats, .. new double[Beats - beats.Length]];
    private static double[] Late(params double[] beats) => Early([0, 0, 0, 0, 0, .. beats]);

    /// <summary>One length of the arm in the side view: from `From`, `Length` long, and the way across it.</summary>
    private readonly record struct Limb(Side From, double Length, Side Along, Side Across)
    {
        public static Limb Between(Side a, Side b)
        {
            double length = Maths.Hypot(b.Z - a.Z, b.Y - a.Y);
            var along = new Side((b.Z - a.Z) / length, (b.Y - a.Y) / length);
            return new(a, length, along, new(along.Y, -along.Z));
        }
        public Side At(double distance, double off) => Go(From, Along, distance, Across, off);
    }

    public Drawn Draw()
    {
        int open = DrawChassis(Early(), Early());
        double front = DrawLoader();
        DrawDigger(front);
        DrawFeet();
        return Finish(RoundTo(8200 * (D.Width / 2.3) * (D.Wheelbase / 2.3), 100), open);
    }

    /// <returns>How far the loader reaches ahead.</returns>
    private double DrawLoader()
    {
        double across = Math.Min(HalfHood + 0.16, Half - 0.4);
        Side hub = new(0.34, Hood + 0.06), wrist = new(Axle + FrontRadius + 0.42, 0.36), arm = new(wrist.Z - hub.Z, wrist.Y - hub.Y);
        double length = Maths.Hypot(arm.Z, arm.Y);
        Side At(double t, double up = 0) => new(hub.Z + arm.Z * t - arm.Y / length * up, hub.Y + arm.Y * t + arm.Z / length * up);

        Side liftFoot = new(0.52, Low + 0.08), liftHead = At(0.46, -0.02), tipFoot = At(0.42, 0.3), tipHead = new(wrist.Z - 0.06, wrist.Y + 0.34);
        var lift = BodyKit.FitRange(liftFoot, liftHead, hub, -1.15, 0.03);
        var tip = BodyKit.FitRange(tipFoot, tipHead, wrist, -0.5, 1.5);
        Turning(Lift, Body, hub, lift, Early(0, 0, lift.Min * 0.8, lift.Min * 0.8, lift.Min * 0.3), "arm");
        Turning(Bucket, Lift, wrist, tip, Early(0, tip.Min, tip.Min - lift.Min * 0.5, tip.Max, -lift.Min * 0.3));
        foreach (var (side, letter) in Sides)
        {
            double x = side * across;
            Kit.Beam(Lift, [.. new[] { (-0.03, 0.0, 0.07), (0.42, 0.16, 0.13), (0.72, 0.13, 0.1), (1.02, 0, 0.06) }.Select(s => new BeamStation(At(s.Item1, s.Item2 + s.Item3), At(s.Item1, s.Item2 - s.Item3), 0.04))], Material.Paint, x);
            Kit.Plate(Body, [new(hub.Z - 0.12, Low), new(hub.Z + 0.3, Low), new(hub.Z + 0.12, hub.Y + 0.1), new(hub.Z - 0.1, hub.Y + 0.1)], side * (across - 0.09), side * (across - 0.05), Material.Paint2);
            Kit.Pin(Body, hub, 0.08, 0.045, Material.Mechanical, x);
            Kit.Box(Body, new(side * (across - 0.2), Low + 0.1, hub.Z + 0.1), 0.32, 0.14, 0.2, Material.Trim);
            Kit.Ram($"Lift_{letter}", Body, liftFoot, Lift, liftHead, hub, lift, side * (across + 0.075), 0.042);
            Kit.Ram($"Bucket_{letter}", Lift, tipFoot, Bucket, tipHead, wrist, tip, x, 0.036);
        }
        Kit.Tube(Lift, [At(0.8, 0.12).At(-across), At(0.8, 0.12).At(across)], 0.055, Material.Paint, 10);

        double half = Math.Max(D.Bucket!.Value / 2, Half * 0.8);
        Side[] outline = [.. new[] { (0.12, 0.52), (-0.02, 0.4), (-0.08, 0.12), (-0.04, -0.16), (0.1, -0.33), (0.72, -0.345) }.Select(p => new Side(wrist.Z + 0.15 + p.Item1, wrist.Y + p.Item2))];
        Scoop(Bucket, outline, new(wrist.Z + 0.45, wrist.Y), half, new(0.99, -0.03), (int)Maths.Round(half * 7));
        foreach (double x in new[] { -across, across })
            foreach (int e in new[] { -1, 1 })
                Kit.Plate(Bucket, [new(wrist.Z - 0.07, wrist.Y - 0.07), new(tipHead.Z - 0.06, tipHead.Y + 0.05), new(wrist.Z + 0.14, wrist.Y + 0.4), new(wrist.Z + 0.16, wrist.Y - 0.1)], x + e * 0.045, x + e * 0.07, Material.Paint2);
        return wrist.Z + 1.14;
    }

    /// <summary>From the foot up to the elbow and down to the wrist. The post swings it to the left and right.</summary>
    private void DrawDigger(double front)
    {
        double z = Rear - 0.18, size = 0.62;
        Kit.AddNode(new(Post, Body, new(0, Low, z)) { Part = "swing", Joint = new(Vec3.Up, -1.3, 1.3), Cycle = Late(0, 0, 0, 0, 0.9, 0.9, 0) });
        var foot = new Side(z - 0.14, Low + 0.2);
        double reach = Math.Max(1.35, D.Length - front + foot.Z - 0.36), arm = D.Arm!.Value;
        var elbow = new Side(foot.Z - reach * 0.38, Math.Max(Top - 0.12, 2.2));
        var wrist = new Side(foot.Z - reach, Math.Max(0.72, elbow.Y - Math.Sqrt(Math.Max(0.6, arm * arm - Math.Pow(reach * 0.62, 2)))));
        Limb boom = Limb.Between(foot, elbow), stick = Limb.Between(elbow, wrist);

        Kit.Slab(Body, (-Between + 0.05, Between - 0.05), (Low - 0.12, Low + 0.2), (Rear - 0.12, Rear + 0.1), Material.Paint2);
        Kit.Tube(Body, [new(0, Low - 0.16, z), new(0, Low + 0.3, z)], 0.1, Material.Mechanical, 12);
        foreach (int side in CarBuild.BothSides)
            Kit.Plate(Post, [new(z + 0.1, Low - 0.1), new(z + 0.1, Low + 0.36), new(foot.Z - 0.1, foot.Y + 0.12), new(foot.Z - 0.1, foot.Y - 0.12)], side * 0.13, side * 0.18, Material.Paint2);
        Kit.Pin(Post, foot, 0.21, 0.05);

        Side boomFoot = new(z + 0.02, foot.Y + 0.3), boomHead = boom.At(boom.Length * 0.5, 0.02), saddle = boom.At(boom.Length * 0.36, 0.2), ear = stick.At(-0.34, 0.04);
        Side bracket = stick.At(stick.Length * 0.16, -0.2), lever = new(wrist.Z - 0.24 * size * 1.4, wrist.Y + 0.1);
        var a = BodyKit.FitRange(boomFoot, boomHead, foot, -0.7, 0.12);
        var b = BodyKit.FitRange(saddle, ear, elbow, -0.35, 0.75);
        var c = BodyKit.FitRange(bracket, lever, wrist, -1.1, 0.9);
        Turning(Boom, Post, foot, a, Late(a.Min * 0.55, a.Min * 0.7, a.Min * 0.3, a.Min * 0.2, a.Min * 0.3, a.Min * 0.3));
        Turning(Stick, Boom, elbow, b, Late(b.Max * 0.8, b.Max * 0.5, b.Min * 0.5, b.Min * 0.3, b.Max * 0.6, b.Max * 0.6));
        Turning(Shovel, Stick, wrist, c, Late(0.5, 0.2, c.Min * 0.6, c.Min * 0.7, c.Min * 0.7, 0.9));

        BeamStation Across(Limb limb, double distance, double off, double half, double wide) => new(limb.At(distance, off + half), limb.At(distance, off - half), wide);
        Kit.Beam(Boom, [.. new[] { (-0.06, 0.0, 0.08), (0.3, 0.03, 0.14), (0.6, 0.03, 0.13), (1.02, 0, 0.08) }.Select(s => Across(boom, s.Item1 * boom.Length, s.Item2, s.Item3, 0.1))], Material.Paint);
        Kit.Beam(Stick, [.. new[] { (-0.4, 0.04, 0.05), (0, 0, 0.13), (stick.Length * 0.35, 0, 0.12), (stick.Length + 0.05, 0, 0.06) }.Select(s => Across(stick, s.Item1, s.Item2, s.Item3, 0.075))], Material.Paint);
        Kit.Pin(Boom, elbow, 0.13, 0.045);

        Side[] outline = [.. new[] { (-0.2, -0.14), (0.14, -0.1), (0.42, -0.25), (0.55, -0.52), (0.5, -0.8), (0.28, -1.01), (-0.06, -1.07), (-0.42, -1.03) }.Select(p => new Side(wrist.Z - p.Item1 * size, wrist.Y + p.Item2 * size))];
        Scoop(Shovel, outline, new(wrist.Z - 0.1 * size, wrist.Y - 0.6 * size), Math.Min(0.34, Between * 0.5), new(0.99, -0.12), 4);
        foreach (int side in CarBuild.BothSides)
            Kit.Plate(Shovel,
            [
                new(wrist.Z + 0.08, wrist.Y + 0.07), new(wrist.Z, wrist.Y + 0.09), new(lever.Z - 0.05, lever.Y + 0.05), new(lever.Z - 0.06, lever.Y - 0.06),
                new(wrist.Z - 0.25 * size, wrist.Y - 0.17), new(wrist.Z + 0.1, wrist.Y - 0.1),
            ], side * 0.09, side * 0.12, Material.Paint2);
        Kit.Pin(Stick, wrist, 0.13, 0.04);

        foreach (var (side, letter) in Sides) Kit.Ram($"Boom_{letter}", Post, boomFoot, Boom, boomHead, foot, a, side * 0.145, 0.04);
        Kit.Ram("Stick", Boom, saddle, Stick, ear, elbow, b, 0, 0.042);
        Kit.Ram("Scoop", Stick, bracket, Shovel, lever, wrist, c, 0, 0.036);
        double l = boom.Length, k = stick.Length;
        foreach (int side in CarBuild.BothSides) // what the rams are pinned to
        {
            Kit.Plate(Boom, [boom.At(l * 0.3, 0.1), boom.At(l * 0.33, 0.24), boom.At(l * 0.39, 0.24), boom.At(l * 0.44, 0.1)], side * 0.05, side * 0.075, Material.Paint);
            Kit.Plate(Stick, [stick.At(k * 0.08, -0.08), stick.At(k * 0.13, -0.24), stick.At(k * 0.19, -0.24), stick.At(k * 0.26, -0.08)], side * 0.045, side * 0.07, Material.Paint);
        }
    }

    /// <summary>They go down before the arm starts to dig.</summary>
    private void DrawFeet()
    {
        const double foot = 0.34;
        foreach (var (side, letter) in Sides)
        {
            double x = side * (Between - 0.02), z = Rear - 0.02;
            string jack = Kit.AddNode(new($"Jack_{letter}", Body, new(x, foot, z)) { Part = "jack", Joint = new(Vec3.Up, -foot, 0, Slides: true), Cycle = Late(-foot, -foot, -foot, -foot, -foot, -foot) });
            Kit.Slab(Body, (x - 0.07, x + 0.07), (Low - 0.14, Floor + 0.1), (z - 0.07, z + 0.07), Material.Paint2);
            Kit.Box(jack, new(x, (foot + Low) / 2, z), 0.09, Low - foot + 0.12, 0.09, Material.Mechanical);
            Kit.Box(jack, new(x, foot + 0.025, z), 0.3, 0.05, 0.34, Material.Mechanical);
        }
    }
}
