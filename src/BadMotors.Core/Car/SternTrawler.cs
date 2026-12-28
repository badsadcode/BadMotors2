namespace BadMotors.Core;

/// <summary>A stern trawler: a high forecastle with the bridge on it, a long working deck, and a ramp in her stern up which she hauls the net, fish and all.</summary>
internal sealed class SternTrawler(BodyKit kit) : ShipKit(kit)
{
    /// <summary>Height of the working deck, and of the bulwark beside it.</summary>
    private const double Deck = 1.9, Bulwark = 1.15, RailY = Deck + Bulwark;
    /// <summary>The net goes out, then comes home.</summary>
    private static readonly double[] Haul = [0, 0, -0.55, -1, -1, -0.6, -0.15, 0];

    private double _s, _b, _h, _draught, _bow, _stern;
    /// <summary>Where the ramp begins, where the forecastle does, and half the width of the ramp.</summary>
    private double _rampHead, _forecastle, _rampHalf;
    private Vessel _hull = null!;

    public Drawn Draw()
    {
        (_s, _b, _h, _draught) = (D.Length / 36, Half / 4.8, (D.Height - 4) / 13.5, D.Draught!.Value);
        (_bow, _stern) = (D.Length / 2, -D.Length / 2);
        (_rampHead, _forecastle, _rampHalf) = (_stern + 3.8 * _s, 0.1 * D.Length, Math.Min(1.75 * _b, 0.42 * Half));
        _hull = DrawHull();
        DrawRamp();
        DrawNet();
        DrawFunnels();
        DrawForecastle();
        DrawRails();
        Screw("", new(0, -_draught * 0.6, _rampHead + 2.3 * _s), Math.Min(1.15, _draught * 0.27), 3.0 * _s, 1.5);
        return Afloat(_hull, 0.3666);
    }

    // ---------------------------------------------------------------- hull

    private double ForecastleRail(double z) => Maths.Lerp(4.75, 6.0, Math.Pow(Maths.Clamp((z - _forecastle) / (_bow - _forecastle), 0, 1), 2));

    /// <summary>Right at the end the rail comes down to the deck, so nothing bars the way up the ramp.</summary>
    private double RailAt(double z) => z < _rampHead + 0.3
        ? Maths.Lerp(Deck, RailY, Maths.Clamp((z - _rampHead) / 0.3, 0, 1))
        : Maths.Lerp(RailY, ForecastleRail(z), Maths.Clamp((z - _forecastle + 0.9 * _s) / (0.9 * _s), 0, 1));

    private readonly Func<double, double> _full = Vessel.Outline(0.9, 0.3, 0.48, 2.5), _low = Vessel.Outline(0.84, 0.35, 0.42, 2);

    /// <summary>The hull stops at the head of the ramp; two quarters go on beside it.</summary>
    private Vessel DrawHull()
    {
        double w = Half;
        var deep = Vessel.Outline(0.25, 0.5, 0.4, 1.7);
        double Z(double t) => Maths.Lerp(_rampHead, _bow, t);
        double Tuck(double t) => Maths.Lerp(0.92, 1, Maths.Clamp((Z(t) - _rampHead) / 0.3, 0, 1));
        return new(Kit, new()
        {
            Rail = 0.2,
            Cuts = [_rampHead + 0.3, _forecastle - 0.9 * _s],
            Lines =
            [
                new(_rampHead, _bow, t => RailAt(Z(t)), t => _full(t) * w * Tuck(t), Material.Paint2),
                new(_rampHead, _bow - 0.2 * _s, t => RailAt(Z(t)) - 0.35, t => _full(t) * w * 0.99 * Tuck(t), Material.Paint),
                new(_rampHead, _bow - 2.0 * _s, Always(0.3), t => _low(t) * w * 0.96),
                new(_rampHead, _bow - 2.5 * _s, Always(-0.7), t => _low(t) * w * 0.86),
                new(_rampHead + 3.2 * _s, _bow - 3.0 * _s, Always(-_draught * 0.62), t => deep(t) * w * 0.72),
                new(_rampHead + 5.2 * _s, _bow - 3.9 * _s, Always(-_draught), Always(0)),
            ],
            Decks = [new(_forecastle, Always(Deck), Material.DeckGreen), new(99, z => ForecastleRail(z) - 0.95, Material.DeckGreen)],
        });
    }

    /// <summary>The two quarters beside the ramp, and the ramp itself with a round lip for the net to slide over.</summary>
    private void DrawRamp()
    {
        double w = Half, x = _rampHalf, front = _rampHead + 0.32, t0 = 0.33 / (_bow - _rampHead), sill = Deck - 0.04, strake = RailY - 0.35;
        // half widths of the hull's own lines where the quarters take over
        double[] o = [.. new[] { _full(t0) * w, _full(t0) * w * 0.99, _low(t0) * w * 0.96, _low(t0) * w * 0.86 }.Select(v => v + 0.012)];
        double Wide(double y) => Maths.Lerp(o[2], o[1], (y - 0.3) / (RailY - 0.65));
        double deckEdge = Wide(Deck);
        Material[] around = [Material.Paint, Material.Paint2, Material.Paint2, Material.DeckGreen];
        double[] steps = Near ? [0, 0.5, 1] : [0, 1], fine = [0, 0.5, 1];

        foreach (int side in CarBuild.BothSides)
        {
            Vec3[] Upper(double f)
            {
                double z = Maths.Lerp(front, _stern, f), e = Maths.Lerp(1, 0.94, f * f);
                return [new(side * (deckEdge * e), Deck, z), new(side * (o[2] * e), 0.3, z), new(side * x, 0.3, z), new(side * x, Deck, z)];
            }
            Vec3[] Lower(double f)
            {
                double z = Maths.Lerp(front, _stern, f), e = Maths.Lerp(1, 0.94, f * f), keel = Maths.Lerp(-0.7, -0.45, f);
                return [new(side * (o[2] * e), 0.3, z), new(side * (o[3] * e), keel, z), new(side * x, keel, z), new(side * x, 0.3, z)];
            }
            Kit.Claim(Vintage.Loft(Kit.Car, [.. steps.Select(Upper)], i => around[i], 30), Body);
            Kit.Claim(Vintage.Loft(Kit.Car, [.. steps.Select(Lower)], _ => Material.Antifoul, 30), Body);

            // the bulwark goes on round the corner and back along the ramp
            void Wall((double X, double Y) foot, (double X, double Y) top, Material material) => Kit.Claim(Vintage.Loft(Kit.Car, [.. fine.Select(f =>
            {
                double e = o[0] * Maths.Lerp(1, 0.94, f * f) / o[0], z = Maths.Lerp(front, _stern, f);
                return new Vec3[] { new(side * (foot.X * e), foot.Y, z), new(side * (top.X * e), top.Y, z), new(side * (top.X * e - 0.2), top.Y, z), new(side * (foot.X * e - 0.2), foot.Y, z) };
            })], _ => material, 30), Body);
            Wall((Wide(sill), sill), (o[1], strake), Material.Paint);
            Wall((o[1], strake), (o[0], RailY), Material.Paint2);
            Kit.Box(Body, new(side * (x + 0.1), (Deck + RailY) / 2, (front + _stern) / 2), 0.2, RailY - Deck, front - _stern, Material.Paint2);
            foreach (var (a, c, low, high, material) in new[] { (Wide(sill), o[1], sill, strake, Material.Paint), (o[1], o[0], strake, RailY, Material.Paint2) })
                Kit.FrontPlate(Body, [(side * (x + 0.2), low), (side * a * 0.94, low), (side * c * 0.94, high), (side * (x + 0.2), high)], _stern, _stern + 0.2, material);
        }
        var (foot, lip) = (RampFoot, RampLip);
        Kit.Plate(Body, [new(lip.Z, lip.Y), new(foot.Z, foot.Y), new(foot.Z, -0.65), new(lip.Z, -0.65)], -x - 0.01, x + 0.01, Material.Mechanical);
        if (Near) Kit.Tube(Body, [new(-x, lip.Y - 0.03, lip.Z), new(x, lip.Y - 0.03, lip.Z)], 0.1, Material.Rim);
    }

    private Vec3 RampFoot => new(0, -0.4, _stern + 0.12);
    private Vec3 RampLip => new(0, Deck + 0.03, _rampHead + 0.1);

    // ---------------------------------------------------------------- fishing gear

    /// <summary>The net is a bag that slides along the ramp. Its rope reaches the block on the gantry by a second piece that goes half as far.</summary>
    private void DrawNet()
    {
        Vec3 slope = RampLip - RampFoot, up = slope.Unit(), normal = new(0, up.Z, -up.Y);
        double thick = Math.Min(1.0 * _b, _rampHalf * 0.62), run = slope.Length * 0.95;
        Vec3 middle = RampLip + up * (-0.4 * _s) + normal * (thick + 0.06);
        Vec3 On(double along, double radius = 0, double angle = 0) => middle + up * along + new Vec3(Math.Sin(angle) * radius, normal.Y * Math.Cos(angle) * radius, normal.Z * Math.Cos(angle) * radius);
        double[] Beats(double share) => [.. Haul.Select(v => v * run * share + 0.0)];

        string net = Kit.AddNode(new("Net", Body, middle) { Part = "net", Joint = new(up, -run * 1.1, 0, true), Cycle = Beats(1) });
        (double Along, double Radius)[] bag = [.. new[] { (-1.85, 0.2), (-1.65, 0.7), (-1.0, 1), (-0.2, 0.96), (0.5, 0.72), (1.1, 0.34), (1.5, 0.12) }.Select(p => (p.Item1 * _s, p.Item2 * thick))];
        Kit.Tube(net, [.. bag.Select(p => On(p.Along))], [.. bag.Select(p => p.Radius)], Material.Net, 14);
        if (Near)
        {
            foreach (var (along, radius) in bag[1..5]) Kit.Tube(net, [.. Posts(0, Math.PI * 2, Fine ? 13 : 7).Select(a => On(along, radius + 0.01, a))], 0.035, Material.Rope, 4);
            for (int i = 0; i < (Fine ? 34 : 10); i++) // herring that nearly got away, and floats
            {
                double along = Maths.Lerp(-1.5, 0.35, i * 0.755 % 1) * _s, radius = thick * (along > -0.2 * _s ? 0.9 : 0.99);
                Kit.Box(net, On(along, radius, i * 2.4), 0.1, 0.08, 0.34, i % 4 != 0 ? Material.Rim : Material.LightIndicator);
            }
        }

        Vec3 end = On(1.4 * _s), block = On(4.4 * _s);
        string warp = Kit.AddNode(new("Warp", Body, end) { Part = "rope", Joint = new(up, -run * 1.1 / 2, 0, true), Cycle = Beats(0.5) });
        foreach (string part in new[] { net, warp, Body }) Kit.Tube(part, [end, block], 0.035, Material.Rope, 5);
        DrawGantry(block);
        DrawWinch(block, Beats(0.5));
    }

    /// <summary>The gantry that carries the block, and the doors that hold the net open.</summary>
    private void DrawGantry(Vec3 block)
    {
        double z = block.Z, x = _hull.Half(z, Deck) - 0.55, y = Math.Max(block.Y + 0.55, Deck + 4.4 * _h), zg = z + 0.02;
        Kit.Tube(Body, [new(x, Deck - 0.05, zg), new(x * 0.97, y - 0.3, zg), new(x * 0.9, y, zg), new(-x * 0.9, y, zg), new(-x * 0.97, y - 0.3, zg), new(-x, Deck - 0.05, zg)], 0.2, Material.Frame, 9);
        Kit.Tube(Body, [new(0, y, z), block], 0.05, Material.Trim, 5);
        Kit.Tube(Body, [block with { X = -0.13 }, block with { X = 0.13 }], 0.24, Material.LightIndicator, 12);
        if (!Near) return;
        foreach (int side in CarBuild.BothSides)
        {
            Kit.Tube(Body, [new(side * x * 0.97, y - 0.35, z), new(side * x, Deck, z + 2.0 * _s)], 0.1, Material.Frame, 7);
            Lantern($"Light_Deck_{CarBuild.Letter(side)}", new(side * x * 0.55, y + 0.26, z), 0.12);
            Kit.Plate(Body, [new(z - 1.25 * _s, Deck + 0.25), new(z - 0.15 * _s, Deck + 0.25), new(z - 0.1 * _s, Deck + 1.3), new(z - 0.35 * _s, Deck + 2.1), new(z - 1.05 * _s, Deck + 2.1), new(z - 1.3 * _s, Deck + 1.3)],
                side * (_rampHalf + 0.35), side * (_rampHalf + 0.45), Material.Scrap);
        }
    }

    /// <summary>The winch the rope runs to, and the room below the deck.</summary>
    private void DrawWinch(Vec3 block, double[] rope)
    {
        const double radius = 0.5;
        double z = _forecastle - 2.5 * _s, y = Deck + 0.95, x = 1.15 * _b;
        string winch = Kit.AddNode(new("Winch", Body, new(0, y, z)) { Part = "winch", Spin = Vec3.Right, Cycle = [.. rope.Select(q => -q / radius + 0.0)] });
        Kit.Tube(winch, [new(-x, y, z), new(x, y, z)], radius, Material.Rope, 14);
        foreach (int side in CarBuild.BothSides)
        {
            Kit.Tube(winch, [new(side * x, y, z), new(side * (x + 0.09), y, z)], 0.8, Material.Frame, 16);
            Kit.Box(Body, new(side * (x + 0.3), Deck + 0.6, z), 0.2, 1.2, 0.9, Material.Mechanical, 0.05);
        }
        Kit.Box(Body, new(-(x + 0.75), Deck + 0.55, z), 0.6, 0.9, 0.8, Material.Mechanical, 0.05);
        Kit.Tube(Body, [block, new(0, y + radius - 0.03, z)], 0.03, Material.Rope, 5);

        double hold = (block.Z + z) / 2 + 0.2 * _s;
        Kit.AddSpace(new(Body, new(0, -_draught * 0.4, hold), D.Width * 0.85, Deck - 0.12 + _draught * 0.4, 10 * _s) { Kind = "hold", Open = false });
    }

    // ---------------------------------------------------------------- above the deck

    /// <summary>Two funnels beside the deck.</summary>
    private void DrawFunnels()
    {
        double z = _forecastle - 1.75 * _s;
        foreach (int side in CarBuild.BothSides)
        {
            double x = side * (_hull.Half(_forecastle - 1.6 * _s, Deck) - 0.85 * _b);
            Funnel((x, z), (0.5 * _b, 0.85 * _s), [(-1, -0.45), (-0.5, -1), (0.5, -1), (1, -0.45), (1, 0.45), (0.5, 1), (-0.5, 1), (-1, 0.45)],
                (Deck - 0.02, Deck + 5.0 * _h, Material.Paint2), (Deck + 5.0 * _h, Deck + 5.9 * _h, Material.Paint), (Deck + 5.9 * _h, Deck + 6.3 * _h, Material.Trim));
            if (Near) foreach (double q in new[] { -0.3, 0.3 }) Kit.Tube(Body, [new(x, Deck + 6.2 * _h, z + q * _s), new(x, Deck + 6.75 * _h, z + q * _s - 0.1)], 0.13, Material.Mechanical);
        }
    }

    /// <summary>The forecastle: a wall with two doors towards the deck, a house, the bridge on top.</summary>
    private void DrawForecastle()
    {
        double deck = _hull.Deck(_forecastle + 0.1), half = 0.68 * Half, back = _forecastle + 0.5 * _s, front = _forecastle + 7.6 * _s;
        double roof = Math.Max(deck + 2.4 * _h, _hull.Deck(front) + 1.6), top = roof + 2.65 * _h;
        if (Near)
            foreach (int side in CarBuild.BothSides)
            {
                Kit.Box(Body, new(side * 0.5 * Half, Deck + 0.93, _forecastle - 0.02), 0.84, 1.8, 0.06, Material.Trim);
                Kit.Box(Body, new(side * 0.5 * Half, Deck + 0.93, _forecastle - 0.04), 0.74, 1.7, 0.06, Material.Paint, 0.01);
            }
        House((back, front), half, (deck - 0.05, roof), (0.9 * _b, 0.25), Material.Paint2);
        Kit.Box(Body, new(0, roof + 0.04, (back + front) / 2 - 0.2 * _s), 2 * half + 0.4, 0.09, front - back - 0.5 * _s, Material.DeckGreen);
        foreach (int side in CarBuild.BothSides)
        {
            foreach (double z in BodyKit.Spread(back + 2.0 * _s, front - 1.3 * _s, Fine ? 4 : 2)) Porthole(new(side * half, Math.Max(deck + 1.5 * _h, _hull.Deck(z) + 0.8), z), new(side, 0, 0), 0.2);
            WallDoor(side, half, back + 1.1 * _s, deck + 0.06, Math.Min(1.85, roof - deck - 0.25));
            Lifebuoy(new(side * half, deck + 1.2 * _h, back + 2.0 * _s), side);
        }

        Wheelhouse bridge = new(front - 0.7 * _s, 4.2 * _s, 0.62 * Half, roof + 0.08, top - roof - 0.08) { Sill = 0.9 * _h, Taper = -0.12, Lean = 0.26, Bow = 0.35, Cuts = [-1, -0.95, -0.55, -0.18, 0.18, 0.55, 0.95, 1] };
        DrawWheelhouse(bridge);
        double up = roof + 0.085;
        foreach (int side in CarBuild.BothSides) Guard([.. Posts(back, bridge.Front - bridge.Length, 4).Select(z => new Vec3(side * (half + 0.1), up, z))], 0.95, 2, 0.026);
        Guard([.. Posts(-half - 0.1, half + 0.1, 6).Select(x => new Vec3(x, up, back - 0.1))], 0.95, 2, 0.026);
        foreach (int side in CarBuild.BothSides) Raft(new(side * 0.6 * half, up, back + 1.0 * _s), true);
        DrawMast(bridge, top);
    }

    /// <summary>The mast with everything that blinks and turns.</summary>
    private void DrawMast(Wheelhouse bridge, double roof)
    {
        double z = bridge.Front - bridge.Length * 0.7, front = bridge.Front, top = D.Height - 0.2;
        double Up(double share) => Maths.Lerp(roof, top, share);
        Kit.Tube(Body, [new(0, roof - 0.05, z), new(0, top, z)], [0.17, 0.07], Material.Paint, 9);
        if (Near)
        {
            foreach (int side in CarBuild.BothSides) Kit.Tube(Body, [new(side * 0.9 * _b, roof - 0.05, z - 0.9 * _s), new(0, Up(0.6), z)], 0.06, Material.Paint, 6);
            foreach (double share in new[] { 0.45, 0.78 }) Kit.Box(Body, new(0, Up(share), z), Maths.Lerp(2.6, 1.5, share) * _b, 0.08, 0.08, Material.Paint);
            Kit.Box(Body, new(0, Up(0.45), z + 0.4), 0.7, 0.06, 0.8, Material.Paint);
            foreach (int side in CarBuild.BothSides) Kit.Tube(Body, [new(side * 1.1 * _b, roof - 0.05, front - 0.8 * _s), new(side * 1.1 * _b, roof + 2.4 * _h, front - 1.0 * _s)], [0.025, 0.008], Material.Trim, 4);
        }
        Lantern("Light_Mast", new(0, D.Height - 0.1, z), 0.1);
        Radar(new(0, Up(0.45) + 0.03, z + 0.42), 2.0);
        if (Near)
        {
            Vec3 Dome(double y) => new(-0.9 * _b, roof + y, front - 1.4 * _s);
            Kit.Tube(Body, [Dome(-0.08), Dome(0.25), Dome(0.6), Dome(0.85)], [0.2, 0.4, 0.4, 0.15], Material.Plate, 10);
        }
        foreach (int side in CarBuild.BothSides) NavLight(side, new(side * (bridge.HalfWidth + 0.24), roof - 0.36, front - 0.6), Body);
        Lantern("Headlight_Search", new(0.6 * _b, roof + 0.12, front - 0.35), 0.15);
    }

    private void DrawRails()
    {
        double anchor = _bow - 3.0 * _s;
        Vec3[] rail = [.. _hull.Along(0, 6, -0.12, 0.72, 0.985).Select(p => p with { X = Math.Max(0.06, p.X) })];
        foreach (int side in CarBuild.BothSides)
        {
            Guard([.. rail.Select(p => p.OnSide(side))], 0.55, radius: 0.028);
            Anchor(_hull.Skin(side, anchor, _hull.Rail(anchor) - 1.6, 0.1), 1.15, side);
            foreach (double z in new[] { _bow - 3.6 * _s, _rampHead + 1.0 * _s }) Bollard(new(side * (_hull.Half(z, _hull.Deck(z)) - 0.8), _hull.Deck(z), z), 1.5);
            if (Fine) foreach (double z in BodyKit.Spread(_rampHead + 0.6, _forecastle - 1.2 * _s, 7)) Kit.Box(Body, _hull.Skin(side, z, Deck + 0.16), 0.06, 0.16, 0.6, Material.Trim);
        }
        if (!Near) return;
        double zw = _bow - 3.4 * _s, y = _hull.Deck(zw);
        Kit.Box(Body, new(0, y + 0.4, zw), 1.5 * _b, 0.8, 0.8, Material.Frame, 0.06);
        foreach (int side in CarBuild.BothSides) Kit.Tube(Body, [new(side * 0.75 * _b, y + 0.5, zw), new(side * 1.15 * _b, y + 0.5, zw)], [0.34, 0.26], Material.Mechanical, 12);
    }
}
