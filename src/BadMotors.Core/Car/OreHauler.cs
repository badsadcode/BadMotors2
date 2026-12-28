namespace BadMotors.Core;

/// <summary>A hauler for mines on other worlds: six wheels as high as a man, a cab with airtight windows, and a hopper that tips.</summary>
internal sealed class OreHauler(BodyKit kit) : FutureKit(kit)
{
    /// <summary>Where the axles are, on one of the usual size.</summary>
    private static readonly double[] Axles = [5.3, -1.6, -4.9];

    private double _wheel, _tyre, _deck;

    public Drawn Draw()
    {
        (_wheel, _tyre) = (Math.Min(D.WheelRadius, 0.078 * D.Length), 1.1 * B);
        _deck = 2.0 * H;
        DrawChassis();
        foreach (var (side, letter) in Sides) DrawSide(side, letter);
        DrawCab();
        DrawHopper();
        double x = Half - _tyre / 2;
        return new(new("road", Maths.Round(90 * D.Length * D.Width * D.Height / 500) * 500) { Gauge = Maths.Fixed(2 * x, 3), Wheelbase = Maths.Fixed((Axles[0] - (Axles[1] + Axles[2]) / 2) * S, 3) });
    }

    private void DrawChassis()
    {
        foreach (int side in CarBuild.BothSides) Kit.Box(Body, new(side * 0.75 * B, _deck - 0.35 * H, -0.2 * S), 0.3 * B, 0.55 * H, 13.6 * S, Material.Paint2, 0.05);
        foreach (double z in new[] { 6.2, 3.2, 0.6, -3.2, -6.8 }) Kit.Box(Body, new(0, _deck - 0.35 * H, z * S), 1.4 * B, 0.4 * H, 0.35 * S, Material.Mechanical);
        foreach (double z in Axles)
        {
            Kit.Tube(Body, [new(-(Half - _tyre), _wheel, z * S), new(Half - _tyre, _wheel, z * S)], 0.2 * U, Material.Mechanical, 12);
            Kit.Box(Body, new(0, _wheel, z * S), 0.7 * B, 0.62 * U, 0.7 * S, Material.Mechanical, 0.12);
        }
        Kit.Box(Body, new(0, _deck - 0.5 * H, 7.15 * S), 3.9 * B, 0.7 * H, 0.45 * S, Material.Paint2, 0.12); // bumper
    }

    private void DrawSide(int side, char letter)
    {
        double x = side * (Half - _tyre / 2);
        for (int i = 0; i < Axles.Length; i++)
        {
            FatWheel($"{(i == 0 ? "F" : i == 1 ? "M" : "R")}{letter}", side, new(x, _wheel, Axles[i] * S), _wheel, _tyre, i, i == 0 ? 0.5 : 0);
            foreach (double q in new[] { -0.55, 0.55 }) Kit.Tube(Body, [new(side * 0.85 * B, _deck - 0.3 * H, (Axles[i] + q) * S), new(side * (Half - _tyre - 0.12), _wheel, Axles[i] * S)], 0.09 * U, Material.Mechanical, 8);
        }
        Kit.Mudguard(Body, new(Axles[0] * S, _wheel), _wheel + 0.2, 0.07, BodyKit.Spread(0.35, Math.PI - 0.2, 7), _tyre * 0.52, Material.Paint, x);

        // tanks between the wheels
        double tank = side * (Half - 0.75 * B);
        Kit.Tube(Body, [new(tank, 1.45 * H, 3.6 * S), new(tank, 1.45 * H, 3.45 * S), new(tank, 1.45 * H, 0.55 * S), new(tank, 1.45 * H, 0.4 * S)], [0.3 * U, 0.52 * U, 0.52 * U, 0.3 * U], side > 0 ? Material.Plate : Material.Gilt, 18);
        Kit.Box(Body, new(side * 1.45 * B, 1.7 * H, 2 * S), 1.2 * B, 0.12, 2.2 * S, Material.Mechanical);

        Lamp($"Headlight_{letter}", Body, new(side * 1.5 * B, _deck - 0.45 * H, 7.38 * S), 0.17 * U, 1);
        TailBlock(letter, Body, new(side * 0.75 * B, _deck - 0.3 * H, -7.02 * S), new(side * 0.75 * B, _deck - 0.3 * H, -7.03 * S));
        if (!Near) return;
        foreach (double z in new[] { 1.1, 2.9 }) Kit.Tube(Body, [new(tank, 1.45 * H, z * S), new(tank, 1.45 * H, (z + 0.12) * S)], 0.545 * U, Material.Mechanical, 18);
        if (Detailed) Kit.Box(Body, new(side * 1.0 * B, _deck - 0.5 * H, 7.4 * S), 0.35 * B, 0.5 * H, 0.05, Material.Trim);
    }

    // ---------------------------------------------------------------- cab

    private void DrawCab()
    {
        HalfSection[] cab =
        [
            Half2(7.1, 1, 2.0, 2.95, (1.2, 2.0), (1.42, 2.2), (1.42, 2.75), (1.2, 2.95)),
            Half2(6.85, 1, 1.95, 3.05, (1.35, 1.95), (1.62, 2.2), (1.62, 2.8), (1.4, 3.05)),
            Half2(6.25, 1, 1.95, 4.35, (1.35, 1.95), (1.62, 2.2), (1.62, 3.0), (1.25, 4.35)),
            Half2(5.9, 1, 1.95, 4.5, (1.35, 1.95), (1.62, 2.2), (1.62, 3.05), (1.2, 4.5)),
            Half2(4.55, 1, 1.95, 4.5, (1.35, 1.95), (1.62, 2.2), (1.62, 3.05), (1.2, 4.5)),
        ];
        Skin(Body, cab, (i, j) => i == 1 && j >= 3 ? Material.GlassDark : i == 3 && j == 3 ? Material.GlassDark : j < 2 ? Material.Paint2 : Material.Paint, crease: 18);
        Kit.AddPlace(new(Body, At(0.6, 2.2, 5.3), "driver"));
        Kit.AddPlace(new(Body, At(-0.6, 2.2, 5.3), "passenger"));
        foreach (int side in CarBuild.BothSides)
        {
            if (!Near) break;
            Vec3 Post(int i, int j) => cab[i].Points[j].OnSide(side);
            foreach (var (from, to) in new[] { (Post(1, 4), Post(2, 4)), (Post(1, 3), Post(2, 3)), (Post(3, 3), Post(4, 3)), (Post(3, 4), Post(4, 4)), (Post(3, 3), Post(3, 4)), (Post(4, 3), Post(4, 4)), (Post(2, 3), Post(2, 4)) })
                Kit.Tube(Body, [from, to], 0.06 * U, Material.Paint, 6);
            Kit.Tube(Body, [Vec3.Mix(Post(1, 4), Post(1, 5), 0.68), Vec3.Mix(Post(2, 4), Post(2, 5), 0.68)], 0.05 * U, Material.Paint, 6);
        }
        Dish(Body, At(-0.75, 4.48, 4.9), 0.5 * U);
        foreach (var (side, letter) in Sides) if (Near) Lamp($"Light_Roof_{letter}", Body, At(side * 0.75, 4.62, 5.85), 0.13 * U, 1);
        if (!Detailed) return;
        Kit.Tube(Body, [At(0.8, 4.48, 4.9), At(0.8, 4.72, 4.9)], [0.13 * U, 0.1 * U], Material.LightBeacon, 12);
        Vents(Body, At(0, 4.52, 4.95), 0.7 * B, 0.6 * S, 5);
        Aerial(Body, At(1.1, 4.4, 4.7), 1.3);
        Ladder(Body, At(1.8, 1.0, 6.45), At(1.68, 2.6, 6.45), 0.42);
        foreach (double x in BodyKit.Spread(-0.95, 0.95, 5)) Kit.Box(Body, At(x, 2.5, 7.12), 0.26 * B, 0.5 * H, 0.06, Material.Trim, 0.02);
        foreach (int side in CarBuild.BothSides)
        {
            Kit.Tube(Body, [At(side * 1.5, 3.1, 6.4), At(side * 2.05, 3.25, 6.6), At(side * 2.05, 3.7, 6.6)], 0.03, Material.Trim, 6);
            Kit.Box(Body, At(side * 2.05, 3.55, 6.62), 0.28, 0.5, 0.06, Material.Trim, 0.02);
        }
    }

    // ---------------------------------------------------------------- hopper

    /// <summary>The hopper is wider at its rim. It tips about its back edge, pushed by two rams.</summary>
    private void DrawHopper()
    {
        const double front = 4.0, back = -6.9, low = 2.25, high = 4.75, foot = 1.35, rim = 2.65;
        Side hinge = new(-6.3 * S, 2.1 * H);
        (double Min, double Max) range = (-0.85, 0);
        string bed = Kit.AddNode(new("Bed", Body, hinge.At(0)) { Part = "bed", Joint = new(Vec3.Right, range.Min, range.Max), Cycle = [0, 0, -0.45, -0.85, -0.85, -0.85, -0.4, 0] });
        const double t = 0.09;
        Prism(bed, [At(-foot, low, front - 0.9), At(foot, low, front - 0.9), At(foot, low, back + 0.7), At(-foot, low, back + 0.7)],
            [At(-foot - 0.05, low + t, front - 0.87), At(foot + 0.05, low + t, front - 0.87), At(foot + 0.05, low + t, back + 0.67), At(-foot - 0.05, low + t, back + 0.67)], Material.Paint2);
        foreach (int side in CarBuild.BothSides)
        {
            Vec3[] Wall(double off) => [At(side * (foot + off), low, front - 0.9), At(side * (rim + off), high, front), At(side * (rim + off), high, back), At(side * (foot + off), low, back + 0.7)];
            Prism(bed, Wall(-t), Wall(0), Material.Paint);
            Kit.Tube(bed, [At(side * rim, high, front), At(side * rim, high, back)], 0.1 * U, Material.Paint2, 8);
            if (!Near) continue;
            foreach (double q in BodyKit.Spread(0, 1, Fine ? 6 : 3))
            {
                double z = Maths.Lerp(front - 0.5, back + 0.3, q);
                Kit.Strut(bed, At(side * (foot + 0.06), low + 0.05, z), At(side * (rim + 0.06), high, z), 0.16 * U, 0.16 * U, Material.Paint2, Vec3.Ahead);
            }
        }
        Vec3[] End(double zLow, double zHigh, double off) => [At(-foot, low, zLow + off), At(foot, low, zLow + off), At(rim, high, zHigh + off), At(-rim, high, zHigh + off)];
        Prism(bed, End(front - 0.9, front, -t), End(front - 0.9, front, 0), Material.Paint);
        Prism(bed, End(back + 0.7, back, 0), End(back + 0.7, back, t), Material.Paint);
        Kit.Tube(bed, [At(-rim, high, front), At(rim, high, front)], 0.1 * U, Material.Paint2, 8);
        Kit.Tube(bed, [At(-rim, high, back), At(rim, high, back)], 0.1 * U, Material.Paint2, 8);

        if (D.Payload == "ore") DrawOre(bed, foot, rim, low, high, front, back);
        else Load(bed, At(0, low + t, -1.6), 2.5 * B, 1.9 * H, 8.6 * S);
        Kit.AddSpace(new(bed, At(0, low + t, -1.6), 2.5 * B, 2.2 * H, 8.6 * S) { Open = true });
        foreach (int side in CarBuild.BothSides) Kit.Ram($"Bed_{CarBuild.Letter(side)}", Body, new(-0.6 * S, 1.75 * H), bed, new(1.4 * S, 2.25 * H), hinge, range, side * 0.35 * B, 0.12 * U);
    }

    /// <summary>A heap that follows the slope of the walls.</summary>
    private void DrawOre(string bed, double foot, double rim, double low, double high, double front, double back)
    {
        Vec3[] Level(double share, double inset)
        {
            double x = Maths.Lerp(foot, rim, share) - 0.12 - inset, y = Maths.Lerp(low, high, share), f = Maths.Lerp(front - 0.9, front, share) - 0.12 - inset, r = Maths.Lerp(back + 0.7, back, share) + 0.12 + inset;
            return [At(-x, y, f), At(x, y, f), At(x, y, r), At(-x, y, r)];
        }
        Prism(bed, Level(0.1, 0), Level(0.8, 0), Material.Gravel);
        Prism(bed, Level(0.79, 0.05), Level(1.12, 1.1), Material.Gravel);
        if (!Near) return;
        foreach (var (x, y, z, size) in new[] { (0.9, 1.02, 2.0, 0.6), (-1.1, 1.0, 0.7, 0.75), (0.2, 1.16, -0.6, 0.7), (1.2, 0.98, -2.2, 0.8), (-0.7, 1.14, -3.1, 0.65), (0.6, 1.1, -4.6, 0.6), (-1.3, 0.96, -5.2, 0.5) })
            Kit.Box(bed, At(x, Maths.Lerp(low, high, y), z), size * U, size * 0.8 * U, size * U, Material.Gravel, size * 0.2 * U, new(new(Math.Cos(x * 3), 0, Math.Sin(x * 3)), Vec3.Up, new(-Math.Sin(x * 3), 0, Math.Cos(x * 3))));
    }
}
