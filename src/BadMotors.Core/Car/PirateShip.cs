namespace BadMotors.Core;

/// <summary>The pirate ship: three masts, a high stern, a low waist, a raised bow. The length on the slider runs from her stern to the tip of the bowsprit.</summary>
internal sealed class PirateShip(BodyKit kit) : WoodenShipKit(kit)
{
    /// <summary>One of the masts.</summary>
    /// <param name="Share">How big everything on it is.</param>
    private sealed record MastPlan(string Name, double Z, double Top, double Share);

    private double _s, _b, _h, _draught, _stern, _bow;
    /// <summary>The front edge of the quarterdeck and the back edge of the forecastle.</summary>
    private double _quarterdeck, _forecastle;
    private double _yards;
    private MastPlan _fore = null!, _main = null!, _mizzen = null!;
    private Func<double, double> _upperWale = null!, _lowerWale = null!, _topOutline = null!, _middleOutline = null!;
    private Vessel _hull = null!;

    private int Segments => Kit.Car.ByDetail(5, 6, 10);

    public Drawn Draw()
    {
        (_s, _b, _h, _draught) = (D.Length / 34, D.Width / 8, D.Height / 27, D.Draught!.Value);
        (_stern, _bow) = (-D.Length / 2 + 0.35, D.Length / 2 - 6.6 * _s);
        (_quarterdeck, _forecastle) = (-6.4 * _s, 5.0 * _s);
        _yards = Math.Max(0.8, Math.Min(1.2, _b));
        (_fore, _main, _mizzen) = (new("Fore", 6.7 * _s, 24.2 * _h, 0.88), new("Main", -1.2 * _s, 26.2 * _h, 1), new("Mizzen", -10.4 * _s, 19.5 * _h, 0.66));
        _hull = DrawHull();
        DrawMouldings();
        DrawStem();
        DrawFigurehead();
        DrawGuns();
        DrawStern();
        DrawLanterns();
        DrawCabinWindows();
        DrawRudder();
        foreach (var mast in new[] { _fore, _main, _mizzen }) DrawMast(mast);
        DrawStaysAndJibs();
        DrawColours();
        DrawWheel();
        DrawDeckEdges();
        DrawCabinFront();
        DrawHatch();
        if (Near) DrawDeckGear();
        foreach (int side in CarBuild.BothSides)
        {
            double z = _bow - 2.2 * _s, y = _upperWale(Along(z)) + 0.1;
            Anchor(_hull.Skin(side, z, y, 0.22) with { Y = y - 0.3 }, 1.5, side);
        }
        return Afloat(_hull, 0.323);
    }

    // ---------------------------------------------------------------- hull

    private double Along(double z) => Maths.Clamp((z - _stern) / (_bow - _stern), 0, 1);

    private double WaistRail(double z) => _h * (3.45 + 0.0025 * Math.Pow(z / _s, 2));
    private double SternRail(double z) => _h * (6.0 + 0.105 * (_quarterdeck - z) / _s);
    private double BowRail(double z) => _h * (4.55 + 0.13 * (z - _forecastle) / _s);

    /// <summary>The rail steps down from the quarterdeck to the waist, and up again to the forecastle.</summary>
    private double RailAt(double t)
    {
        double z = Maths.Lerp(_stern, _bow, t), step = 0.75 * _s, back = _quarterdeck, front = _forecastle;
        return z < back ? SternRail(z)
            : z < back + step ? Maths.Lerp(SternRail(back), WaistRail(back + step), (z - back) / step)
            : z < front - step ? WaistRail(z)
            : z < front ? Maths.Lerp(WaistRail(front - step), BowRail(front), (z - front + step) / step)
            : BowRail(z);
    }

    private Vessel DrawHull()
    {
        double w = Half, step = 0.75 * _s;
        _topOutline = Vessel.Outline(0.66, 0.42, 0.6, 2.5);
        _middleOutline = Vessel.Outline(0.72, 0.36, 0.56, 2.4);
        _upperWale = Vessel.Sheer(2.75 * _h, 4.3 * _h, 3.55 * _h, 0.52);
        _lowerWale = Vessel.Sheer(1.35 * _h, 2.75 * _h, 2.2 * _h, 0.52);
        Func<double, double> wet = Vessel.Outline(0.42, 0.42, 0.5, 2.1), low = Vessel.Outline(0.12, 0.5, 0.45, 1.8);
        return new(Kit, new()
        {
            Rail = 0.16, RailMaterial = Material.Wood, Wall = Material.Wood,
            Cuts = [_quarterdeck + step, _forecastle - step],
            Lines =
            [
                new(_stern, _bow, RailAt, t => _topOutline(t) * w * 0.9, Material.Paint),
                new(_stern + 0.35 * _s, _bow - 0.12 * _s, _upperWale, t => _middleOutline(t) * w * 0.985, Material.Paint2),
                new(_stern + 0.85 * _s, _bow - 0.5 * _s, _lowerWale, t => _middleOutline(t) * w, Material.Tarred),
                new(_stern + 2.1 * _s, _bow - 1.3 * _s, Always(0.12), t => wet(t) * w * 0.97, Material.Tallow),
                new(_stern + 2.7 * _s, _bow - 2.2 * _s, Always(-_draught * 0.6), t => low(t) * w * 0.8, Material.Tallow),
                new(_stern + 3.0 * _s, _bow - 3.6 * _s, Always(-_draught), Always(0)),
            ],
            Decks =
            [
                new(_quarterdeck, z => SternRail(z) - 1.0, Material.WoodPale, 0.03),
                new(_forecastle, z => WaistRail(z) - 1.1, Material.WoodPale, 0.03),
                new(99, z => BowRail(z) - 0.95, Material.WoodPale, 0.03),
            ],
        });
    }

    /// <summary>Mouldings along the side, gilt at the rail.</summary>
    private void DrawMouldings()
    {
        if (!Near) return;
        foreach (var (line, radius, material, off) in new[] { (0, 0.075, Material.Gilt, 0.02), (1, 0.085, Material.Gilt, 0.02), (2, 0.13, Material.Wood, 0.03) })
        {
            Vec3[] points = [.. _hull.Along(line, 0, off).Select(p => new Vec3(Math.Max(0, p.X), line > 0 ? p.Y : p.Y - 0.1, p.Z))];
            foreach (int side in CarBuild.BothSides) Kit.Tube(Body, [.. points.Select(p => p.OnSide(side))], radius, material, Fine ? 4 : 3);
        }
    }

    // ---------------------------------------------------------------- bow

    private double BowHeight => _hull.Rail(_bow);

    /// <summary>A point on the bowsprit, from 0 at its root to 1 at its tip.</summary>
    private Vec3 OnBowsprit(double share) => Vec3.Mix(new(0, BowHeight - 0.25 * _h, _bow - 1.6 * _s), new(0, BowHeight + 2.7 * _h, D.Length / 2), share);

    /// <summary>The bowsprit, and the stem's knee under it.</summary>
    private void DrawStem()
    {
        double y = BowHeight, z = _bow;
        Kit.Tube(Body, [OnBowsprit(0), OnBowsprit(0.55), new(0, y + 2.7 * _h, D.Length / 2)], [0.24, 0.19, 0.09], Material.Wood, Segments);
        Kit.Plate(Body,
        [
            new(z - 1.5 * _s, 0.1), new(z - 0.7 * _s, 0.5 * _h), new(z + 0.35 * _s, 2.5 * _h), new(z + 1.5 * _s, y - 0.9 * _h),
            new(z + 1.7 * _s, y - 0.35 * _h), new(z + 0.9 * _s, y - 0.6 * _h), new(z - 0.3 * _s, y - 0.75 * _h), new(z - 0.8 * _s, 2.0 * _h),
        ], -0.11, 0.11, Material.Tarred);
    }

    /// <summary>A badger, of course.</summary>
    private void DrawFigurehead()
    {
        double y = BowHeight - 0.55 * _h, z = _bow + 1.5 * _s;
        Kit.Tube(Body, [new(0, y - 1.35, z - 0.75), new(0, y - 0.7, z - 0.1), new(0, y - 0.05, z + 0.2), new(0, y + 0.22, z + 0.32), new(0, y + 0.42, z + 0.42)], [0.06, 0.2, 0.27, 0.13, 0.15], Material.Gilt, Segments);
        Kit.Tube(Body, [new(0, y + 0.32, z + 0.38), new(0, y + 0.55, z + 0.52), new(0, y + 0.56, z + 0.74), new(0, y + 0.5, z + 0.98)], [0.15, 0.23, 0.19, 0.06], Material.Gilt, Segments);
        if (!Fine) return;
        foreach (int side in CarBuild.BothSides) // ears and paws
        {
            Kit.Tube(Body, [new(side * 0.15, y + 0.7, z + 0.5), new(side * 0.19, y + 0.86, z + 0.48)], [0.08, 0.05], Material.Gilt, 6);
            Kit.Tube(Body, [new(side * 0.24, y + 0.1, z + 0.22), new(side * 0.32, y - 0.35, z - 0.1), new(side * 0.16, y - 0.6, z + 0.12)], [0.08, 0.07, 0.05], Material.Gilt, 6);
        }
    }

    // ---------------------------------------------------------------- guns

    /// <summary>Six guns a side: a port with its lid up, a barrel that runs out. Two broadsides, one after the other.</summary>
    private void DrawGuns()
    {
        double[] places = [.. BodyKit.Spread(_quarterdeck - 1.6 * _s, _forecastle + 0.7 * _s, 6)];
        foreach (var (side, letter) in Sides)
            for (int i = 0; i < places.Length; i++)
            {
                const double e = 0.36; // half a port
                double z = places[i], t = Along(z), y = (_upperWale(t) + _lowerWale(t)) / 2 + 0.04;
                Vec3 At(double dz, double dy, double off) => _hull.Skin(side, z + dz, y + dy, off);
                Pane(Body, [At(-e, -e, 0.02), At(e, -e, 0.02), At(e, e, 0.02), At(-e, e, 0.02)], 0.03, Material.Trim);
                if (Near)
                {
                    double hinge = At(0, e, 0.03).X, edge = hinge + side * 0.62;
                    Pane(Body, [new(hinge, y + e, z - e), new(hinge, y + e, z + e), new(edge, y + e + 0.34, z + e), new(edge, y + e + 0.34, z - e)], 0.06, Material.Paint);
                    if (Fine) foreach (int a in new[] { -1, 1 }) Kit.Box(Body, At(a * (e + 0.05), 0, 0.02), 0.08, 0.82, 0.09, Material.Wood);
                }

                double x = _hull.Half(z, y);
                Vec3 Out(double off) => new(side * (x + off), y, z);
                string gun = !Near ? Body : Kit.AddNode(new($"Cannon_{letter}{i + 1}", Body, new(side * x, y, z))
                {
                    Part = "cannon", Joint = new(new(side, 0, 0), -0.75, 0, true),
                    Cycle = side > 0 ? [0, 0, -0.75, -0.3, 0, 0, 0, 0] : [0, 0, 0, 0, 0, -0.75, -0.3, 0],
                });
                Kit.Tube(gun, [Out(-0.5), Out(0.7), Out(0.72)], [0.18, 0.13, 0.17], Material.Mechanical, Kit.Car.ByDetail(4, 5, 8));
                if (Fine) Kit.Tube(gun, [Out(0.7), Out(0.735)], 0.1, Material.Trim, 5);
            }
    }

    // ---------------------------------------------------------------- stern

    /// <summary>A lit window in a gilt frame. `at` finds a point on the wall: along it, up, and how far in front of it.</summary>
    private void Window((double A, double B) along, (double Low, double High) y, Func<double, double, double, Vec3> at, double border = 0.07, double frameOff = 0.02, double glassOff = 0.05)
    {
        Vec3[] Corners(double e, double off) => [at(along.A - e, y.Low - e, off), at(along.B + e, y.Low - e, off), at(along.B + e, y.High + e, off), at(along.A - e, y.High + e, off)];
        if (Near) Pane(Body, Corners(border, frameOff), 0.04, Material.Gilt);
        Pane(Body, Corners(0, glassOff), 0.04, Material.Lantern);
    }

    /// <summary>Where the flat stern is at a height.</summary>
    private double SternAt(double y)
    {
        (double Y, double Z)[] line = [(RailAt(0), _stern), (_upperWale(0), _stern + 0.35 * _s), (_lowerWale(0), _stern + 0.85 * _s)];
        int i = y > line[1].Y ? 0 : 1;
        return Maths.Lerp(line[i].Z, line[i + 1].Z, (line[i].Y - y) / (line[i].Y - line[i + 1].Y));
    }

    private double SternHalf => _topOutline(0) * Half * 0.9;

    /// <summary>Two rows of windows with gilt round them.</summary>
    private void DrawStern()
    {
        double w = SternHalf, top = RailAt(0), upper = _upperWale(0), lower = _lowerWale(0);
        DrawWindowRow(Maths.Lerp(upper, lower, 0.45), 5, 0.42 * _h, w * 0.8);
        DrawWindowRow(upper + 0.62 * _h, 4, 0.36 * _h, w * 0.7);
        if (!Near) return;
        double z = _stern - 0.06;
        Kit.Tube(Body, [new(-w - 0.12, top - 0.02, z), new(-w * 0.5, top + 0.38 * _h, z), new(0, top + 0.55 * _h, z), new(w * 0.5, top + 0.38 * _h, z), new(w + 0.12, top - 0.02, z)], 0.13, Material.Gilt, 6);
        double x = _middleOutline(0) * Half + 0.05;
        foreach (double y in new[] { upper, lower }) Kit.Tube(Body, [new(-x, y, SternAt(y) - 0.05), new(x, y, SternAt(y) - 0.05)], 0.1, Material.Gilt, 5);
    }

    private void DrawWindowRow(double y, int count, double half, double reach)
    {
        double w = reach / (count - 1) * 0.72;
        Vec3 At(double x, double h, double off) => new(x, h, SternAt(h) - off);
        foreach (double x in BodyKit.Spread(-reach, reach, count))
        {
            Window((x - w, x + w), (y - half, y + half), At);
            if (!Fine) continue;
            Kit.Tube(Body, [At(x, y - half, 0.08), At(x, y + half, 0.08)], 0.02, Material.Wood, 4);
            Kit.Tube(Body, [At(x - w, y, 0.08), At(x + w, y, 0.08)], 0.02, Material.Wood, 4);
        }
    }

    private void DrawLanterns()
    {
        double w = SternHalf, top = RailAt(0), z = _stern - 0.35;
        (char, double)[] places = Near ? [('R', -w * 0.85), ('C', 0), ('L', w * 0.85)] : [('C', 0)];
        foreach (var (letter, x) in places)
        {
            double y = top + (letter == 'C' ? 0.95 : 0.55) * _h;
            Vec3 Up(double h) => new(x, y + h, z);
            string lantern = Kit.AddNode(new($"Lantern_{letter}", Body, new(x, y, z)) { Light = "tail" });
            Kit.Tube(Body, [new(x, top - 0.1, _stern + 0.05), new(x, y - 0.3, z - 0.05), Up(-0.24)], 0.035, Material.Gilt, 5);
            Kit.Tube(lantern, [Up(-0.25), Up(0.2)], [0.13, 0.19], Material.Lantern, 6);
            Kit.Tube(lantern, [Up(0.2), Up(0.26), Up(0.42)], [0.23, 0.18, 0.03], Material.Gilt, 6);
        }
    }

    /// <summary>The captain's windows, in her sides.</summary>
    private void DrawCabinWindows()
    {
        if (!Near) return;
        foreach (int side in CarBuild.BothSides)
            foreach (double place in new[] { -9.4, -11.3, -13.2 })
            {
                double z = place * _s, y = _upperWale(Along(z)) + 0.85 * _h;
                Window((z - 0.3 * _s, z + 0.3 * _s), (y - 0.34 * _h, y + 0.34 * _h), (a, h, off) => _hull.Skin(side, a, h, off));
            }
    }

    private void DrawRudder()
    {
        double z = _stern + 2.75 * _s, d = _draught;
        string rudder = Kit.AddNode(new("Rudder", Body, new(0, 0, z)) { Part = "rudder", Joint = Rudderstock, Cycle = HelmBeats(0.4) });
        Kit.Plate(rudder, [new(z - 0.05, -d), new(z - 1.15 * _s, -d), new(z - 1.0 * _s, -0.3 * d), new(z - 0.75 * _s, 1.4 * _h), new(z - 0.2, 1.4 * _h)], -0.1, 0.1, Material.Tarred);
        Kit.Plate(Body, [new(_stern + 3.2 * _s, -d), new(z, -d), new(z - 0.02, 0.6 * _h), new(_stern + 3.4 * _s, 0.3 * _h)], -0.12, 0.12, Material.Tarred);
    }

    // ---------------------------------------------------------------- masts and sails

    /// <summary>A mast with its crow's nest, shrouds, yards and sails. The wind comes from behind.</summary>
    private void DrawMast(MastPlan mast)
    {
        var (_, z, top, q) = mast;
        double foot = _hull.Deck(z), nest = Maths.Lerp(foot, top, 0.5);
        Kit.Tube(Body, [new(0, foot - 0.1, z), new(0, nest, z), new(0, top, z)], [0.31 * q + 0.04, 0.23 * q + 0.03, 0.08], Material.Wood, Segments);
        if (Near)
            foreach (double share in new[] { 0.13, 0.31 })
            {
                double y = Maths.Lerp(foot, top, share);
                Kit.Tube(Body, [new(0, y - 0.09, z), new(0, y + 0.09, z)], 0.33 * q + 0.05, Material.Rope, Segments);
            }
        DrawCrowsNest(mast, nest);
        foreach (int side in CarBuild.BothSides) DrawShrouds(mast, nest, side);
        if (mast == _mizzen) DrawMizzenSails(foot, nest);
        else DrawSquareSails(mast);
    }

    private void DrawCrowsNest(MastPlan mast, double y)
    {
        double z = mast.Z, q = mast.Share;
        Kit.Tube(Body, [new(0, y + 0.32, z), new(0, y + 0.45, z), new(0, y + 0.5, z)], [0.35 * q, 0.95 * q, 0.95 * q], Material.Wood, Segments);
        if (!Fine) return;
        Vec3 On(double angle, double h) => new(Math.Cos(angle) * 0.93 * q, y + h, z + Math.Sin(angle) * 0.93 * q);
        Kit.Tube(Body, [.. Enumerable.Range(0, 11).Select(i => On(i * Math.PI / 5, 1.1))], 0.04, Material.Wood, 3);
        for (int i = 0; i < 5; i++) Kit.Tube(Body, [On(i / 5.0 * Math.PI * 2, 0.48), On(i / 5.0 * Math.PI * 2, 1.1)], 0.035, Material.Wood, 3);
    }

    /// <summary>The ropes that hold the mast, and the board on her side that spreads them.</summary>
    private void DrawShrouds(MastPlan mast, double nest, int side)
    {
        var (_, z, top, q) = mast;
        Vec3[] feet = [.. new[] { 0.2, 0.95, 1.7, 2.45 }.Select(o => _hull.Skin(side, z - o * _s, _hull.Rail(z - o * _s) - 0.1, 0.16))];
        Shrouds(new(side * 0.22, nest + 0.3, z - 0.1), feet, 9);
        if (!Near) return;
        double y = Math.Min(feet[0].Y, feet[3].Y) - 0.04, e = 0.25 * _s, back = z - 2.45 * _s - e;
        Pane(Body, [_hull.Skin(side, z + e, y, -0.05), _hull.Skin(side, z + e, y, 0.3), _hull.Skin(side, back, y, 0.3), _hull.Skin(side, back, y, -0.05)], 0.09, Material.Wood);
        if (Fine) foreach (double o in new[] { -0.7, 0, 0.7 }) Kit.Tube(Body, [new(side * 0.85 * q, nest + 0.48, z + o * 0.4), new(side * 0.1, Maths.Lerp(nest, top, 0.72), z)], 0.018, Material.Rope, 3);
    }

    /// <summary>The hindmost mast has a sail along the ship, and a small square one above it.</summary>
    private void DrawMizzenSails(double foot, double nest)
    {
        double z = _mizzen.Z, boom = foot + 2.7 * _h, gaff = nest + 0.1, end = z - 6.4 * _s;
        string spanker = Kit.AddNode(new("Spanker", Body, new(0, boom, z)) { Part = "yard", Joint = new(Vec3.Up, -0.5, 0.5), Cycle = HelmBeats(0.3) });
        Kit.Tube(spanker, [new(0, boom, z - 0.25), new(0, boom + 0.2, end)], [0.13, 0.07], Material.Wood, Segments);
        Kit.Tube(spanker, [new(0, gaff, z - 0.25), new(0, gaff + 2.5 * _h, z - 4.6 * _s)], [0.11, 0.06], Material.Wood, Segments);
        Cloth(spanker, Spanned(new(0, boom + 0.15, z - 0.35), new(0, boom + 0.32, end + 0.35), new(0, gaff + 2.3 * _h, z - 4.35 * _s), new(0, gaff - 0.12, z - 0.35), 0.55));

        double yard = Maths.Lerp(nest, _mizzen.Top, 0.88), low = Maths.Lerp(nest, _mizzen.Top, 0.2);
        Yard("Yard_Mizzen_Top", yard, z, 2.9 * _yards, Square((3.5 * _yards, 2.6 * _yards), (low, yard - 0.05), z + 0.33, 0.8 * _s));
    }

    /// <summary>Three square sails, one above the other. The middle one of the main mast has the skull on it.</summary>
    private void DrawSquareSails(MastPlan mast)
    {
        var (name, z, top, q) = mast;
        double sink = mast == _fore ? 0.02 : 0;
        (string Name, double Foot, double Head, double WideFoot, double WideHead, double Belly)[] sails = [("Course", 0.27, 0.485, 6.1, 5.7, 1.85), ("Top", 0.53, 0.755, 5.4, 4.3, 1.6), ("Gallant", 0.785, 0.94, 3.9, 2.9, 1.1)];
        foreach (var s in sails)
        {
            double foot = top * (s.Foot + sink), head = top * s.Head, height = head - foot;
            var sail = Square((s.WideFoot * q * _yards, s.WideHead * q * _yards), (foot, head - 0.05), z + 0.33, s.Belly * _s * q);
            string yard = Yard($"Yard_{name}_{s.Name}", head, z, (s.WideHead + 0.45) * q * _yards, sail);
            if (mast != _main || s.Name != "Top") continue;
            double r = height * 0.37;
            Emblem(yard, (x, y, off) =>
            {
                double v = 0.47 + y * r / height, u = x * r / (Maths.Lerp(s.WideFoot, s.WideHead, v) * _yards);
                return sail(u, v) + new Vec3(0, 0, off);
            }, Material.Trim, Material.Sailcloth, 1);
        }
    }

    /// <summary>The ropes between the masts, and two jibs in front.</summary>
    private void DrawStaysAndJibs()
    {
        static Vec3 On(MastPlan mast, double share, double ahead = 0) => new(0, mast.Top * share, mast.Z + ahead);
        Vec3 high = On(_fore, 0.9, 0.12), low = On(_fore, 0.62, 0.2), middle = OnBowsprit(0.62);
        const double r = 0.024;
        Rope(high, OnBowsprit(0.985), r);
        Rope(low, middle, r);
        Rope(On(_main, 0.772), On(_fore, 0.51), r);
        Rope(On(_mizzen, 0.56), On(_main, 0.26), r);
        Rope(On(_main, 0.52), new(0, _hull.Deck(_fore.Z - 1.2 * _s), _fore.Z - 0.4), r);
        Rope(new(0, BowHeight - 1.4 * _h, _bow + 0.5 * _s), OnBowsprit(0.97), r);

        foreach (var (i, from, to, belly) in new[] { (1, high, OnBowsprit(0.975), 0.35), (2, low, middle, 0.42) })
        {
            Vec3 head = Vec3.Mix(from, to, 0.2), tack = Vec3.Mix(from, to, 0.96), clew = new(0, tack.Y + (head.Y - tack.Y) * 0.1, Maths.Lerp(tack.Z, _fore.Z + 2.0 * _s, 0.86));
            string jib = Kit.AddNode(new($"Jib_{i}", Body, tack) { Part = "sail", Joint = new(Vec3.Up, -0.3, 0.3), Cycle = HelmBeats(0.12) });
            Cloth(jib, Spanned(tack, clew, head with { Z = head.Z - 0.06 }, head, belly), cells: Kit.Car.ByDetail((2, 3), (4, 4), (4, 6)));
        }
    }

    /// <summary>Her own flag at the main mast, a pennant at the fore. They fly forward: the wind is behind her.</summary>
    private void DrawColours()
    {
        double top = D.Height - 0.06, w = 2.5 * _s, h = 1.6 * _h, z = _main.Z;
        Kit.Tube(Body, [new(0, _main.Top - 0.6, z), new(0, D.Height - 0.02, z)], 0.045, Material.Wood, 5);
        string flag = Kit.AddNode(new("Flag", Body, new(0, top, z)) { Part = "flag", Joint = Flagpole, Cycle = Flutter });
        Vec3 On(double x, double y) => new(0.16 * Math.Sin(x / w * 5.2) * (x / w), top - h + y, z + 0.05 + x);
        int n = Kit.Car.ByDetail(3, 4, 8);
        Sheet(flag, [.. Enumerable.Range(0, 3).Select(j => Enumerable.Range(0, n + 1).Select(i => On((double)i / n * w, j / 2.0 * h)).ToArray())], 0.03, Material.FlagBlack);
        Emblem(flag, (x, y, off) => On(w * 0.5 + x * h * 0.38, h * 0.55 + y * h * 0.38) + new Vec3(off, 0, 0), Material.Plate, Material.FlagBlack, 1, -1);
        if (!Near) return;
        string pennant = Kit.AddNode(new("Pennant", Body, new(0, _fore.Top, _fore.Z)) { Part = "flag", Joint = Flagpole, Cycle = [0, -0.25, 0.2, -0.2, 0, 0.25, -0.2, 0.15] });
        Sheet(pennant, [.. new[] { 0, 1 }.Select(j => Enumerable.Range(0, 6).Select(i => new Vec3(0.12 * Math.Sin(i * 1.3), _fore.Top - 0.3 + (j - 0.5) * Maths.Lerp(0.5, 0.04, i / 5.0), _fore.Z + 0.05 + i * 0.5 * _s)).ToArray())], 0.025, Material.LifeRed);
    }

    // ---------------------------------------------------------------- on deck

    /// <summary>The wheel on the quarterdeck, and somebody to stand at it.</summary>
    private void DrawWheel()
    {
        double z = -8.3 * _s, deck = _hull.Deck(z);
        Vec3 hub = new(0, deck + 1.02, z);
        if (Opens) Kit.AddPlace(new(Body, new(0, deck, z - 0.85), "driver", "stand"));
        if (!Near) return;
        const double r = 0.5;
        string wheel = Kit.AddNode(new("SteeringWheel", Body, hub) { Part = "steering", Spin = new(0, 0, 1) });
        foreach (double o in new[] { 0.16, -0.16 }) Kit.Box(Body, new(0, deck + 0.5, z + o * 1.6), 0.2, 1.08, 0.1, Material.Wood);
        Kit.Tube(wheel, [hub with { Z = z - 0.34 }, hub with { Z = z + 0.3 }], 0.075, Material.Gilt);
        Vec3 On(double angle, double radius) => new(Math.Cos(angle) * radius, hub.Y + Math.Sin(angle) * radius, z - 0.36);
        int n = Fine ? 10 : 6, spokes = Fine ? 8 : 4;
        Kit.Tube(wheel, [.. Enumerable.Range(0, n + 1).Select(i => On((double)i / n * Math.PI * 2, r))], 0.045, Material.Wood, 5);
        for (int i = 0; i < spokes; i++) Kit.Tube(wheel, [hub with { Z = z - 0.33 }, On((i + 0.5) / spokes * Math.PI * 2, r * 1.32)], [0.03, 0.024], Material.Wood, 4);
    }

    private double QuarterdeckHalf => _hull.Half(_quarterdeck, _hull.Rail(_quarterdeck)) - 0.35;

    /// <summary>Rails along the edges of the raised decks, and stairs down into the waist.</summary>
    private void DrawDeckEdges()
    {
        double back = QuarterdeckHalf, front = _hull.Half(_forecastle, _hull.Rail(_forecastle)) - 0.35;
        void Rail(double z, double half) => Guard([.. Posts(-half, half, 5).Select(x => new Vec3(x, _hull.Deck(z), z))], 0.8, 1, 0.045, Material.Wood);
        Rail(_quarterdeck - 0.12, back - 1.15);
        Rail(_forecastle + 0.14, front - 1.05);
        if (!Near) return;
        foreach (var (z, way, x) in new[] { (_quarterdeck, 1, back - 0.5), (_forecastle, -1, front + 0.35 - 0.8) })
            foreach (int side in CarBuild.BothSides)
            {
                double top = _hull.Deck(z - way * 0.2), foot = _hull.Deck(z + way * 0.6);
                int n = (int)Math.Max(2, Maths.Round((top - foot) / 0.3));
                for (int i = 1; i < n; i++)
                {
                    double y = Maths.Lerp(foot, top, (double)i / n);
                    Kit.Box(Body, new(side * x, (y + foot) / 2 - 0.05, z + way * (n - i) * 0.25), 0.85, y - foot + 0.1, 0.26, Material.Wood);
                }
            }
    }

    /// <summary>The way into the captain's cabin: a double door between two windows.</summary>
    private void DrawCabinFront()
    {
        if (!Near) return;
        double z = _quarterdeck, floor = _hull.Deck(z + 0.6), height = Math.Min(2.0, _hull.Deck(z - 0.2) - floor - 0.25);
        Kit.Box(Body, new(0, floor + height / 2, z + 0.03), 1.5, height + 0.12, 0.08, Material.Gilt);
        foreach (int side in CarBuild.BothSides)
        {
            Kit.Box(Body, new(side * 0.35, floor + height / 2, z + 0.08), 0.66, height, 0.06, Material.Paint, 0.015);
            if (QuarterdeckHalf > 2.6) Window((side * 1.55 - 0.32, side * 1.55 + 0.32), (floor + height * 0.42, floor + height * 0.88), (x, y, off) => new(x, y, z + off), 0.06, 0.03, 0.06);
        }
    }

    private void DrawHatch()
    {
        double z = 2.0 * _s, y = _hull.Deck(z);
        Kit.AddSpace(new(Body, new(0, -_draught * 0.4, z), D.Width * 0.8, y - 0.15 + _draught * 0.4, 12 * _s) { Kind = "hold", Open = false });
        Kit.Box(Body, new(0, y + 0.12, z), 2.2 * _b, 0.36, 2.4 * _s, Material.Wood);
        if (!Fine) return;
        foreach (int o in new[] { -1, 0, 1 })
        {
            Kit.Box(Body, new(o * 0.62 * _b, y + 0.31, z), 0.1, 0.05, 2.1 * _s, Material.WoodPale);
            Kit.Box(Body, new(0, y + 0.315, z + o * 0.68 * _s), 1.9 * _b, 0.05, 0.1, Material.WoodPale);
        }
    }

    /// <summary>Barrels, a chest that is certainly full, and the capstan.</summary>
    private void DrawDeckGear()
    {
        double x = _hull.Half(-3.4 * _s, _hull.Rail(-3.4 * _s)) - 0.75;
        foreach (var (xb, place) in new[] { (x, -3.3), (x - 0.05, -2.45), (-x, -3.0), (x - 0.75, -2.9) }) Barrel(xb, _hull.Deck(place * _s), place * _s);

        double z = -4.6 * _s, y = _hull.Deck(z);
        Kit.Box(Body, new(-0.9, y + 0.24, z), 0.95, 0.48, 0.6, Material.Wood);
        Kit.Box(Body, new(-0.9, y + 0.5, z), 0.8, 0.12, 0.46, Material.Gilt, 0.05);
        Kit.Box(Body, new(-0.9, y + 0.78, z - 0.36), 0.95, 0.56, 0.16, Material.Wood, 0.04);
        if (Fine) foreach (double xs in new[] { -1.2, -0.6 }) Kit.Box(Body, new(xs, y + 0.25, z), 0.08, 0.5, 0.63, Material.Gilt);

        double zc = 8.6 * _s, yc = _hull.Deck(zc);
        Vec3 Up(double h) => new(0, yc + h, zc);
        string capstan = Kit.AddNode(new("Capstan", Body, Up(0)) { Part = "winch", Spin = Vec3.Up, Run = 0.5 });
        Kit.Tube(capstan, [Up(0), Up(0.2), Up(0.65), Up(0.7), Up(0.95)], [0.42, 0.26, 0.26, 0.4, 0.4], Material.Wood, Fine ? 10 : 6);
        if (!Fine) return;
        for (int i = 0; i < 3; i++)
        {
            double a = i / 3.0 * Math.PI, xa = Math.Cos(a) * 1.15, za = Math.Sin(a) * 1.15;
            Kit.Tube(capstan, [new(xa, yc + 0.83, zc + za), new(-xa, yc + 0.83, zc - za)], 0.035, Material.WoodPale, 4);
        }
    }
}
