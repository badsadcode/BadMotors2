namespace BadMotors.Core;

/// <summary>A diesel-electric submarine, drawn on the surface. She sinks until only the raised periscope looks out, see <see cref="VehicleData.Dive"/>.</summary>
internal sealed class Submarine(BodyKit kit) : SailingKit(kit)
{
    // Sixteen beats: level, down, a look round at periscope depth, up again. They fit the depths in Motion.
    private static readonly double[] Planes = [0, 0, 1, 1, 0.6, 0, -0.4, 0, 0, 0, 0, -1, -1, -0.3, 0.3, 0];
    private static readonly double[] Scope = [0, 0, 0, 0, 0, 0.3, 1, 1, 1, 1, 1, 0.3, 0, 0, 0, 0];
    private static readonly double[] LookRound = [0, 0, 0, 0, 0, 0, 0, 1, 1, -1, -1, 0, 0, 0, 0, 0];
    private static readonly double[] Helm = [0, 0, 0, 0.3, 0.3, 0, 0, 0, -0.4, -0.4, 0, 0, 0, 0.3, 0, 0];

    /// <summary>The section of the sail seen from above: how far along, and how wide.</summary>
    private static readonly (double Along, double Wide)[] SailSection = [(0, 0), (0.04, 0.42), (0.14, 0.82), (0.3, 1), (0.55, 0.92), (0.8, 0.52), (1, 0.07)];
    private static readonly Func<double, double> SailWidth = Curve(SailSection);

    private double _s, _b, _h, _draught, _bow, _stern;
    /// <summary>The pressure hull: half its height, the height of its middle, and the stretch where it has its full girth.</summary>
    private double _halfHeight, _middle, _thickFrom, _thickTo;
    /// <summary>The casing: its ends, the height of its deck, half its width and its height at a place.</summary>
    private double _casingBack, _casingFront, _deck;
    private Func<double, double> _casingHalf = null!, _casingY = null!;
    /// <summary>The sail: where it begins, its length, half its width, and its top.</summary>
    private double _sailFront, _sailLength, _sailHalf, _sailTop;

    /// <summary>Straight lines through (place, value). Outside them the value stays.</summary>
    private static Func<double, double> Curve((double At, double Value)[] keys) => x =>
    {
        int i = Math.Clamp(Array.FindIndex(keys, k => k.At >= x), 1, keys.Length - 1);
        var (a, b) = (keys[i - 1], keys[i]);
        return Maths.Lerp(a.Value, b.Value, Maths.Clamp((x - a.At) / (b.At - a.At), 0, 1));
    };

    public Drawn Draw()
    {
        (_s, _b, _h, _draught) = (D.Length / 34, D.Width / 4.3, D.Height / 6.6, D.Draught!.Value);
        (_bow, _stern) = (D.Length / 2, -D.Length / 2);
        double back = 0.95 * _h; // how far her back is above the water
        (_halfHeight, _middle) = ((_draught + back) / 2, (back - _draught) / 2);
        (_thickFrom, _thickTo) = (_stern + 12.5 * _s, _bow - 5.0 * _s);
        _deck = back + 0.42 * _h;
        (_casingBack, _casingFront) = (_stern + 6.0 * _s, _bow - 1.5 * _s);
        (_sailFront, _sailLength, _sailHalf, _sailTop) = (4.4 * _s, 7.2 * _s, 0.72 * _b, _deck + 2.75 * _h);

        var skin = DrawHull();
        DrawCasing();
        DrawSail();
        double rise = 2.3 * _h;
        DrawMasts(rise);
        DrawHatches();
        DrawNose();
        DrawFins();
        DrawDeckFittings();
        var drawn = Afloat(0.649, Kit.Car.Mesh.Rim(skin).Count, MakeShape());
        return drawn with { Data = drawn.Data! with { Dive = Maths.Fixed(_sailTop + rise - 0.25, 2) } };
    }

    // ---------------------------------------------------------------- hull

    /// <summary>Girth of the pressure hull, as a share: a round nose, a long middle, a tail that runs out to the screw.</summary>
    private double Girth(double z)
    {
        double tail = _stern + 0.55 * _s;
        return z > _thickTo ? Math.Sqrt(Math.Max(0, 1 - Math.Pow((z - _thickTo) / (_bow - _thickTo), 2.2)))
            : z < _thickFrom ? Maths.Lerp(0.13, 1, Math.Pow(Math.Sin(Maths.Clamp((z - tail) / (_thickFrom - tail), 0, 1) * Math.PI / 2), 1.15))
            : 1;
    }

    /// <summary>Height of her back.</summary>
    private double Back(double z) => _middle + _halfHeight * Girth(z);

    /// <summary>How far the hull reaches to the side at a point.</summary>
    private double Reach(double z, double y)
    {
        double f = Girth(z), q = (y - _middle) / (_halfHeight * f);
        return Math.Abs(q) >= 1 ? 0 : Half * f * Math.Sqrt(1 - q * q);
    }

    private List<Face> DrawHull()
    {
        int n = Kit.Car.ByDetail(8, 12, 20);
        double tailEnd = _stern + 0.55 * _s;
        double[] nose = Kit.Car.ByDetail<double[]>([0.42, 0.72, 0.9, 1], [0.3, 0.55, 0.78, 0.93, 1], [0.2, 0.4, 0.58, 0.74, 0.86, 0.94, 0.985, 1]);
        double[] tail = Kit.Car.ByDetail<double[]>([0, 0.3, 0.65], [0, 0.18, 0.4, 0.62, 0.82], [0, 0.1, 0.22, 0.35, 0.5, 0.65, 0.82]);
        double[] places = [.. tail.Select(f => Maths.Lerp(tailEnd, _thickFrom, f)), _thickFrom, Maths.Lerp(_thickFrom, _thickTo, 0.5), _thickTo, .. nose.Select(f => Maths.Lerp(_thickTo, _bow, f))];
        Vec3[] Ring(double z)
        {
            double f = Math.Max(0.05, Girth(z));
            return [.. Enumerable.Range(0, n).Select(i => (double)i / n * Math.PI * 2).Select(a => new Vec3(Math.Cos(a) * Half * f, _middle + Math.Sin(a) * _halfHeight * f, z))];
        }
        var skin = Vintage.Loft(Kit.Car, [.. places.Select(Ring)], i => i < n / 2.0 ? Material.Paint : Material.Antifoul, 42);
        Kit.Claim(skin, Body);
        return skin;
    }

    /// <summary>A flat deck on her back to walk on. The water runs out through the slots in its sides.</summary>
    private void DrawCasing()
    {
        double back = _casingBack, front = _casingFront;
        _casingHalf = Curve([(back, 0.12 * _b), (back + 4 * _s, 0.75 * _b), (0, 0.98 * _b), (front - 5 * _s, 0.95 * _b), (front - 1.2 * _s, 0.6 * _b), (front, 0.14 * _b)]);
        _casingY = Curve([(back, Back(back) + 0.06), (back + 4 * _s, _deck), (front - 3.4 * _s, _deck), (front - 1.2 * _s, Maths.Lerp(Back(front), _deck, 0.62)), (front, Back(front) + 0.05)]);
        double Foot(double z) => Math.Min(Back(z) - 0.75 * _h, _casingY(z) - 0.5);
        Vec3[] Ring(double z)
        {
            double x = _casingHalf(z), y = _casingY(z), low = Foot(z);
            return [new(x + 0.22 * _b, low, z), new(x + 0.08 * _b, y - 0.12, z), new(x - 0.02, y, z), new(-x + 0.02, y, z), new(-x - 0.08 * _b, y - 0.12, z), new(-x - 0.22 * _b, low, z)];
        }
        double[] stops = [back, back + 1.8 * _s, back + 4 * _s, -2 * _s, 3 * _s, front - 5 * _s, front - 2.6 * _s, front - 1.2 * _s, front];
        Kit.Claim(Vintage.Loft(Kit.Car, [.. stops.Where((_, i) => Near || i % 2 == 0).Select(Ring)], i => i == 2 ? Material.DeckGrey : Material.Paint, 30), Body);

        if (Near)
            foreach (int side in CarBuild.BothSides)
                foreach (double z in BodyKit.Spread(back + 3.4 * _s, front - 2.6 * _s, Fine ? 20 : 9))
                {
                    double x = _casingHalf(z), y = _casingY(z), low = Foot(z);
                    Vec3 OnWall(double along, double down) => new(side * (Maths.Lerp(x + 0.08 * _b, x + 0.22 * _b, down) + 0.012), Maths.Lerp(y - 0.12, low, down), z + along * _s);
                    Pane(Body, [OnWall(-0.36, 0.42), OnWall(0.36, 0.42), OnWall(0.36, 0.2), OnWall(-0.36, 0.2)], 0.02, Material.Trim);
                }
        if (Fine)
            foreach (double z in BodyKit.Spread(back + 4.2 * _s, front - 3.5 * _s, 34)) // gratings
                Decal(Body, [.. new[] { -0.07, 0.07 }.Select(o => new[] { -1, 1 }.Select(q => new Vec3(q * (_casingHalf(z) - 0.14), _casingY(z) + 0.012, z + o)).ToArray())], Vec3.Up, Material.Trim);
    }

    // ---------------------------------------------------------------- sail

    /// <summary>How far the sail reaches to the side at a point.</summary>
    private double SailSide(double z, double y)
    {
        double t = Maths.Clamp((y - _deck) / (_sailTop - _deck), 0, 1), cut = 0.3 * _s * t, along = Maths.Clamp((_sailFront - cut - z) / (_sailLength - cut * 1.7), 0, 1);
        return SailWidth(along) * _sailHalf * Maths.Lerp(1, 0.9, t);
    }

    private Vec3 OnSail(int side, double z, double y, double off = 0) => new(side * (SailSide(z, y) + off), y, z);

    /// <summary>A wing on its end, with a little bridge in its top.</summary>
    private void DrawSail()
    {
        (double Along, double Wide)[] section = [.. SailSection.Where((_, i) => Near || (i != 1 && i != 4))];
        Vec3[] Level(double y, double share, double cut)
        {
            Vec3 At((double Along, double Wide) p, int side) => new(side * p.Wide * _sailHalf * share, y, _sailFront - cut - p.Along * (_sailLength - cut * 1.7));
            return [.. section.Select(p => At(p, 1)), .. section[1..].Reverse().Select(p => At(p, -1))];
        }
        Kit.Claim(Vintage.Loft(Kit.Car, [Level(_deck - 0.45, 1.16, -0.12), Level(_deck + 0.25 * _h, 1, 0), Level(_sailTop - 0.16, 0.9, 0.3 * _s), Level(_sailTop, 0.8, 0.42 * _s)], _ => Material.Paint, 34), Body);

        double w = _sailHalf, top = _sailTop, z = _sailFront - 1.75 * _s;
        if (Opens) Kit.AddPlace(new(Body, new(0, top + 0.02, z + 0.1 * _s), "driver", "stand") { NoDoor = true });
        if (!Near) return;
        Kit.Box(Body, new(0, top + 0.005, z), w * 1.05, 0.03, 1.25 * _s, Material.Trim);
        Kit.Tube(Body, [new(-w * 0.62, top, z - 0.5 * _s), new(-w * 0.62, top + 0.05, z + 0.4 * _s), new(0, top + 0.05, z + 0.85 * _s), new(w * 0.62, top + 0.05, z + 0.4 * _s), new(w * 0.62, top, z - 0.5 * _s)], 0.05, Material.Paint, 5);
        Pane(Body, [new(-w * 0.5, top + 0.05, z + 0.52 * _s), new(w * 0.5, top + 0.05, z + 0.52 * _s), new(w * 0.44, top + 0.42, z + 0.36 * _s), new(-w * 0.44, top + 0.42, z + 0.36 * _s)], 0.02, Material.GlassDark);

        double yw = top - 0.5 * _h;
        foreach (int side in CarBuild.BothSides)
            foreach (var (from, to) in new[] { (0.35, 0.85), (1.0, 1.55) })
            {
                double z0 = _sailFront - from * _s, z1 = _sailFront - to * _s;
                Vec3[] Corners(double off, double more) => [OnSail(side, z0 + more, yw - 0.13 - more, off), OnSail(side, z1 - more, yw - 0.13 - more, off), OnSail(side, z1 - more, yw + 0.15 + more, off), OnSail(side, z0 + more, yw + 0.15 + more, off)];
                Pane(Body, Corners(0.012, 0.03), 0.02, Material.Trim);
                Pane(Body, Corners(0.026, 0), 0.02, Material.GlassDark);
            }
        if (!Fine) return;
        double rung = _sailFront - 6.1 * _s;
        foreach (double y in BodyKit.Spread(_deck + 0.1, top - 0.1, 7))
        {
            double x = SailSide(rung, y);
            Kit.Tube(Body, [new(x - 0.04, y, rung - 0.18), new(x + 0.08, y, rung - 0.18), new(x + 0.08, y, rung + 0.18), new(x - 0.04, y, rung + 0.18)], 0.018, Material.Mechanical, 4);
        }
    }

    /// <summary>Periscope and snorkel slide up; the aerial is always up and gives her height.</summary>
    private void DrawMasts(double rise)
    {
        double top = _sailTop, z = _sailFront - 2.9 * _s;
        string scope = Kit.AddNode(new("Periscope", Body, new(0, top, z)) { Part = "periscope", Joint = new(Vec3.Up, 0, Maths.Fixed(rise, 3), true), Cycle = [.. Scope.Select(q => Maths.Fixed(q * rise, 3))] });
        string head = Kit.AddNode(new("Periscope_Head", scope, new(0, top + 0.35, z)) { Part = "periscope", Joint = new(Vec3.Up, -Math.PI, Math.PI), Cycle = Beats(LookRound, 1.5) });
        Kit.Tube(scope, [new(0, top - rise - 0.1, z), new(0, top + 0.35, z)], 0.09, Material.Rim, 10);
        Kit.Tube(head, [new(0, top + 0.33, z), new(0, top + 0.62, z), new(0, top + 0.68, z)], [0.12, 0.12, 0.07], Material.Mechanical, 10);
        Kit.Box(head, new(0, top + 0.52, z + 0.1), 0.14, 0.13, 0.09, Material.GlassDark);
        Kit.Tube(Body, [new(0, top - 0.05, z), new(0, top + 0.1, z)], 0.17, Material.Trim, 10);

        double zs = _sailFront - 4.0 * _s;
        string snorkel = Kit.AddNode(new("Snorkel", Body, new(0, top, zs)) { Part = "snorkel", Joint = new(Vec3.Up, 0, Maths.Fixed(rise * 0.8, 3), true), Cycle = [.. Scope.Select(q => Maths.Fixed(q * rise * 0.8, 3))] });
        Kit.Tube(snorkel, [new(0, top - rise * 0.8 - 0.1, zs), new(0, top + 0.22, zs)], 0.13, Material.Frame);
        Kit.Box(snorkel, new(0, top + 0.32, zs - 0.05), 0.3, 0.26, 0.52, Material.Frame, 0.05);

        double za = _sailFront - 5.0 * _s, tip = D.Height;
        Kit.Tube(Body, [new(0, top - 0.1, za), new(0, tip - 0.12, za)], [0.05, 0.03], Material.Rim, 6);
        Lantern("Light_Mast", new(0, tip - 0.07, za));
        if (Near) Kit.Tube(Body, [new(0, tip - 0.2, za - 0.3), new(0, tip - 0.2, za + 0.3)], 0.025, Material.Rim, 4);
        foreach (int side in CarBuild.BothSides) NavLight(side, OnSail(side, _sailFront - 1.2 * _s, top - 1.1 * _h), Body);
        if (Near) DrawFlag(za);
    }

    private void DrawFlag(double mast)
    {
        double w = 1.15 * _s, h = 0.72 * _h;
        string flag = Kit.AddNode(new("Flag", Body, new(0, D.Height - 0.25, mast))
        {
            Part = "flag", Joint = new(Vec3.Up, -0.5, 0.5),
            Cycle = [0, 0.2, -0.2, 0.25, 0, -0.2, 0.15, 0, 0.2, -0.2, 0.2, 0, -0.25, 0.2, 0.1, -0.1],
        });
        Vec3 On(double x, double y) => new(0.07 * Math.Sin(x / w * 5) * (x / w), D.Height - 1.02 * _h - 0.1 + y, mast - 0.04 - x);
        Sheet(flag, [.. new[] { 0, 0.5, 1 }.Select(j => Enumerable.Range(0, 7).Select(i => On(i / 6.0 * w, j * h)).ToArray())], 0.02, Material.FlagBlack);
        Emblem(flag, (x, y, off) => On(w * 0.5 + x * h * 0.36, h * 0.55 + y * h * 0.36) + new Vec3(off * 0.6, 0, 0), Material.Plate, Material.FlagBlack, 1, -1);
    }

    // ---------------------------------------------------------------- fittings

    /// <summary>Hatches that open, with a ladder's first rungs in the dark below.</summary>
    private void DrawHatches()
    {
        foreach (var (id, z) in new[] { ("Front", _casingFront - 5.6 * _s), ("Rear", _casingBack + 6.0 * _s) })
        {
            double y = _casingY(z);
            Vec3 Up(double h) => new(0, y + h, z);
            string hatch = Kit.AddNode(new($"Hatch_{id}", Body, new(0, y + 0.1, z - 0.42)) { Part = "hatch", Hinge = new(Vec3.Right, -1.75) });
            Kit.Tube(Body, [Up(-0.05), Up(0.07)], 0.44, Material.Frame, 12);
            Kit.Tube(Body, [Up(0.06), Up(0.078)], 0.36, Material.Trim, 12);
            if (Fine) foreach (double q in new[] { -0.1, 0.12 }) Kit.Box(Body, new(0, y + 0.085, z + q), 0.36, 0.02, 0.04, Material.LightIndicator);
            Kit.Tube(hatch, [Up(0.1), Up(0.16), Up(0.2)], [0.42, 0.42, 0.3], Material.Paint, 12);
            if (Near) Kit.Tube(hatch, [new(-0.14, y + 0.24, z), new(0.14, y + 0.24, z)], 0.03, Material.Rim, 5);
        }
    }

    /// <summary>Four torpedo tubes in the nose, and a sonar dome above it.</summary>
    private void DrawNose()
    {
        if (Near)
        {
            double F(double x, double y, double z) => Math.Pow(x / Half, 2) + Math.Pow((y - _middle) / _halfHeight, 2) + Math.Pow(Math.Max(0, z - _thickTo) / (_bow - _thickTo), 2.2); // 1 on the skin
            foreach (int side in CarBuild.BothSides)
                foreach (double q in new[] { 0.3, -0.3 })
                {
                    const double e = 0.01;
                    double x = 0.33 * Half, y = _middle + q * _halfHeight, z = _bow;
                    while (z > _thickTo && F(x, y, z) > 1) z -= 0.02;
                    double here = F(x, y, z);
                    var out_ = new Vec3(F(x + e, y, z) - here, F(x, y + e, z) - here, F(x, y, z + e) - here).Unit();
                    Vec3 At(double off) => (new Vec3(x, y, z) + out_ * off).OnSide(side);
                    Kit.Tube(Body, [At(-0.25), At(0.03)], 0.34, Material.Mechanical, 12);
                    Kit.Tube(Body, [At(-0.1), At(0.045)], 0.27, q > 0 ? Material.Paint : Material.Antifoul, 12);
                }
        }
        double zd = _bow - 3.4 * _s, yd = _casingY(zd);
        Kit.Tube(Body, [new(0, yd - 0.1, zd), new(0, yd + 0.35, zd), new(0, yd + 0.52, zd), new(0, yd + 0.6, zd)], [0.34, 0.34, 0.25, 0.08], Material.Rubber, 12);
    }

    /// <summary>One end of a fin.</summary>
    /// <param name="At">Its leading edge.</param>
    private readonly record struct Chord(Vec3 At, double Length, double Thickness);

    /// <summary>A fin with a round front and a thin tail between two chords.</summary>
    /// <param name="flat">It lies like a wing instead of standing.</param>
    private void Fin(string part, Chord a, Chord b, bool flat, Material material)
    {
        (double Along, double Out)[] section = [(0, 0), (0.12, 0.7), (0.35, 1), (1, 0.12), (1, -0.12), (0.35, -1), (0.12, -0.7)];
        Vec3[] Ring(Chord c) => [.. section.Select(p =>
        {
            double off = p.Out * c.Thickness / 2;
            return new Vec3(c.At.X + (flat ? 0 : off), c.At.Y + (flat ? off : 0), c.At.Z - p.Along * c.Length);
        })];
        Kit.Claim(Vintage.Loft(Kit.Car, [Ring(a), Ring(b)], _ => material, 40), part);
    }

    /// <summary>A pair of planes folded out at the bow, a cross at the stern, and the screw behind it.</summary>
    private void DrawFins()
    {
        Joint tilting = new(Vec3.Right, -0.45, 0.45);
        double y = _middle, yb = y + 0.5 * _halfHeight, zb = _bow - 6.2 * _s, lead = _bow - 5.6 * _s;
        string front = Kit.AddNode(new("Planes_Front", Body, new(0, yb, zb)) { Part = "plane", Joint = tilting, Cycle = Beats(Planes, 0.35) });
        foreach (int side in CarBuild.BothSides)
        {
            double r = Reach(zb, yb);
            Fin(front, new(new(side * (r - 0.25), yb, lead), 1.5 * _s, 0.2), new(new(side * (r + 1.05 * _b), yb, lead - 0.2 * _s), 1.1 * _s, 0.12), true, Material.Paint);
        }

        double z = _stern + 3.5 * _s, root = Girth(z) * Half, span = 1.75 * _b, hinge = z - 1.15 * _s;
        string rear = Kit.AddNode(new("Planes_Rear", Body, new(0, y, hinge)) { Part = "plane", Joint = tilting, Cycle = Beats(Planes, -0.35) });
        string rudder = Kit.AddNode(new("Rudder", Body, new(0, y, hinge)) { Part = "rudder", Joint = new(Vec3.Up, -0.5, 0.5), Cycle = Beats(Helm, 1) });
        double down = Math.Min(span, _draught + y - 0.05), up = Math.Min(span * 1.15, 1.0 * _h - y); // the lower rudder never goes deeper than the keel
        foreach (int m in CarBuild.BothSides)
        {
            Fin(Body, new(new(m * root * 0.5, y, z + 0.55 * _s), 1.75 * _s, 0.24), new(new(m * span, y, z - 0.1 * _s), 1.05 * _s, 0.14), true, Material.Antifoul);
            Fin(rear, new(new(m * (root * 0.55 + 0.1), y, hinge - 0.03), 0.95 * _s, 0.2), new(new(m * span, y, hinge - 0.03), 0.65 * _s, 0.12), true, Material.Antifoul);
            double tip = m > 0 ? up : down;
            var material = m > 0 ? Material.Paint : Material.Antifoul;
            Fin(Body, new(new(0, y + m * root * 0.5, z + 0.55 * _s), 1.75 * _s, 0.24), new(new(0, y + m * tip, z - 0.1 * _s), 1.05 * _s, 0.14), false, material);
            Fin(rudder, new(new(0, y + m * (root * 0.55 + 0.1), hinge - 0.03), 0.95 * _s, 0.2), new(new(0, y + m * tip, hinge - 0.03), 0.65 * _s, 0.12), false, material);
        }
        double radius = Math.Min(1.15 * _b, down * 0.85);
        Screw("", new(0, y, _stern + Math.Max(0.42 * _s, 0.43 * radius)), radius, 0.3, 0, blades: Fine ? 7 : 5, run: 5);
    }

    /// <summary>Lifelines before and behind the sail, bollards, the anchor.</summary>
    private void DrawDeckFittings()
    {
        if (Fine)
            foreach (var (from, to, posts) in new[] { (_sailFront + 0.9 * _s, _casingFront - 1.6 * _s, 6), (_casingBack + 4.2 * _s, _sailFront - _sailLength - 0.6 * _s, 5) })
                foreach (int side in CarBuild.BothSides)
                    Guard([.. Posts(from, to, posts).Select(z => new Vec3(side * (_casingHalf(z) - 0.06), _casingY(z) - 0.02, z))], 0.75, 1, 0.016);
        foreach (double z in new[] { _casingFront - 3.2 * _s, _casingBack + 5.0 * _s })
            foreach (int side in CarBuild.BothSides) Bollard(new(side * 0.45 * _casingHalf(z), _casingY(z), z), 0.75);
        double za = _bow - 4.0 * _s, ya = _middle + 0.12 * _halfHeight;
        Anchor(new(Reach(za, ya) + 0.02, ya, za), 0.8, 1);
    }

    /// <summary>For physics: a tube with pointed ends.</summary>
    private Hull MakeShape()
    {
        const int n = 8;
        var points = new[] { (_stern, 0.13), (_thickFrom, 1), (_thickTo, 1), (_bow, 0.35) }.SelectMany(p => Enumerable.Range(0, n).SelectMany(i =>
        {
            double a = (i + 0.5) / n * Math.PI * 2;
            return new[] { (float)(Math.Cos(a) * Half * p.Item2), (float)(_middle + Math.Sin(a) * _halfHeight * p.Item2), (float)p.Item1 };
        }));
        var indices = new List<int>();
        for (int r = 0; r < 3; r++)
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n, a = r * n + i, e = r * n + j, c = r * n + n + j, g = r * n + n + i;
                indices.AddRange([a, e, c, a, c, g]);
            }
        for (int i = 1; i + 1 < n; i++) indices.AddRange([0, i + 1, i, 3 * n, 3 * n + i, 3 * n + 1 + i]);
        return new([.. points], [.. indices.Select(i => (ushort)i)]);
    }
}
