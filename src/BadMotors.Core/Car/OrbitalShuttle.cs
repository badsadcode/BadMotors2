namespace BadMotors.Core;

/// <summary>A shuttle that goes up to orbit and comes back: a fat hull with a dark belly, a hold with a ramp at the back, short wings.</summary>
internal sealed class OrbitalShuttle(BodyKit kit) : FutureKit(kit)
{
    /// <summary>Where the hull ends, and the floor of the hold.</summary>
    private const double Tail = -8.0, Floor = 1.35;

    public Drawn Draw()
    {
        DrawHull();
        DrawHold();
        foreach (var (side, letter) in Sides) DrawSide(side, letter);
        if (D.TailShape == "single") DrawFin("Fin_C", 0, 0);
        LandingLeg("F", At(0, 1.3, 6.2), 0.5 * U);
        if (HasGuns) DrawTurret();
        if (Detailed) DrawFittings();
        return new(new("air", Maths.Round(130 * D.Length * D.Width / 500) * 500) { Gauge = Maths.Fixed(4.4 * B * Hull, 3), Float = 2.2 });
    }

    private void DrawHull()
    {
        HalfSection Inside(double z) => Half2(z, Hull, Floor, 3.75, (1.45, Floor), (1.6, 1.6), (1.6, 3.0), (1.1, 3.75));
        HalfSection[] hull =
        [
            Half2(9.5, Hull, 1.7, 2.25, (0.35, 1.7), (0.55, 1.85), (0.5, 2.1), (0.3, 2.25)),
            Half2(8.6, Hull, 1.25, 2.85, (0.85, 1.25), (1.25, 1.65), (1.15, 2.45), (0.7, 2.85)),
            Half2(7.3, Hull, 1.1, 3.25, (1.2, 1.1), (1.7, 1.6), (1.6, 2.8), (0.95, 3.25)),
            Half2(6.2, Hull, 1.05, 4.1, (1.4, 1.05), (1.95, 1.6), (1.85, 3.05), (1.1, 4.1)),
            Half2(4.6, Hull, 1.05, 4.3, (1.5, 1.05), (2.1, 1.6), (2.0, 3.2), (1.25, 4.3)),
            Half2(-6.0, Hull, 1.05, 4.3, (1.55, 1.05), (2.15, 1.6), (2.05, 3.2), (1.25, 4.3)),
            Half2(Tail, Hull, 1.15, 4.1, (1.5, 1.15), (1.95, 1.6), (1.9, 3.2), (1.2, 4.1)),
            Inside(Tail),
            Inside(3.6),
        ];
        Skin(Body, hull, (i, j) => (i, j) switch
        {
            (6, _) => Material.Trim,
            (7, 0) => Material.DeckGrey,
            (7, _) => Material.Interior,
            (2, > 2) => Material.GlassDark,
            (_, < 2) or (0, _) => Material.Paint2,
            _ => Material.Paint,
        }, Material.Paint2, Material.Interior, 22);
        Kit.AddPlace(new(Body, At(0.55 * Hull, 1.9, 6.0), "driver"));
        Kit.AddPlace(new(Body, At(-0.55 * Hull, 1.9, 6.0), "copilot"));
        if (!Near) return;
        foreach (int side in CarBuild.BothSides)
        {
            Vec3 On(int i, int j) => hull[i].Points[j].OnSide(side);
            foreach (int j in new[] { 3, 4 }) Kit.Tube(Body, [On(2, j), On(3, j)], 0.06 * U, Material.Paint, 6);
            Kit.Tube(Body, [Vec3.Mix(On(2, 3), On(2, 4), 0.02), On(2, 4), On(2, 5)], 0.05 * U, Material.Paint, 6);
        }
        Kit.Tube(Body, [hull[2].Points[5], hull[3].Points[5]], 0.05 * U, Material.Paint, 6);
    }

    private void DrawHold()
    {
        double floor = Floor * H, z = Tail * S - 0.03, length = 2.4 * H;
        (double X, double Y)[] half = [.. new[] { (1.42, 1.36), (1.57, 1.61), (1.57, 2.99), (1.08, 3.73) }.Select(p => (p.Item1 * B * Hull, p.Item2 * H))];
        string ramp = Kit.AddNode(new("Ramp", Body, new(0, floor, z)) { Part = "ramp", Hinge = new(Vec3.Right, -Maths.Fixed(Math.PI / 2 + Math.Asin(Math.Min(0.95, (floor - 0.04) / length)), 3)) });
        Kit.FrontPlate(ramp, [.. half, .. half.Reverse().Select(p => (-p.Item1, p.Item2))], z - 0.06, z + 0.06, Material.Paint);
        if (Near)
        {
            Kit.Box(ramp, new(0, floor + length * 0.5, z - 0.08), 2.1 * B * Hull, length * 0.66, 0.04, Material.Paint2);
            if (Fine) foreach (double q in BodyKit.Spread(0.06, 0.86, 8)) Kit.Box(ramp, new(0, floor + length * q, z + 0.07), 2.1 * B * Hull, 0.05, 0.02, Material.Mechanical);
        }
        double back = Tail * S + 0.1, front = 3.5 * S, width = 2.8 * B * Hull;
        if (D.Payload != "none") Load(Kit.AddFixed("Cargo"), new(0, floor + 0.02, (back + front) / 2), width * 0.9, 1.85 * H, (front - back) * 0.92);
        else if (Near)
            foreach (var (side, letter) in Sides)
            {
                string bench = Kit.AddNode(new($"Seat_Bench{letter}", Body, new(side * 1.2 * B * Hull, floor, -2 * S)) { Part = "seat" });
                Kit.Box(bench, new(side * 1.25 * B * Hull, floor + 0.44, -2 * S), 0.46, 0.09, 9 * S, Material.Canvas);
                Kit.Box(bench, new(side * 1.5 * B * Hull, floor + 0.86, -2 * S), 0.08, 0.55, 9 * S, Material.Canvas);
                foreach (double foot in new[] { -6, -2, 2 }) Kit.Box(bench, new(side * 1.25 * B * Hull, floor + 0.21, foot * S), 0.36, 0.42, 0.06, Material.Mechanical);
            }
        Kit.AddSpace(new(Body, new(0, floor, (back + front) / 2), width, 2.2 * H, front - back));
    }

    private void DrawSide(int side, char letter)
    {
        // wing: a long root that kinks into a straight tip, turned up at its end
        double root = 1.95 * Hull, tip = Half / B - 0.1;
        Vec3[] Rib(double x, double y, double front, double back, double thick)
        {
            Vec3 On(double chord, double up) => At(side * x, y, Maths.Lerp(front, back, chord)) + new Vec3(0, up * thick * H, 0);
            return [On(0, 0), On(0.25, 1), On(0.7, 0.8), On(1, 0), On(0.7, -0.8), On(0.25, -1)];
        }
        double kink = Maths.Lerp(root, tip, 0.35);
        Prism(Body, Rib(root - 0.4, 1.5, 3.0, -7.4, 0.28), Rib(kink, 1.52, -1.6, -7.4, 0.2), Material.Paint);
        Prism(Body, Rib(kink, 1.52, -1.6, -7.4, 0.2), Rib(tip, 1.62, -5.6, -7.6, 0.08), Material.Paint);
        Prism(Body, Rib(tip - 0.02, 1.6, -5.5, -7.65, 0.09), Rib(tip + 0.08, 2.5, -6.7, -7.9, 0.03), Material.Paint2);
        NavLight(side, At(side * (tip - 0.05), 1.7, -5.5), Body);

        DrawEngines(side, letter);
        if (D.TailShape == "twin") DrawFin($"Fin_{letter}", side * 1.15 * Hull, side * 0.7);
        LandingLeg($"R{letter}", At(side * 2.2 * Hull, 1.35, -4.2), 0.62 * U);
        Lamp($"Headlight_{letter}", Body, At(side * 0.55 * Hull, 1.5, 9.0), 0.13 * U, 1);
        Lamp($"Taillight_{letter}", Body, At(side * 1.68 * Hull, 3.4, Tail), 0.1 * U, -1, Material.LightTail);
        if (HasRockets)
        {
            Kit.Box(Body, At(side * (kink + 0.4), 1.2, -4.4), 0.12, 0.5 * H, 1.0 * S, Material.Mechanical);
            RocketPod(Body, At(side * (kink + 0.4), 0.95, -4.3), 0.62 * U);
        }
        if (!Near) return;
        foreach (double z in BodyKit.Spread(3.7, 0.7, 3))
        {
            Kit.Tube(Body, [At(side * 2.0 * Hull, 2.75, z), At(side * 2.09 * Hull, 2.75, z) + new Vec3(side * 0.03, 0, 0)], 0.26 * U, Material.Paint2, 14);
            Kit.Tube(Body, [At(side * 2.0 * Hull, 2.75, z), At(side * 2.09 * Hull, 2.75, z) + new Vec3(side * 0.045, 0, 0)], 0.19 * U, Material.GlassDark, 14);
        }
    }

    /// <summary>One, two or three engines on a shoulder, over the wing.</summary>
    private void DrawEngines(int side, char letter)
    {
        (double X, double Y, double R)[] places = D.Thrusters switch
        {
            "two" => [(2.55, 3.1, 0.85)],
            "six" => [(2.35, 3.75, 0.55), (2.45, 2.6, 0.55), (3.45, 2.95, 0.55)],
            _ => [(2.3, 3.75, 0.62), (2.6, 2.5, 0.62)],
        };
        for (int i = 0; i < places.Length; i++)
        {
            var (px, y, share) = places[i];
            double x = side * (2.05 * Hull + px - 2.05), r = share * U;
            Vec3 Along(double z) => At(x, y, z);
            string engine = Kit.AddNode(new($"Engine_{letter}{(places.Length > 1 ? i + 1 : "")}", Body, Along(-5.8)) { Part = "engine" });
            Kit.Tube(engine, [Along(-3.2), Along(-3.5), Along(-4.6), Along(-7.2), Along(-8.0)], [r * 0.82, r * 0.95, r, r * 0.95, r * 0.8], Material.Paint, 20);
            Kit.Tube(engine, [Along(-3.26), Along(-3.17)], r * 0.72, Material.Underbody, 20);
            Nozzle(engine, Along(-8.1), r * 0.92, 1.25 * S);
            Kit.Box(Body, At(x * 0.86, y, -5.8), 0.8 * B, 0.4 * H, 2.4 * S, Material.Paint2, 0.08);
            if (Near) foreach (double z in new[] { -4.2, -6.6 }) Kit.Tube(engine, [Along(z), Along(z - 0.28)], r * 1.04, Material.Paint2, 20);
        }
    }

    private void DrawFin(string name, double x, double lean)
    {
        Vec3[] Fin(double off) => [At(x + off, 4.1, -3.6), At(x + lean + off * 0.5, 6.4, -7.0), At(x + lean + off * 0.5, 6.4, -8.4), At(x + off, 3.9, -7.7)];
        string fin = Kit.AddNode(new(name, Body, At(x, 4.1, -5.8)));
        Prism(fin, Fin(-0.12), Fin(0.12), Material.Paint);
        if (!Near) return;
        Vec3[] Rudder(double off) => [At(x + lean * 0.15 + off, 4.5, -7.0), At(x + lean * 0.92 + off, 6.15, -7.75), At(x + lean * 0.92 + off, 6.15, -8.3), At(x + lean * 0.15 + off, 4.5, -7.75)];
        Prism(fin, Rudder(-0.14), Rudder(0.14), Material.Paint2);
    }

    private void DrawTurret()
    {
        var at = At(0, 1.1, 7.0);
        string turret = Kit.AddNode(new("Turret", Body, at) { Part = "turret", Joint = new(Vec3.Up, -1.6, 1.6), Cycle = [0, 0.6, 0.6, 0, -0.6, -0.6, 0, 0] });
        Vec3 Down(double y) => at + new Vec3(0, y * U, 0);
        Kit.Tube(turret, [Down(0.1), Down(-0.1), Down(-0.32), Down(-0.4)], [0.45 * U, 0.45 * U, 0.3 * U, 0.1 * U], Material.Mechanical, 14);
        foreach (int side in CarBuild.BothSides) LongGun(turret, at + new Vec3(side * 0.14, -0.2, 0.2) * U, 1.3 * U, 0.045 * U);
    }

    private void DrawFittings()
    {
        // bay doors on the roof, with their hinges
        foreach (int side in CarBuild.BothSides)
        {
            Kit.Box(Body, At(side * 0.56 * Hull, 4.33, -0.6), 1.05 * B * Hull, 0.08, 7.4 * S, Material.Paint, 0.02);
            foreach (double z in BodyKit.Spread(3.0, -4.2, 5)) Kit.Box(Body, At(side * 1.12 * Hull, 4.34, z), 0.12, 0.14, 0.42 * S, Material.Mechanical, 0.03);
            Kit.Box(Body, At(side * 1.32 * Hull, 2.2, 7.7), 0.5, 0.4 * H, 0.7 * S, Material.Trim, 0.05);
            foreach (double q in new[] { -0.2, 0.2 }) Kit.Tube(Body, [At(side * 1.4 * Hull, 2.2, 7.7 + q), At(side * 1.4 * Hull, 2.2, 7.7 + q) + new Vec3(side * 0.34, 0, 0)], [0.05, 0.12], Material.Mechanical, 10);
            Kit.Box(Body, At(side * 2.02 * Hull, 2.4, 4.6), 0.14, 1.5 * H, 0.95 * S, Material.Trim, 0.06); // the crew's door
            Kit.Box(Body, At(side * 2.05 * Hull, 2.4, 4.6), 0.14, 1.36 * H, 0.82 * S, Material.Paint, 0.06);
            Kit.Box(Body, At(side * 2.07 * Hull, 2.75, 4.6), 0.14, 0.3 * H, 0.36 * S, Material.GlassDark, 0.03);
        }
        foreach (double z in BodyKit.Spread(2.8, -4.0, 4)) Kit.Box(Body, At(0, 4.35, z), 2.1 * B * Hull, 0.07, 0.1, Material.Paint2);
        Dish(Body, At(0.5 * Hull, 4.25, 4.0), 0.36 * U);
        Aerial(Body, At(-0.5 * Hull, 4.25, 4.2), 1.1);
        Vents(Body, At(0, 4.22, -6.9), 1.4 * B * Hull, 0.8 * S, 5);
    }
}
