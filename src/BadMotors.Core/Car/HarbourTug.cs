namespace BadMotors.Core;

/// <summary>A harbour tug: all bow fender and engine, a wheelhouse with a view all round, two funnels, a towing winch and a hook on a low stern.</summary>
internal sealed class HarbourTug(BodyKit kit) : ShipKit(kit)
{
    private const double Bulwark = 0.95;

    private double _s, _b, _h, _draught, _bow, _stern;
    /// <summary>The ends of the lower house and of the upper one, half their widths, and where their roofs are.</summary>
    private double _back, _front, _upperBack, _upperFront, _lowerHalf, _upperHalf, _lowerRoof, _upperRoof;
    private Vessel _hull = null!;

    public Drawn Draw()
    {
        (_s, _b, _h, _draught) = (D.Length / 26, D.Width / 9.2, (D.Height - 2) / 11, D.Draught!.Value);
        (_bow, _stern) = (D.Length / 2 - 0.32, -(D.Length / 2 - 0.32));
        (_back, _front, _upperBack, _upperFront) = (-0.1 * D.Length, 0.27 * D.Length, 0.02 * D.Length, 0.27 * D.Length - 0.9 * _s);
        (_lowerHalf, _upperHalf) = (2.75 * _b, 2.15 * _b);
        _hull = DrawHull();
        DrawFenders();
        DrawHouses();
        DrawBridge();
        DrawFunnels();
        DrawGuards();
        double hook = DrawTowingGear();
        DrawDeckFittings();
        foreach (var (side, letter) in Sides) Screw($"_{letter}", new(side * 1.45 * _b, -_draught * 0.6, _stern + 2.7 * _s), Math.Min(0.95, _draught * 0.29), 2.4 * _s, 1.25);
        return Afloat(_hull, 0.384) with { Offers = new("tow hook", new(0, Maths.Fixed(_hull.Deck(hook) + 0.95, 3), Maths.Fixed(hook - 0.6, 3))) };
    }

    private Vessel DrawHull()
    {
        double w = Half;
        var rise = Vessel.Sheer(1.75, 1.85, 3.9, 0.3);
        var full = Vessel.Outline(0.42, 0.2, 0.55, 2.7, true);
        var water = Vessel.Outline(0.36, 0.26, 0.48, 2.1, true);
        var keel = Vessel.Outline(0.2, 0.45, 0.42, 1.8, true);
        return new(Kit, new()
        {
            Rail = 0.2, RailMaterial = Material.Trim,
            Lines =
            [
                new(_stern, _bow, rise, t => full(t) * w, Material.Paint),
                new(_stern + 0.02, _bow - 0.25 * _s, t => rise(t) - 1.15, t => full(t) * w * 0.985, Material.Paint),
                new(_stern + 0.5 * _s, _bow - 1.4 * _s, Always(0.22), t => water(t) * w * 0.95),
                new(_stern + 2.6 * _s, _bow - 2.4 * _s, Always(-_draught * 0.55), t => keel(t) * w * 0.78),
                new(_stern + 4.4 * _s, _bow - 3.6 * _s, t => -_draught * Maths.Lerp(1, 0.85, t), Always(0)),
            ],
            Decks = [new(99, z => rise(Math.Min(1, Math.Max(0, (z - _stern) / (_bow - _stern)))) - Bulwark, Material.DeckGreen)],
        });
    }

    /// <summary>A rubber belt all the way round, a fat one over the bow, and tyres.</summary>
    private void DrawFenders()
    {
        static IEnumerable<Vec3> RoundTheBow(IEnumerable<Vec3> left)
        {
            Vec3[] p = [.. left.Select(p => p with { X = Math.Max(0, p.X) })];
            return [.. p, .. p[..^1].Reverse().Select(p => p.OnSide(-1))];
        }
        Vec3[] belt = _hull.Along(1, 0, 0.13);
        var stern = belt[0] with { X = 0 };
        Kit.Tube(Body, [stern, .. belt.Select(p => p with { X = Math.Max(0, p.X) }), .. belt[..^1].Reverse().Select(p => p.OnSide(-1)), stern], 0.19, Material.Rubber, 7);
        Kit.Tube(Body, [.. RoundTheBow(_hull.Along(0, 6, 0.1, 0.8, 1).Select(p => p with { Y = p.Y - 0.12 }))], 0.29, Material.Rubber, 9);
        foreach (int side in CarBuild.BothSides)
            foreach (double share in new[] { -0.2, -0.08, 0.04, 0.16 })
            {
                double z = share * D.Length;
                Bumper(new(side * (_hull.Half(z, _hull.Rail(z) - 0.8) + 0.1), _hull.Rail(z) - 1.0, z), 0.46, side);
            }
    }

    private void DrawHouses()
    {
        double deck = _hull.Deck(_back);
        _lowerRoof = Math.Max(deck + 2.5 * _h, _hull.Deck(_front) + 1.5);
        _upperRoof = _lowerRoof + 2.2 * _h;
        House((_back, _front), _lowerHalf, (deck - 0.2, _lowerRoof), (0.9 * _b, 0.25), Material.Paint2);
        Kit.Box(Body, new(0, _lowerRoof + 0.03, (_back + _front) / 2 - 0.25 * _s), _lowerHalf * 2 + 0.2, 0.08, _front - _back - 0.7 * _s, Material.DeckGreen);
        House((_upperBack, _upperFront), _upperHalf, (_lowerRoof, _upperRoof), (0.7 * _b, 0.2), Material.Paint2);
        foreach (int side in CarBuild.BothSides)
        {
            foreach (double z in BodyKit.Spread(_back + 1.6 * _s, _front - 1.4 * _s, Fine ? 5 : 3)) Porthole(new(side * _lowerHalf, Math.Max(deck + 1.55 * _h, _hull.Deck(z) + 0.75), z), new(side, 0, 0), 0.2);
            WallDoor(side, _lowerHalf, _back + 0.85 * _s, deck + 0.12, Math.Min(1.85, _lowerRoof - deck - 0.3));
            foreach (double z in BodyKit.Spread(_upperBack + 0.9 * _s, _upperFront - 1.0 * _s, 2)) Sash(side, _upperHalf, (z - 0.36 * _s, z + 0.36 * _s), (_lowerRoof + 1.05 * _h, _lowerRoof + 1.7 * _h));
            Lifebuoy(new(side * _upperHalf, _lowerRoof + 0.75 * _h, _upperBack + 0.42), side);
        }
    }

    /// <summary>The wheelhouse, and on its roof the mast, lamps and two water cannons.</summary>
    private void DrawBridge()
    {
        double half = 1.75 * _b, front = _upperFront - 0.35 * _s, length = 3.5 * _s, height = 2.45 * _h, top = _upperRoof + 0.05 + height;
        Kit.Box(Body, new(0, _upperRoof + 0.03, (_upperBack + _upperFront) / 2), _upperHalf * 2 + 0.16, 0.08, _upperFront - _upperBack - 0.5 * _b, Material.DeckGreen);
        DrawWheelhouse(new(front, length, half, _upperRoof + 0.05, height) { Sill = 0.8 * _h, Taper = -0.12, Lean = 0.24, Bow = 0.3, Cuts = [-1, -0.95, -0.5, 0, 0.5, 0.95, 1] });

        double z = front - length * 0.62, tip = D.Height - 0.22;
        double Up(double share) => Maths.Lerp(top, tip, share);
        Kit.Tube(Body, [new(0, top - 0.05, z), new(0, tip, z)], [0.12, 0.06], Material.Paint, 9);
        if (Near)
        {
            foreach (int side in CarBuild.BothSides) Kit.Tube(Body, [new(side * 0.75 * _b, top - 0.06, z - 0.7 * _s), new(0, Up(0.62), z)], 0.045, Material.Paint, 6);
            Kit.Box(Body, new(0, Up(0.5), z + 0.24), 0.6, 0.05, 0.6, Material.Paint);
            Kit.Box(Body, new(0, Up(0.8), z), 1.5 * _b, 0.06, 0.06, Material.Paint);
            Lantern("Light_Tow_1", new(0, Up(0.66), z + 0.15));
            Lantern("Light_Tow_2", new(0, Up(0.9), z + 0.15));
        }
        Lantern("Light_Mast", new(0, D.Height - 0.1, z), 0.1);
        Radar(new(0, Up(0.5) + 0.02, z + 0.28), 1.5);

        foreach (var (side, letter) in Sides)
        {
            Vec3 at = new(side * 1.15 * _b, top + 0.42, front - 0.6 * _s);
            string cannon = Kit.AddNode(new($"Monitor_{letter}", Body, at) { Part = "water cannon", Joint = new(Vec3.Up, -1.5, 1.5), Cycle = [.. Beats([0, 0.5, 1, 1, 0.5, -0.5, -0.5, 0], side).Select(q => q * 0.7)] });
            Kit.Tube(Body, [at with { Y = top - 0.15 }, at], 0.08, Material.LifeRed);
            Kit.Tube(cannon, [at, at with { Y = at.Y + 0.12 }, new(at.X, at.Y + 0.42, at.Z + 0.75)], [0.1, 0.09, 0.05], Material.LifeRed);
            NavLight(side, new(side * (half + 0.22), top - 0.36, front - 0.5), Body);
        }
    }

    private void DrawFunnels()
    {
        double low = _lowerRoof, z = Maths.Lerp(_back, _upperBack, 0.52), top = low + 3.3 * _h;
        foreach (int side in CarBuild.BothSides)
        {
            double x = side * 1.6 * _b;
            Funnel((x, z), (0.5 * _b, 0.62 * _s), [(-1, -0.45), (-0.5, -1), (0.5, -1), (1, -0.45), (1, 0.5), (0.45, 1), (-0.45, 1), (-1, 0.5)],
                (low, low + 1.9 * _h, Material.Paint), (low + 1.9 * _h, low + 2.6 * _h, Material.Paint2), (low + 2.6 * _h, top, Material.Trim));
            if (Near) foreach (double q in new[] { -0.25, 0.25 }) Kit.Tube(Body, [new(x, top - 0.1, z + q * _s), new(x, top + 0.3, z + q * _s)], 0.11, Material.Mechanical);
        }
    }

    /// <summary>Rails round the lower roof, and a raft on it.</summary>
    private void DrawGuards()
    {
        double x = _lowerHalf - 0.08, y = _lowerRoof + 0.07, corner = _upperBack + 0.3 * _s;
        void Along(IEnumerable<Vec3> feet) => Guard([.. feet], 0.95, 2, 0.026);
        foreach (int side in CarBuild.BothSides)
        {
            Along(Posts(_back + 0.1, corner, 5).Select(z => new Vec3(side * x, y, z)));
            Along(Posts(corner, _front - 1.4 * _s, 6).Select(z => new Vec3(side * x, y, z)));
        }
        Along(Posts(-x * 1.25, x * 1.25, 5).Select(p => new Vec3(p, y, _back + 0.05)));
        Raft(new(0, y, _back + 0.7 * _s));
    }

    /// <summary>The working deck: a winch, a hook, and a bar for the rope to slide under.</summary>
    /// <returns>Where the hook is.</returns>
    private double DrawTowingGear()
    {
        double z = _back - 1.35 * _s, deck = _hull.Deck(z), y = deck + 0.95;
        string winch = Kit.AddNode(new("Winch", Body, new(0, y, z)) { Part = "winch", Spin = Vec3.Right, Run = 0.8 });
        Kit.Tube(winch, [new(-1.05 * _b, y, z), new(1.05 * _b, y, z)], 0.5, Material.Rope, 14);
        foreach (int side in CarBuild.BothSides)
        {
            Kit.Tube(winch, [new(side * 1.05 * _b, y, z), new(side * 1.14 * _b, y, z)], 0.8, Material.Frame, 16);
            Kit.Box(Body, new(side * 1.36 * _b, deck + 0.6, z), 0.2, 1.2, 0.9, Material.Mechanical, 0.05);
        }
        Kit.Box(Body, new(1.75 * _b, deck + 0.5, z), 0.55, 0.8, 0.8, Material.Mechanical, 0.05);

        double zh = z - 1.9 * _s, yh = _hull.Deck(zh);
        string hook = Kit.AddNode(new("Tow_Hook", Body, new(0, yh + 0.95, zh + 0.2)) { Part = "coupling", Couples = "tow hook", Joint = new(Vec3.Up, -1, 1), Cycle = HelmBeats(-0.6) });
        Kit.Box(Body, new(0, yh + 0.46, zh + 0.22), 0.5, 1.0, 0.5, Material.Frame, 0.05);
        Kit.Tube(hook, [new(0, yh + 0.95, zh + 0.2), new(0, yh + 0.95, zh - 0.45), new(0, yh + 1.0, zh - 0.72), new(0, yh + 1.2, zh - 0.72), new(0, yh + 1.25, zh - 0.55)], [0.12, 0.1, 0.09, 0.07, 0.04], Material.LightIndicator);

        double zb = _stern + 2.9 * _s, yb = _hull.Deck(zb), x = _hull.Half(zb, yb) - 0.4;
        Kit.Tube(Body, [new(x, yb - 0.05, zb), new(x * 0.9, yb + 1.5, zb), new(x * 0.6, yb + 1.95, zb), new(-x * 0.6, yb + 1.95, zb), new(-x * 0.9, yb + 1.5, zb), new(-x, yb - 0.05, zb)], 0.13, Material.Frame, 9);
        return zh;
    }

    private void DrawDeckFittings()
    {
        double anchor = _bow - 2.6 * _s, bar = _stern + 2.9 * _s;
        foreach (int side in CarBuild.BothSides)
        {
            foreach (double z in new[] { bar + 1.6 * _s, _back + 0.5 * _s }) Bollard(new(side * (_hull.Half(z, _hull.Deck(z)) - 0.75), _hull.Deck(z), z), 1.5);
            if (Fine) foreach (double z in BodyKit.Spread(_stern + 3 * _s, _front, 7)) Kit.Box(Body, _hull.Skin(side, z, _hull.Deck(z) + 0.16), 0.06, 0.16, 0.6, Material.Trim);
            Anchor(new(side * (_hull.Half(anchor, _hull.Rail(anchor) - 1.4) + 0.1), _hull.Rail(anchor) - 1.45, anchor), 1.0, side);
        }
        if (!Near) return;
        double zw = _bow - 2.3 * _s, y = _hull.Deck(zw);
        Kit.Box(Body, new(0, y + 0.4, zw), 1.7 * _b, 0.8, 0.8, Material.Frame, 0.06);
        foreach (int side in CarBuild.BothSides) Kit.Tube(Body, [new(side * 0.85 * _b, y + 0.5, zw), new(side * 1.25 * _b, y + 0.5, zw)], [0.34, 0.26], Material.Mechanical, 12);
    }
}
