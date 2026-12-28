namespace BadMotors.Core;

/// <summary>A steel fishing cutter: bulwarks, a wheelhouse aft of the middle, a mast with a boom over the hold, a gallows and a net drum at the stern.</summary>
internal sealed class FishingCutter(BodyKit kit) : ShipKit(kit)
{
    private const double Bulwark = 0.82;

    private double _s, _b, _h, _draught, _bow, _stern;
    /// <summary>Where the raised foredeck begins, and the ends of the deckhouse.</summary>
    private double _foredeck, _houseBack, _houseFront;
    private Vessel _hull = null!;

    public Drawn Draw()
    {
        (_s, _b, _h, _draught) = (D.Length / 17, D.Width / 5.2, (D.Height - 1) / 8, D.Draught!.Value);
        (_bow, _stern) = (D.Length / 2, -D.Length / 2);
        (_foredeck, _houseBack, _houseFront) = (0.27 * D.Length, -0.33 * D.Length, -0.02 * D.Length);
        _hull = DrawHull();
        double bridge = DrawHouses();
        DrawHold();
        DrawMast(bridge);
        DrawGallows();
        DrawRails();
        Screw("", new(0, -_draught * 0.52, _stern + 1.35 * _s), Math.Min(0.62, _draught * 0.32), 1.4 * _s, 0.85);
        return Afloat(_hull, 0.333);
    }

    private Vessel DrawHull()
    {
        double w = Half;
        var rise = Vessel.Sheer(1.55, 1.85, 3.0, 0.32);
        var full = Vessel.Outline(0.7, 0.3, 0.55, 2.3);
        var slim = Vessel.Outline(0.5, 0.42, 0.45, 1.8);
        var keel = Vessel.Outline(0.16, 0.5, 0.4, 1.6);
        double Deck(double z) => rise(Math.Min(1, Math.Max(0, (z - _stern) / D.Length))) - Bulwark;
        return new(Kit, new()
        {
            Rail = 0.14,
            Lines =
            [
                new(_stern, _bow, rise, t => full(t) * w, Material.Paint2),
                new(_stern + 0.03, _bow - 0.2 * _s, t => rise(t) - 0.4, t => full(t) * w * 0.99, Material.Paint),
                new(_stern + 0.22 * _s, _bow - 1.05 * _s, Always(0.16), t => slim(t) * w * 0.95),
                new(_stern + 1.4 * _s, _bow - 1.7 * _s, Always(-_draught * 0.55), t => keel(t) * w * 0.72),
                new(_stern + 2.3 * _s, _bow - 2.5 * _s, t => -_draught * Maths.Lerp(1, 0.82, t), Always(0)),
            ],
            Decks = [new(_foredeck, Deck, Material.Wood), new(99, z => Deck(z) + Bulwark - 0.12, Material.Wood, 0.03)],
        });
    }

    /// <returns>Where the front of the wheelhouse is.</returns>
    private double DrawHouses()
    {
        double w = 1.5 * _b, deck = _hull.Deck(-0.2 * D.Length), roof = deck + 1.25;
        House((_houseBack, _houseFront), w, (deck - 0.15, roof), (0.22, 0.12), Material.Paint2);
        double front = _houseFront - 0.3 * _s, length = 2.7 * _s, half = w - 0.18, top = roof + 2.0;
        DrawWheelhouse(new(front, length, half, roof - 0.02, 2.02) { Sill = 0.85, Lean = 0.14 });

        foreach (int side in CarBuild.BothSides)
        {
            foreach (double z in BodyKit.Spread(_houseBack + 0.3, _houseFront - 0.5, 3)) Porthole(new(side * w, deck + 0.86, z), new(side, 0, 0), 0.15);
            if (Fine) Ladder(side * (w + 0.06), front - length + 0.55, deck, roof);
            Lifebuoy(new(side * w, deck + 0.62, _houseBack + 0.55 + 0.9 * _s), side, 0.3);
        }
        if (Near)
        {
            Kit.Box(Body, new(0, deck + 0.72, _houseBack - 0.01), 0.72, 1.44, 0.06, Material.Trim);
            Kit.Box(Body, new(0, deck + 0.72, _houseBack - 0.03), 0.62, 1.34, 0.06, Material.Paint, 0.01);
        }

        // behind the wheelhouse: a raft and the exhaust
        double back = front - length - 0.1, pipe = _houseBack + 0.55;
        if (back - _houseBack > 0.9) Raft(new(0.7 * _b, roof, (back + _houseBack) / 2));
        Kit.Tube(Body, [new(-0.8 * _b, roof, pipe), new(-0.8 * _b, top + 0.55, pipe), new(-0.8 * _b, top + 0.72, _houseBack + 0.38)], 0.13, Material.Trim, 10);
        if (Near) Kit.Tube(Body, [new(-0.8 * _b, roof, pipe), new(-0.8 * _b, roof + 1.2, pipe)], 0.19, Material.Paint, 12);

        // on its roof
        Radar(new(0.45, top + 0.02, front - 1.2), 1.3);
        Lantern("Headlight_Search", new(-0.55, top + 0.16, front - 0.25), 0.12);
        if (Fine) foreach (double x in new[] { -0.9, 0.95 }) Kit.Tube(Body, [new(x * _b, top - 0.05, front - length + 0.2), new(x * _b, top + 2.2 * _h, front - length)], [0.02, 0.006], Material.Trim, 4);
        foreach (int side in CarBuild.BothSides) NavLight(side, new(side * (half + 0.12), top - 0.2, front - 0.35), Body);
        return front;
    }

    private void Ladder(double x, double z, double low, double high)
    {
        foreach (double s in new[] { -0.2, 0.2 }) Kit.Tube(Body, [new(x, low, z + s), new(x, high, z + s)], 0.022, Material.Rim, 4);
        foreach (double y in BodyKit.Spread(low, high, (int)Math.Max(3, Maths.Round((high - low) / 0.32)))) Kit.Tube(Body, [new(x, y, z - 0.2), new(x, y, z + 0.2)], 0.016, Material.Rim, 4);
    }

    /// <summary>The hold with its hatch, the winch, and crates of fish.</summary>
    private void DrawHold()
    {
        double z = 0.11 * D.Length, y = _hull.Deck(z);
        Kit.AddSpace(new(Body, new(0, -_draught * 0.3, (z - 2.4 * _s + (z + 2.4 * _s)) / 2), D.Width * 0.8, y - 0.1 + _draught * 0.3, z + 2.4 * _s - (z - 2.4 * _s)) { Kind = "hold", Open = false });
        Kit.Box(Body, new(0, y + 0.26, z), 1.7 * _b, 0.6, 1.7 * _s, Material.Paint);
        Kit.Box(Body, new(0, y + 0.59, z), 1.8 * _b, 0.08, 1.8 * _s, Material.WoodPale);
        if (Fine) foreach (double x in BodyKit.Spread(-0.85, 0.85, 4)) Kit.Box(Body, new(x * _b, y + 0.64, z), 0.04, 0.03, 1.7 * _s, Material.Trim);
        if (!Near) return;

        double zw = _houseFront + 0.42, deck = _hull.Deck(zw), yw = deck + 0.42;
        string winch = Kit.AddNode(new("Winch", Body, new(0, yw, zw)) { Part = "winch", Spin = Vec3.Right, Run = 1.2 });
        Kit.Tube(winch, [new(-0.62, yw, zw), new(0.62, yw, zw)], 0.15, Material.Mechanical, 10);
        foreach (double x in new[] { -0.62, -0.02, 0.02, 0.62 }) Kit.Tube(winch, [new(x - 0.02, yw, zw), new(x + 0.02, yw, zw)], 0.27, Material.Frame, 10);
        foreach (int side in CarBuild.BothSides) Kit.Box(Body, new(side * 0.74, deck + 0.25, zw), 0.1, 0.56, 0.4, Material.Frame);

        foreach (var (at, share, count) in new[] { (-1.45, 0.17, 3), (-1.42, 0.125, 2), (1.45, 0.16, 2) })
            for (int i = 0; i < (Fine ? count : 1); i++)
            {
                double zc = share * D.Length, floor = _hull.Deck(zc), x = Math.Sign(at) * Math.Min(Math.Abs(at) * _b, _hull.Half(zc, floor) - 0.45), yc = floor + 0.16 + i * 0.27;
                Kit.Box(Body, new(x, yc, zc), 0.5, 0.25, 0.74, Material.Crate);
                if (i + 1 == count) Kit.Box(Body, new(x, yc + 0.115, zc), 0.42, 0.035, 0.66, Material.Rim); // the catch
            }
    }

    /// <summary>The mast, the boom that swings over the hold, and the stays.</summary>
    private void DrawMast(double bridge)
    {
        double z = _foredeck + 0.55 * _s, deck = _hull.Deck(z), top = D.Height - 0.25;
        Vec3 foot = new(0, deck + 1.3, z);
        double Up(double share) => Maths.Lerp(deck, top, share);
        Kit.Tube(Body, [new(0, deck - 0.1, z), new(0, Up(0.6), z), new(0, top, z)], [0.13, 0.1, 0.06], Material.Paint2, 9);
        Lantern("Light_Mast", new(0, D.Height - 0.09, z), 0.09);
        if (Near)
        {
            Kit.Box(Body, new(0, Up(0.72), z), 1.5 * _b, 0.07, 0.07, Material.Paint2);
            Lantern("Light_Steaming", new(0, Up(0.55), z + 0.17));
            foreach (int side in CarBuild.BothSides) Lantern($"Light_Deck_{CarBuild.Letter(side)}", new(side * 0.6 * _b, Up(0.72) + 0.1, z));
        }

        double length = Math.Min(4.6 * _s, z - bridge - 0.35);
        Vec3 tip = new(0, deck + 1.3 + 2.3 * _h, z - length);
        string boom = Kit.AddNode(new("Boom", Body, foot) { Part = "boom", Joint = new(Vec3.Up, -1.1, 1.1), Cycle = [0, 0, 0.8, 0.8, 0, -0.8, -0.8, 0] });
        Kit.Tube(boom, [foot, tip], [0.09, 0.055], Material.Paint2);
        double hook = tip.Y - 1.3;
        Kit.Tube(boom, [tip, tip with { Y = hook }], 0.014, Material.Trim, 4);
        Kit.Tube(boom, [tip with { Y = hook + 0.16 }, tip with { Y = hook }], [0.07, 0.09], Material.Mechanical);
        if (!Near) return;
        Kit.Tube(boom, [tip, new(0, Up(0.86), z)], 0.012, Material.Trim, 4);
        double stem = _bow - 0.5;
        Kit.Tube(Body, [new(0, top - 0.1, z), new(0, _hull.Rail(stem) + 0.05, stem)], 0.014, Material.Trim, 4);
        foreach (int side in CarBuild.BothSides) Kit.Tube(Body, [new(0, top - 0.2, z), new(side * (_hull.Half(z - 0.8) - 0.08), _hull.Rail(z - 0.8), z - 0.8)], 0.014, Material.Trim, 4);
    }

    /// <summary>The stern: a gallows, a drum full of net, otter boards.</summary>
    private void DrawGallows()
    {
        double z = _stern + 1.0 * _s, y = _hull.Deck(z), x = _hull.Half(z, y) - 0.28, top = y + 3.0 * _h;
        Kit.Tube(Body, [new(x, y - 0.1, z), new(x * 0.92, top, z - 0.1), new(-x * 0.92, top, z - 0.1), new(-x, y - 0.1, z)], 0.1, Material.Frame);
        if (Near)
            foreach (int side in CarBuild.BothSides)
            {
                Kit.Tube(Body, [new(side * x * 0.94, top - 0.5, z - 0.08), new(side * x, y, z + 1.0 * _s)], 0.06, Material.Frame, 6);
                Kit.Tube(Body, [new(side * x * 0.55, top, z - 0.1), new(side * x * 0.55, top - 0.34, z - 0.16)], 0.02, Material.Trim, 4);
                Hoop(Body, new(side * x * 0.55, top - 0.42, z - 0.16), 0.13, 0.04, 0.05, Material.Mechanical, 10);
            }

        double zd = z + 1.55 * _s, yd = _hull.Deck(zd) + 0.92, half = Math.Min(1.25 * _b, _hull.Half(zd, _hull.Deck(zd)) - 0.35);
        Vec3 OnAxle(double share) => new(half * share, yd, zd);
        string drum = Kit.AddNode(new("Net_Drum", Body, new(0, yd, zd)) { Part = "winch", Spin = Vec3.Right, Run = 0.7 });
        Kit.Tube(drum, [OnAxle(-1), OnAxle(-0.8), OnAxle(-0.3), OnAxle(0.35), OnAxle(0.8), OnAxle(1)], [0.4, 0.56, 0.6, 0.54, 0.58, 0.42], Material.Net, 14);
        foreach (int side in CarBuild.BothSides)
        {
            Kit.Tube(drum, [new(side * half, yd, zd), new(side * (half + 0.04), yd, zd)], 0.76, Material.Frame, 16);
            Kit.Box(Body, new(side * (half + 0.12), yd - 0.42, zd), 0.1, 1.0, 0.3, Material.Frame);
        }
        if (Fine)
            for (int i = 0; i < 9; i++) // floats in the net
            {
                double a = i * 2.3;
                Kit.Box(drum, new(Maths.Lerp(-0.8, 0.8, i * 0.37 % 1) * half, yd + Math.Cos(a) * 0.6, zd + Math.Sin(a) * 0.6), 0.14, 0.1, 0.1, Material.LightIndicator);
            }
        if (!Near) return;
        double zo = _stern + 1.1 * _s, rail = _hull.Rail(zo), wide = _hull.Half(zo);
        foreach (int side in CarBuild.BothSides)
            Kit.Plate(Body, [new(zo - 0.75, rail - 0.75), new(zo + 0.7, rail - 0.75), new(zo + 0.8, rail - 0.3), new(zo + 0.7, rail + 0.18), new(zo - 0.75, rail + 0.18)], side * (wide + 0.05), side * (wide + 0.13), Material.Scrap);
    }

    private void DrawRails()
    {
        double length = D.Length, anchor = _bow - 1.5 * _s, bollard = _bow - 2.1 * _s;
        Vec3[] rail = [.. _hull.Along(0, 6, -0.1, 0.8, 0.985).Select(p => p with { X = Math.Max(0.04, p.X) })];
        foreach (int side in CarBuild.BothSides)
        {
            Guard([.. rail.Select(p => p.OnSide(side))], 0.75, radius: 0.024);
            foreach (double z in new[] { -0.16 * length, 0.0, 0.17 * length }) Bumper(_hull.Skin(side, z, _hull.Rail(z) - 0.75), 0.36, side);
            Anchor(_hull.Skin(side, anchor, _hull.Rail(anchor) - 0.75, 0.08), 0.75, side);
            Bollard(new(side * 0.55 * _b, _hull.Deck(bollard), bollard));
            if (Fine) foreach (double z in BodyKit.Spread(_houseBack, _foredeck - 0.4, 6)) Kit.Box(Body, new(side * _hull.Half(z, _hull.Deck(z) + 0.12), _hull.Deck(z) + 0.14, z), 0.05, 0.12, 0.5, Material.Trim);
        }
    }
}
