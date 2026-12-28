namespace BadMotors.Core;

/// <summary>A cog, the tub that carried half the Baltic: straight posts, a flat floor, high sides of broad planks, a castle at each end and one square sail.</summary>
internal sealed class BalticCog(BodyKit kit) : WoodenShipKit(kit)
{
    private double _s, _b, _h, _draught, _end, _postTop;
    /// <summary>The castles: their ends and the height of their floors.</summary>
    private double _sternCastleFront, _sternCastle, _bowCastleBack, _bowCastleFront, _bowCastle;
    private Vessel _hull = null!;

    private int Segments => Kit.Car.ByDetail(5, 6, 10);
    /// <summary>The posts lean out.</summary>
    private double Stem(double y) => _end - 0.2 - (_postTop - y) * (4.6 * _s) / (_postTop + _draught);
    private double Stern(double y) => -_end + 1.0 * _s + (_postTop - y) * (1.7 * _s) / (_postTop + _draught);

    public Drawn Draw()
    {
        (_s, _b, _h, _draught, _end) = (D.Length / 23.5, D.Width / 7.4, D.Height / 20, D.Draught!.Value, D.Length / 2);
        _postTop = 5.0 * _h;
        _hull = DrawHull();
        DrawPosts();
        DrawRudder();
        DrawCastles();
        DrawRigging();
        Kit.AddSpace(new(Body, new(0, -_draught * 0.4, 0), D.Width * 0.8, _hull.Deck(0) - 0.15 + _draught * 0.4, 12 * _s) { Kind = "hold", Open = false });
        if (Near) DrawFreight();
        foreach (int side in CarBuild.BothSides)
        {
            double z = _end - 4.4 * _s;
            Anchor(_hull.Skin(side, z, _hull.Rail(z) - 0.75 * _h, 0.16), 1.25, side);
        }
        return Afloat(_hull, 0.3544);
    }

    // ---------------------------------------------------------------- hull

    private Vessel DrawHull()
    {
        PlankEdge[] all = [new(0, 0.97), new(0.15, 1), new(0.3, 1), new(0.45, 0.985), new(0.6, 0.94), new(0.75, 0.84), new(0.9, 0.62), new(0.965, 0.4), new(1, 0)];
        PlankEdge[] edges = Near ? all : [all[0], all[2], all[4], .. all[6..]];
        int painted = Near ? 2 : 1;
        Func<double, double> full = Vessel.Outline(0, 0.4, 0.52, 2.7), wet = Vessel.Outline(0, 0.5, 0.42, 2.0);
        return Clinker(new()
        {
            Edges = edges,
            Paint = i => i < painted ? Material.Paint : i < painted * 2 ? Material.Wood : Material.Tarred,
            Rail = t => _h * (3.05 + 1.35 * (t < 0.42 ? Math.Pow((0.42 - t) / 0.42, 2) * 0.75 : Math.Pow((t - 0.42) / 0.58, 2))),
            Stem = Stem,
            Stern = Stern,
            Outline = i => i < edges.Length * 0.45 ? full : wet,
            Lap = 0.06,
            RailWidth = 0.1,
            Decks = [new(99, Always(1.75 * _h), Material.WoodPale, 0.02)],
        });
    }

    private void DrawPosts()
    {
        Kit.Beam(Body, [.. new[] { -_draught, 0.5 * _h, _postTop }.Select(y => new BeamStation(new(Stem(y) + 0.2, y), new(Stem(y) - 0.22, y), 0.17))], Material.Tarred);
        Kit.Beam(Body, [.. new[] { -_draught, 0.5 * _h, _postTop - 0.4 * _h }.Select(y => new BeamStation(new(Stern(y) + 0.2, y), new(Stern(y) - 0.16, y), 0.17))], Material.Tarred);
        if (!Near) return;
        foreach (double z in new[] { -5.2, -1.9, 1.6, 5.0 }) // the ends of the deck beams
            foreach (int side in CarBuild.BothSides) Kit.Box(Body, _hull.Skin(side, z * _s, 1.55 * _h, 0.06), 0.34, 0.3, 0.3, Material.Tarred, Fine ? 0.04 : 0);
    }

    /// <summary>The rudder hangs on the sternpost, with a long tiller under the castle.</summary>
    private void DrawRudder()
    {
        double low = -_draught + 0.05, high = _hull.Rail(-_end + 1.6 * _s) + 0.35 * _h;
        double Hinge(double y) => Stern(y) - 0.18;
        var lean = new Vec3(0, high - low, Stern(high) - Stern(low)).Unit();
        string rudder = Kit.AddNode(new("Rudder", Body, new(0, low, Hinge(low))) { Part = "rudder", Joint = new(new(0, Maths.Fixed(lean.Y, 4), Maths.Fixed(lean.Z, 4)), -0.6, 0.6), Cycle = HelmBeats(0.4) });
        Kit.Plate(rudder, [new(Hinge(low), low), new(Hinge(low) - 1.0 * _s, low), new(Hinge(0.2 * _h) - 0.85 * _s, 0.2 * _h), new(Hinge(high) - 0.32 * _s, high), new(Hinge(high), high)], -0.09, 0.09, Material.Tarred);
        double z = Hinge(high), tiller = z + 3.2 * _s;
        Kit.Tube(rudder, [new(0, high - 0.12, z - 0.2), new(0, high - 0.05, z + 1.2 * _s), new(0, high - 0.25, tiller)], [0.09, 0.08, 0.05], Material.Wood, Segments);
        if (Opens) Kit.AddPlace(new(Body, new(0.45, _hull.Deck(tiller), tiller), "driver", "stand"));
        if (!Fine) return;
        foreach (double share in new[] { 0.15, 0.5, 0.85 })
        {
            double y = Maths.Lerp(low, high, share);
            Kit.Box(rudder, new(0, y, Hinge(y) - 0.02), 0.24, 0.1, 0.5, Material.Mechanical);
        }
    }

    // ---------------------------------------------------------------- castles

    private void DrawCastles()
    {
        double w = Half;
        (_sternCastleFront, _sternCastle) = (-_end + 5.9 * _s, _hull.Rail(-_end + 1.4 * _s) + 1.05 * _h);
        (_bowCastleBack, _bowCastleFront) = (_end - 4.6 * _s, _end - 1.0 * _s);
        _bowCastle = _hull.Rail(_bowCastleFront) + 0.75 * _h;
        DrawCastle((-_end + 0.1, _sternCastleFront), (w * 0.62, w * 0.93), _sternCastle);
        DrawCastle((_bowCastleBack, _bowCastleFront), (w * 0.72, w * 0.36), _bowCastle);

        (double Z, double X, double Top)[] posts =
        [
            (_sternCastleFront - 0.25, w * 0.88, _sternCastle), (-_end + 3.0 * _s, w * 0.72, _sternCastle),
            (_bowCastleBack + 0.2, w * 0.66, _bowCastle), (_bowCastleFront - 0.5 * _s, w * 0.38, _bowCastle),
        ];
        foreach (int side in CarBuild.BothSides)
            foreach (var (z, x, top) in posts)
            {
                double foot = _hull.Rail(z) - 0.12, inside = Math.Min(x, Math.Max(0.1, _hull.Half(z, foot) - 0.14));
                Kit.Tube(Body, [new(side * inside, foot, z), new(side * x, top - 0.1, z)], 0.12, Material.Wood, Segments);
            }
        if (Near) DrawLadder(w * 0.45, _sternCastleFront + 0.15);
    }

    /// <summary>A floor, and a parapet with teeth all round.</summary>
    private void DrawCastle((double Back, double Front) z, (double Back, double Front) half, double y)
    {
        const double height = 0.72, tooth = 0.42;
        (double X, double Z)[] corners = [(half.Front, z.Front), (half.Back, z.Back), (-half.Back, z.Back), (-half.Front, z.Front)];
        Kit.FlatPlate(Body, corners, y - 0.14, y, Material.WoodPale);
        for (int i = 0; i < 4; i++)
        {
            var (a, c) = (corners[i], corners[(i + 1) % 4]);
            double length = Maths.Hypot(c.X - a.X, c.Z - a.Z);
            Vec3 along = new((c.X - a.X) / length, 0, (c.Z - a.Z) / length);
            Frame frame = new(along, Vec3.Up, new(-along.Z, 0, along.X));
            Vec3 At(double share, double h) => new(Maths.Lerp(a.X, c.X, share), h, Maths.Lerp(a.Z, c.Z, share));
            Kit.Box(Body, At(0.5, y + height / 2 - 0.12), length + 0.1, height + 0.1, 0.1, Material.Paint, frame: frame);
            int n = (int)Math.Max(2, Maths.Round(length / 1.05));
            for (int q = 0; q < n; q++) Kit.Box(Body, At((q + 0.5) / n, y + height + tooth / 2 - 0.08), length / n * 0.58, tooth, 0.1, Material.Paint, frame: frame);
            if (Near) Kit.Box(Body, At(0.5, y - 0.1), length + 0.2, 0.16, 0.16, Material.Wood, frame: frame);
        }
    }

    private void DrawLadder(double x, double z)
    {
        const int rungs = 6;
        double foot = _hull.Deck(z + 1.2), top = _sternCastle;
        foreach (double o in new[] { -0.32, 0.32 }) Kit.Tube(Body, [new(x + o, foot, z + 1.25), new(x + o, top + 0.1, z)], 0.05, Material.Wood, 4);
        if (!Fine) return;
        for (int i = 1; i <= rungs; i++)
        {
            double f = i / (rungs + 0.6), y = Maths.Lerp(foot, top, f), zr = z + 1.25 * (1 - f);
            Kit.Tube(Body, [new(x - 0.32, y, zr), new(x + 0.32, y, zr)], 0.035, Material.WoodPale, 4);
        }
    }

    // ---------------------------------------------------------------- rigging

    /// <summary>One thick mast with a basket for the lookout, and one sail with a cog on it.</summary>
    private void DrawRigging()
    {
        double z = 0.6 * _s, top = D.Height - 1.3, yard = 14.6 * _h, foot = 5.9 * _h, basket = 16.4 * _h, wide = Maths.Clamp(_b, 0.85, 1.2);
        Mast((_hull.Deck(z) - 0.1, top), z, 0.32, yard);
        Vec3 Up(double h) => new(0, basket + h, z);
        Kit.Tube(Body, [Up(-0.5), Up(0), Up(0.06), Up(0.95)], [0.3, 0.72, 0.72, 0.95], Material.Wood, Segments);
        if (Near) Kit.Tube(Body, [Up(0.955), Up(0.975)], 0.84, Material.Trim, Segments);

        var cells = Kit.Car.ByDetail((4, 3), (6, 4), (8, 6));
        var sail = Square((5.1 * wide, 4.75 * wide), (foot, yard - 0.05), z + 0.42, 1.7 * _s);
        DrawCogwheel(Yard("Yard", yard, z + 0.1, 5.2 * wide, sail, cells), 2.35 * Math.Min(wide, _h), (x, y, off) =>
        {
            double v = 0.5 + y / (yard - foot);
            return sail(x / (Maths.Lerp(5.1, 4.75, v) * wide), v) + new Vec3(0, 0, off);
        });

        foreach (int side in CarBuild.BothSides)
        {
            Shrouds(new(side * 0.25, basket - 0.4, z - 0.1), [.. new[] { -0.3, -1.1, -1.9, -2.7 }.Select(o => _hull.Skin(side, z + o * _s, _hull.Rail(z + o * _s) - 0.1, 0.1))], 10);
            Rope(new(side * 5.05 * wide, yard, z + 0.4), new(side * Half * 0.8, _sternCastle + 0.4, _sternCastleFront - 0.4), 0.026);
        }
        Vec3 head = new(0, top - 0.4, z);
        Rope(head, new(0, _postTop - 0.05, Stem(_postTop)), 0.034);
        Rope(head, new(0, _sternCastle + 0.5, -_end + 0.2), 0.03);
        DrawPennant(z, top);
    }

    /// <summary>A cog's cog.</summary>
    private void DrawCogwheel(string yard, double radius, EmblemPlace at)
    {
        int n = Near ? 32 : 16;
        Vec3[] Ring(Func<int, double> r, double off) => [.. Enumerable.Range(0, n + 1).Select(i =>
        {
            double a = (double)i / n * Math.PI * 2;
            return at(Math.Cos(a) * r(i), Math.Sin(a) * r(i), off);
        })];
        foreach (int side in CarBuild.BothSides) Decal(yard, [Ring(_ => radius * 0.42, side * 0.09), Ring(i => radius * (i % 4 < 2 ? 1 : 0.76), side * 0.09)], new(0, 0, side), Material.Frame);
    }

    private void DrawPennant(double z, double mastTop)
    {
        double y = D.Height - 0.03;
        string pennant = Kit.AddNode(new("Pennant", Body, new(0, y, z)) { Part = "flag", Joint = Flagpole, Cycle = Flutter });
        Kit.Tube(Body, [new(0, mastTop - 0.1, z), new(0, D.Height, z)], 0.05, Material.Wood, 5);
        int n = Near ? 7 : 3;
        Vec3[] Row(int q) => [.. Enumerable.Range(0, n + 1).Select(i =>
        {
            double f = (double)i / n;
            return new Vec3(0.2 * Math.Sin(f * 8) * f, y - 0.95 + q * Maths.Lerp(0.47, 0.12, f) + 0.35 * f, z + 0.05 + f * 3.6 * _s);
        })];
        Sheet(pennant, [Row(0), Row(1)], 0.03, Material.Frame);
        Sheet(pennant, [Row(1), Row(2)], 0.03, Material.Plate);
    }

    // ---------------------------------------------------------------- on deck

    /// <summary>What pays for it all: barrels of herring and bales. In front of the mast a windlass, behind it the hatch.</summary>
    private void DrawFreight()
    {
        double y = _hull.Deck(0), x = Half * 0.55;
        foreach (var (xb, z) in new[] { (x, -2.6), (x, -1.8), (x - 0.78, -2.2), (-x, -3.0), (-x, 3.3), (-x + 0.75, 3.0) }) Barrel(xb, y, z * _s);
        foreach (var (xb, z, width, length) in new[] { (-x + 0.1, -1.6, 1.1, 0.8), (x - 0.05, 3.0, 1.0, 1.3), (-x + 0.2, -0.6, 0.9, 0.7) })
        {
            Kit.Box(Body, new(xb, y + 0.36, z * _s), width, 0.72, length, Material.Sailcloth, 0.12);
            if (Fine) Kit.Box(Body, new(xb, y + 0.36, z * _s), width + 0.03, 0.75, 0.05, Material.Rope);
        }

        double zw = 4.6 * _s, yw = y + 0.65, half = Math.Min(1.5, Half * 0.5);
        string windlass = Kit.AddNode(new("Windlass", Body, new(0, yw, zw)) { Part = "winch", Spin = Vec3.Right, Run = 0.5 });
        Kit.Tube(windlass, [new(-half, yw, zw), new(half, yw, zw)], 0.2, Material.Wood);
        if (Fine) Kit.Tube(windlass, [new(-0.5, yw, zw), new(0.5, yw, zw)], 0.25, Material.Rope);
        foreach (int side in CarBuild.BothSides) Kit.Box(Body, new(side * (half + 0.08), y + 0.45, zw), 0.2, 0.95, 0.34, Material.Wood);
        foreach (double a in new[] { 0, 1.57 }) Kit.Tube(windlass, [new(half * 0.75, yw - Math.Cos(a) * 0.6, zw - Math.Sin(a) * 0.6), new(half * 0.75, yw + Math.Cos(a) * 0.6, zw + Math.Sin(a) * 0.6)], 0.035, Material.WoodPale, 4);

        Kit.Box(Body, new(0, y + 0.1, -0.9 * _s), 2.0 * _b, 0.26, 1.7 * _s, Material.Wood);
        foreach (double o in new[] { -0.5, 0, 0.5 }) Kit.Box(Body, new(o * 1.2 * _b, y + 0.24, -0.9 * _s), 0.12, 0.05, 1.6 * _s, Material.WoodPale);
    }
}
