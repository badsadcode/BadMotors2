namespace BadMotors.Core;

/// <summary>A freighter between the stars: the crew lives in the head, the engines are far behind, and the cargo hangs on the spine between them.</summary>
internal sealed class StarFreighter(BodyKit kit) : FutureKit(kit)
{
    /// <summary>Height of the spine, and how far it runs.</summary>
    private const double Middle = 4.6, SpineFront = 10.4, SpineBack = -10.6;

    public Drawn Draw()
    {
        DrawHead();
        DrawSpine();
        DrawCargo();
        DrawBlock();
        foreach (var (side, letter) in Sides)
        {
            LandingLeg($"F{letter}", At(side * 1.7, 2.9, 12.4), 0.95 * U);
            LandingLeg($"R{letter}", At(side * 3.4, 2.7, -12.8), 1.15 * U);
        }
        if (HasGuns) foreach (var (z, up, id) in new[] { (12.0, 1, "T"), (-12.5, 1, "R") }) DrawTurret(id, z, up);
        if (HasRockets) foreach (int side in CarBuild.BothSides) RocketPod(Body, At(side * 2.75, 5.0, 12.6), 1.0 * U);
        return new(new("air", Maths.Round(320 * D.Length * D.Width / 1000) * 1000) { Gauge = Maths.Fixed(6.8 * B, 3), Float = 3 });
    }

    // ---------------------------------------------------------------- head

    private void DrawHead()
    {
        HalfSection[] head =
        [
            Half2(17.0, 1, 3.7, 4.7, (1.0, 3.7), (1.3, 4.0), (1.25, 4.45), (1.0, 4.7)),
            Half2(16.0, 1, 3.0, 5.2, (1.6, 3.0), (2.1, 3.7), (2.0, 4.7), (1.5, 5.2)),
            Half2(14.9, 1, 2.8, 6.5, (1.8, 2.8), (2.4, 3.7), (2.25, 5.2), (1.6, 6.5)),
            Half2(11.6, 1, 2.8, 6.7, (1.9, 2.8), (2.5, 3.7), (2.4, 5.3), (1.7, 6.7)),
            Half2(10.4, 1, 3.3, 6.1, (1.4, 3.3), (1.9, 3.9), (1.8, 5.1), (1.3, 6.1)),
        ];
        Skin(Body, head, (i, j) => i == 1 && j > 2 ? Material.GlassDark : j < 2 || i == 0 ? Material.Paint2 : Material.Paint, crease: 18);
        Kit.AddPlace(new(Body, At(0.7, 4.1, 14.4), "driver"));
        Kit.AddPlace(new(Body, At(-0.7, 4.1, 14.4), "copilot"));
        Dish(Body, At(0.7, 6.6, 12.2), 0.75 * U);
        foreach (var (side, letter) in Sides)
        {
            Lamp($"Headlight_{letter}", Body, At(side * 0.9, 3.85, 16.95), 0.17 * U, 1);
            NavLight(side, At(side * 2.48, 4.3, 11.8), Body);
            if (!Near) continue;
            Vec3 On(int i, int j) => head[i].Points[j].OnSide(side);
            foreach (int j in new[] { 3, 4 }) Kit.Tube(Body, [On(1, j), On(2, j)], 0.09 * U, Material.Paint, 6);
            Kit.Tube(Body, [On(1, 3), On(1, 4), On(1, 5)], 0.08 * U, Material.Paint, 6);
            Kit.Tube(Body, [Vec3.Mix(On(1, 4), On(1, 5), 0.6), Vec3.Mix(On(2, 4), On(2, 5), 0.6)], 0.07 * U, Material.Paint, 6);
            foreach (double z in BodyKit.Spread(14.6, 11.8, 4)) Kit.Box(Body, At(side * 2.36, 4.75, z), 0.16, 0.34 * H, 0.42 * S, Material.LightGlow, 0.03);
            if (!Detailed) continue;
            Kit.Box(Body, At(side * 2.45, 3.75, 13.2), 0.3, 1.5 * H, 1.1 * S, Material.Trim, 0.06);
            Kit.Box(Body, At(side * 2.52, 3.75, 13.2), 0.3, 1.34 * H, 0.94 * S, Material.Paint2, 0.06);
            Ladder(Body, At(side * 2.62, 2.0, 13.2), At(side * 2.62, 3.1, 13.2), 0.6);
            Kit.Box(Body, At(side * 1.75, 4.1, 16.3), 0.4, 0.5 * H, 0.6 * S, Material.Trim, 0.05);
            foreach (double q in new[] { -0.16, 0.16 }) Kit.Tube(Body, [At(side * 1.85, 4.1, 16.3 + q), At(side * 1.85, 4.1, 16.3 + q) + new Vec3(side * 0.34, 0, 0)], [0.06, 0.14], Material.Mechanical, 10);
        }
        if (!Detailed) return;
        Vents(Body, At(0, 6.66, 13.3), 1.6 * B, 1.3 * S, 7);
        Aerial(Body, At(-1.1, 6.6, 12.0), 2.0 * H);
        Aerial(Body, At(-0.8, 6.6, 11.8), 1.3 * H);
        Hatch("Hatch", Body, At(-0.6, 6.66, 11.95), 0.45 * U);
    }

    // ---------------------------------------------------------------- spine and cargo

    /// <summary>Four long beams with braces between them, and pipes inside.</summary>
    private void DrawSpine()
    {
        const double w = 0.85, h = 0.85;
        foreach (int side in CarBuild.BothSides)
            foreach (int up in new[] { 1, -1 }) Kit.Tube(Body, [At(side * w, Middle + up * h, SpineFront), At(side * w, Middle + up * h, SpineBack)], 0.17 * U, Material.Paint, 8);
        Kit.Tube(Body, [At(0, Middle, SpineFront), At(0, Middle, SpineBack)], 0.42 * U, Material.Mechanical, 14);
        if (!Near) return;
        const int bays = 8;
        for (int i = 0; i <= bays; i++)
        {
            double z = Maths.Lerp(SpineFront - 0.2, SpineBack + 0.2, (double)i / bays), next = Maths.Lerp(SpineFront - 0.2, SpineBack + 0.2, (i + 1.0) / bays);
            foreach (int side in CarBuild.BothSides)
            {
                Kit.Tube(Body, [At(side * w, Middle - h, z), At(side * w, Middle + h, z)], 0.1 * U, Material.Paint, 6);
                if (Fine && i < bays) Kit.Tube(Body, [At(side * w, Middle + (i % 2 == 0 ? h : -h), z), At(side * w, Middle + (i % 2 == 0 ? -h : h), next)], 0.07 * U, Material.Mechanical, 6);
            }
            foreach (int up in new[] { 1, -1 }) Kit.Tube(Body, [At(-w, Middle + up * h, z), At(w, Middle + up * h, z)], 0.1 * U, Material.Paint, 6);
        }
        if (Detailed) foreach (int side in CarBuild.BothSides) Kit.Tube(Body, [At(side * 0.55, Middle + 1.05, SpineFront), At(side * 0.55, Middle + 1.05, SpineBack)], 0.08 * U, side > 0 ? Material.Bronze : Material.Trim, 7);
    }

    /// <summary>Cargo hangs on both sides of the spine and nothing under it, so that it can land.</summary>
    private void DrawCargo()
    {
        double reach = Half / B - 1.45, x = 1.15 + reach / 2;
        foreach (var (side, letter) in Sides)
        {
            foreach (double z in new[] { 6.9, 0, -6.9 })
            {
                Kit.Box(Body, At(side * (1.0 + reach / 2), 2.7, z), reach * B, 0.3 * H, 0.5 * S, Material.Paint2, 0.05);
                Kit.Strut(Body, At(side * 0.85, Middle - 0.7, z), At(side * 1.25, 2.75, z), 0.35 * S, 0.3 * U, Material.Paint2, Vec3.Ahead);
            }
            foreach (double q in new[] { 0.35, 0.85 }) Kit.Box(Body, At(side * (1.0 + reach * q), 2.82, 0), 0.22 * B, 0.16 * H, 19.2 * S, Material.Mechanical);
            var floor = At(side * x, 2.9, 0);
            if (D.Payload != "none")
            {
                string cargo = Kit.AddFixed($"Cargo_{letter}");
                if (D.Payload is "containers") foreach (double z in new[] { 6.4, 0, -6.4 }) DrawBox(cargo, floor with { Z = z * S }, reach * 0.94 * B, z + side);
                else Load(cargo, floor, reach * 0.94 * B, (D.Payload == "tanks" ? 3.6 : 3.2) * H, 19 * S);
            }
            Kit.AddSpace(new(Body, floor, reach * 0.94 * B, 3.6 * H, 19 * S) { Open = true });
        }
    }

    /// <summary>One big container with ribs, corner posts and a door that looks back.</summary>
    private void DrawBox(string part, Vec3 floor, double width, double which)
    {
        double height = 3.4 * H, length = 6.0 * S;
        var colour = (((int)Math.Round(which) + 21) % 4) switch { 0 => Material.BoxBlue, 1 => Material.Cargo, 2 => Material.BoxGreen, _ => Material.BoxYellow };
        var middle = floor + new Vec3(0, height / 2, 0);
        Kit.Box(part, middle, width, height, length, colour, 0.06);
        if (!Near) return;
        foreach (double z in new[] { -0.5, 0.5 }) Kit.Box(part, middle + new Vec3(0, 0, z * (length - 0.25)), width + 0.08, height + 0.08, 0.26, Material.Paint2, 0.03);
        if (!Fine) return;
        foreach (double q in BodyKit.Spread(-0.44, 0.44, 9)) Kit.Box(part, middle + new Vec3(0, 0, q * length), width + 0.06, height * 0.86, 0.14, colour);
    }

    // ---------------------------------------------------------------- engines

    private void DrawBlock()
    {
        HalfSection[] block =
        [
            Half2(-10.4, 1, 3.2, 6.0, (1.6, 3.2), (2.2, 3.9), (2.1, 5.3), (1.5, 6.0)),
            Half2(-11.4, 1, 2.6, 7.0, (2.6, 2.6), (3.9, 3.6), (3.7, 5.7), (2.4, 7.0)),
            Half2(-14.2, 1, 2.6, 7.2, (2.7, 2.6), (4.1, 3.6), (3.9, 5.8), (2.5, 7.2)),
            Half2(-15.2, 1, 3.1, 6.7, (2.3, 3.1), (3.6, 3.8), (3.4, 5.6), (2.1, 6.7)),
        ];
        Skin(Body, block, (_, j) => j < 2 ? Material.Paint2 : Material.Paint, back: Material.Trim, crease: 18);
        (double X, double Y, double R)[] places = D.Thrusters switch
        {
            "two" => [(1.9, 4.8, 1.45)],
            "six" => [(1.05, 5.7, 0.78), (1.05, 3.95, 0.78), (2.7, 4.8, 0.78)],
            _ => [(1.75, 5.65, 0.95), (1.75, 3.9, 0.95)],
        };
        foreach (var (side, letter) in Sides)
        {
            for (int i = 0; i < places.Length; i++)
            {
                var at = At(side * places[i].X, places[i].Y, -15.4);
                string engine = Kit.AddNode(new($"Engine_{letter}{(places.Length > 1 ? i + 1 : "")}", Body, at) { Part = "engine" });
                Nozzle(engine, at, places[i].R * U, 1.55 * S);
            }
            TailBlock(letter, Body, At(side * 3.35, 5.2, -15.2), At(side * 3.35, 5.2, -15.24));

            // radiators, thin and glowing at the edge
            Kit.Tube(Body, [At(side * 3.6, 5.2, -12.8), At(side * 4.6, 5.8, -12.8)], 0.22 * U, Material.Mechanical, 10);
            Vec3[] Panel(double off) => [At(side * 4.3, 5.4, -11.2) + new Vec3(0, off, 0), At(side * (Half / B - 0.1), 7.4, -11.9) + new Vec3(0, off, 0), At(side * (Half / B - 0.1), 7.4, -14.3) + new Vec3(0, off, 0), At(side * 4.3, 5.4, -14.8) + new Vec3(0, off, 0)];
            Prism(Body, Panel(-0.06), Panel(0.06), Material.Paint2);
            if (!Detailed) continue;
            foreach (double q in BodyKit.Spread(-14.2, -11.8, 5)) Kit.Tube(Body, [At(side * 4.45, 5.6, q), At(side * (Half / B - 0.3), 7.32, q)], 0.05 * U, Material.LightGlow, 5);
            Kit.Box(Body, At(side * 4.0, 4.5, -12.8), 0.24, 1.3 * H, 1.9 * S, Material.Trim, 0.06);
            foreach (double y in BodyKit.Spread(4.0, 5.0, 5)) Kit.Box(Body, At(side * 4.07, y, -12.8), 0.24, 0.12 * H, 1.7 * S, Material.Paint2);
            Kit.Tube(Body, [At(side * 1.9, 6.9, -11.2), At(side * 1.95, 7.3, -11.8), At(side * 1.95, 7.3, -14.0), At(side * 1.8, 6.8, -14.9)], 0.13 * U, Material.Mechanical, 8);
        }
        if (Detailed) Vents(Body, At(0, 7.15, -12.9), 2.6 * B, 1.8 * S, 8);
    }

    private void DrawTurret(string id, double z, int up)
    {
        var at = At(id == "T" ? -0.9 : 0, id == "T" ? 6.68 : 7.2, z);
        string turret = Kit.AddNode(new($"Turret_{id}", Body, at) { Part = "turret", Joint = new(Vec3.Up, -2.6, 2.6), Cycle = [0, 0.8, 0.8, 0, -0.8, -0.8, 0, 0] });
        Vec3 On(double y) => at + new Vec3(0, y * up * U, 0);
        Kit.Tube(turret, [On(-0.1), On(0.2), On(0.5), On(0.62)], [0.62 * U, 0.62 * U, 0.42 * U, 0.15 * U], Material.Paint2, 16);
        foreach (int side in CarBuild.BothSides) LongGun(turret, at + new Vec3(side * 0.2, 0.32 * up, 0.35) * U, 1.9 * U, 0.06 * U);
    }
}
