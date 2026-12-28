namespace BadMotors.Core;

/// <summary>A double-ended car ferry: drive on at one end, off at the other. Both ends are alike, only the wheelhouse looks to +Z.</summary>
internal sealed class CarFerry(BodyKit kit) : SailingKit(kit)
{
    private static readonly (int Way, char Letter)[] Ends = [(1, 'F'), (-1, 'R')];
    /// <summary>How far a stowed ramp leans out, in radians.</summary>
    private const double Lean = 0.24;
    /// <summary>How much is cut off the corners of the saloon.</summary>
    private const double Cut = 0.7;

    private double _s, _b, _h, _draught;
    /// <summary>Length of a ramp, and where the hull ends in front of it.</summary>
    private double _ramp, _end;
    /// <summary>Heights of the car deck, the casings beside it and the sun deck.</summary>
    private double _deck, _casing, _sunDeck;
    /// <summary>Half the length of the casings and of the saloon, half the width of the lanes, and of the saloon.</summary>
    private double _casingHalf, _saloonHalf, _lane, _saloonWidth;
    private Vessel _hull = null!;

    public Drawn Draw()
    {
        (_s, _b, _h, _draught) = (D.Length / 46, D.Width / 13, D.Height / 16.5, D.Draught!.Value);
        _ramp = 5.0 * _s;
        _end = D.Length / 2 - _ramp * Math.Sin(Lean) - 0.17;
        _deck = 1.75 * _h;
        _casing = _deck + 4.75 * _h;
        _sunDeck = _casing + 2.55 * _h;
        (_casingHalf, _saloonHalf, _lane, _saloonWidth) = (8.6 * _s, 8.6 * _s + 0.9 * _s, Half - 1.95 * _b, Half - 0.02);
        _hull = DrawHull();
        DrawCarDeck();
        foreach (var (way, letter) in Ends) DrawRamp(way, letter);
        DrawCasings();
        DrawSaloon();
        DrawSunDeck();
        DrawBridge();
        DrawThrusters();

        double half = Math.Min(_lane - 0.1, Edge(_end) - 0.38), height = _casing - _deck - 0.08, front = _end - 0.4;
        Kit.AddSpace(new(Body, new(0, _deck, 0), half * 2, height, front * 2) { Kind = "deck" });
        var drawn = Afloat(_hull, 0.6);
        return drawn with { Data = drawn.Data! with { Hold = new(Maths.Fixed(_deck, 3), Maths.Fixed(half * 2, 3), Maths.Fixed(front, 3), Maths.Fixed(-front, 3)) { Height = Maths.Fixed(height, 3) } } };
    }

    private double Edge(double z) => _hull.Half(z);

    /// <summary>A width that's the same at both ends: full up to `from` of the way from the middle, with `left` of it at the very end.</summary>
    private static Func<double, double> BothWays(double left, double from, double width) =>
        t => (1 - (1 - left) * Math.Pow(Math.Max(0, Math.Abs(2 * t - 1) - from) / (1 - from), 2)) * width;

    private Vessel DrawHull()
    {
        HullLine Line(double inset, double y, Func<double, double> width, Material below = Material.Antifoul) => new(-_end + inset * _s, _end - inset * _s, Always(y), width, below);
        Func<double, double> Wide(double left, double from, double share)
        {
            var outline = BothWays(left, from, Half);
            return t => outline(t) * share;
        }
        return new(Kit, new()
        {
            Rail = 0.2, RailMaterial = Material.DeckGrey, Wall = Material.DeckGrey,
            Lines =
            [
                Line(0, _deck, BothWays(0.72, 0.5, Half), Material.Paint),
                Line(0.5, 0.7 * _h, Wide(0.7, 0.5, 0.99), Material.Paint),
                Line(2.0, 0.12, Wide(0.62, 0.45, 0.97)),
                Line(6.5, -_draught * 0.75, Wide(0.5, 0.35, 0.88)),
                Line(8.0, -_draught + 0.1, Wide(0.5, 0.35, 0.7)),
                Line(8.0, -_draught, Always(0)),
            ],
            Decks = [new(99, Always(9), Material.DeckGrey, 0)],
        });
    }

    /// <summary>Lanes, bulwarks from the house to the ends, a rubbing strip all the way.</summary>
    private void DrawCarDeck()
    {
        double y = _deck + 0.02;
        void Line((double A, double B) x, (double A, double B) z, Material material = Material.Plate) => Decal(Body, [[new(x.A, y, z.A), new(x.B, y, z.A)], [new(x.A, y, z.B), new(x.B, y, z.B)]], Vec3.Up, material);
        if (Near)
        {
            double e = _end - 1.3 * _s;
            int n = Fine ? 9 : 5;
            foreach (int side in CarBuild.BothSides)
            {
                double x = side * 1.55 * _b, wall = side * (_lane - 0.1);
                for (int i = 0; i < n; i++)
                {
                    double z = Maths.Lerp(-e, e, (i + 0.25) / n);
                    Line((x - 0.07, x + 0.07), (z, z + e / n));
                }
                Line((wall - 0.07, wall + 0.07), (-_casingHalf, _casingHalf), Material.LightIndicator);
            }
            foreach (var (way, _) in Ends) Line((-Edge(_end) + 0.4, Edge(_end) - 0.4), (way * (_end - 0.9 * _s) - 0.12, way * (_end - 0.9 * _s) + 0.12), Material.LightIndicator);
        }
        double[] stations = Posts(_casingHalf - 0.1, _end - 0.3, Kit.Car.ByDetail(3, 5, 8));
        foreach (var (way, _) in Ends)
            foreach (int side in CarBuild.BothSides)
            {
                Vec3 OnEdge(double z, double height, double inside = 0.08) => new(side * (Edge(z) - inside), height, way * z);
                Sheet(Body, [.. new[] { _deck - 0.05, _deck + 1.15 }.Select(h => stations.Select(z => OnEdge(z, h)).ToArray())], 0.12, Material.Paint);
                if (Near) Kit.Tube(Body, [.. stations.Select(z => OnEdge(z, _deck + 1.17))], 0.09, Material.Paint2, 6);
                if (Fine) foreach (double z in BodyKit.Spread(_casingHalf + 1.5 * _s, _end - 2.5 * _s, 4)) Kit.Box(Body, OnEdge(z, _deck + 0.12, 0.02), 0.1, 0.16, 0.8, Material.Trim);
            }
        if (Near) foreach (int side in CarBuild.BothSides) Kit.Tube(Body, [.. _hull.Along(1, 0, 0.05).Select(p => new Vec3(side * p.X, p.Y + 0.45 * _h, p.Z))], 0.13, Material.Rubber, 6);
    }

    /// <summary>A ramp, stowed leaning out. Its inside is the road.</summary>
    private void DrawRamp(int way, char letter)
    {
        double c = Math.Cos(Lean), s = Math.Sin(Lean), length = _ramp, width = Edge(_end) * 2 - 0.55;
        double down = Math.PI / 2 - Lean + Math.Asin(Math.Min(0.5, (_deck - 0.85 * _h) / length)); // until its far end lies on the quay
        Vec3 hub = new(0, _deck - 0.06, way * _end);
        Frame leaning = new(Vec3.Right, new(0, c, way * s), new(0, -way * s, c));
        string ramp = Kit.AddNode(new($"Ramp_{letter}", Body, hub) { Part = "ramp", Hinge = new(Vec3.Right, Maths.Fixed(way * down, 3)) });
        void Put(double x, double along, double out_, double w, double h, double d, Material material) =>
            Kit.Box(ramp, new(x, hub.Y + along * c - out_ * s, hub.Z + along * way * s + out_ * c * way), w, h, d, material, frame: leaning);

        Put(0, length / 2, 0.02, width, length, 0.16, Material.Frame);
        Put(0, length / 2, -0.07, width - 0.5, length - 0.1, 0.05, Material.DeckGrey);
        if (Near)
        {
            foreach (double x in BodyKit.Spread(-width * 0.42, width * 0.42, Fine ? 5 : 3)) Put(x, length * 0.5, 0.2, 0.14, length * 0.94, 0.24, Material.Frame);
            foreach (double share in new[] { 0.12, 0.88 }) Put(0, length * share, 0.18, width * 0.96, 0.16, 0.2, Material.Frame);
            int n = Fine ? 8 : 4;
            for (int i = 0; i < n; i++) Put(Maths.Lerp(-0.5, 0.5, (i + 0.5) / n) * (width - 0.5), length * 0.95, -0.1, (width - 0.5) / n * 0.55, 0.32, 0.03, Material.LightIndicator);
            if (Fine) foreach (double share in BodyKit.Spread(0.12, 0.86, 7)) Put(0, length * share, -0.105, width - 0.7, 0.05, 0.03, Material.Mechanical);
        }
        foreach (int side in CarBuild.BothSides)
        {
            double x = side * (Edge(_end) - 0.17), z = way * (_end - 0.2);
            Kit.Box(Body, new(x, _deck + 1.0 * _h, z), 0.3, 2.1 * _h, 0.34, Material.Paint2, Fine ? 0.04 : 0);
            Lantern($"Light_Ramp_{letter}{CarBuild.Letter(side)}", new(x, _deck + 2.05 * _h + 0.09, z), 0.08, Material.LightTail);
            Bollard(new(side * (Edge(_end - 2.6 * _s) - 0.45), _deck, way * (_end - 2.6 * _s)), 1.1);
        }
    }

    /// <summary>The walls either side of the lanes, with stairs and stores in them.</summary>
    private void DrawCasings()
    {
        double inner = _lane + 0.02, outer = Half - 0.12, width = outer - inner;
        foreach (int side in CarBuild.BothSides)
        {
            double x = side * (inner + outer) / 2;
            Kit.Box(Body, new(x, (_deck + _casing) / 2, 0), width, _casing - _deck + 0.1, _casingHalf * 2, Material.Paint2, 0.12);
            if (Near) Kit.Box(Body, new(x, _deck + 0.45 * _h, 0), width + 0.03, 0.9 * _h, _casingHalf * 2 - 0.3, Material.Paint);
            foreach (double z in new[] { -5.6 * _s, 5.6 * _s })
            {
                WallDoor(side, outer, z, _deck + 0.92 * _h, 1.9);
                WallDoor(-side, -inner + 0.02, z * 0.7, _deck + 0.12, 1.95);
            }
            foreach (double z in BodyKit.Spread(-3.6 * _s, 3.6 * _s, 4)) Porthole(new(side * outer, _deck + 2.4 * _h, z), new(side, 0, 0), 0.24);
            foreach (double z in new[] { -7.4 * _s, 7.4 * _s }) Lifebuoy(new(side * outer, _deck + 2.2 * _h, z), side, 0.4);
        }
    }

    /// <summary>The saloon across both casings.</summary>
    private void DrawSaloon()
    {
        double w = _saloonWidth, end = _saloonHalf;
        House((-end, end), w, (_casing, _sunDeck), (Cut, Cut), Material.Paint2);
        Kit.Box(Body, new(0, _casing + 0.22 * _h, 0), w * 2 + 0.05, 0.3 * _h, (end - Cut * 1.4) * 2, Material.Paint);
        if (Near)
            foreach (int x in new[] { -1, 0, 1 })
                foreach (int z in Fine ? new[] { -6, 0, 6 } : [0]) Kit.Box(Body, new(x * 3.1 * _b, _casing - 0.02, z * _s), 0.25, 0.08, 1.6, Material.Plate); // lamps over the lanes

        (double, double) y = (_casing + 1.0 * _h, _casing + 1.95 * _h);
        int n = Fine ? 7 : 5;
        double room = (w - Cut) * 2, half = room / n * 0.4;
        foreach (int side in CarBuild.BothSides)
        {
            foreach (double z in BodyKit.Spread(-end + 1.9 * _s, end - 1.9 * _s, Fine ? 9 : 6)) Sash(side, w, (z - 0.62 * _s, z + 0.62 * _s), y);
            for (int i = 0; i < n; i++)
            {
                double x = Maths.Lerp(-room / 2, room / 2, (i + 0.5) / n);
                EndSash(side, end, (x - half, x + half), y);
            }
        }
    }

    /// <summary>Rails, benches, boats, rafts and two funnels.</summary>
    private void DrawSunDeck()
    {
        double up = _sunDeck + 0.08, x = _saloonWidth - 0.12, end = _saloonHalf - Cut * 0.9, z = end - 0.12;
        Kit.Box(Body, new(0, _sunDeck + 0.03, 0), _saloonWidth * 2 + 0.12, 0.1, end * 2, Material.DeckGreen);
        foreach (int side in CarBuild.BothSides)
        {
            Guard([.. Posts(-z, z, 9).Select(p => new Vec3(side * x, up, p))], 1.0, 2, 0.03, Material.Plate);
            Guard([.. Posts(-x, x, 7).Select(p => new Vec3(p, up, side * z))], 1.0, 2, 0.03, Material.Plate);
        }
        if (Near)
            foreach (double q in new[] { 5.0, 6.4, 7.8 })
                foreach (int side in CarBuild.BothSides)
                {
                    double zb = q * _s, xb = side * 2.5 * _b;
                    Kit.Box(Body, new(xb, up + 0.42, zb), 2.8 * _b, 0.07, 0.42, Material.WoodPale);
                    Kit.Box(Body, new(xb, up + 0.72, zb - 0.24), 2.8 * _b, 0.3, 0.06, Material.WoodPale);
                    Kit.Box(Body, new(xb, up + 0.2, zb), 2.4 * _b, 0.4, 0.08, Material.Mechanical);
                }
        foreach (var (side, letter) in Sides)
        {
            DrawLifeboat(side, letter, up);
            foreach (double q in new[] { 3.4, 5.0 }) Raft(new(side * (Half - 0.95 * _b), up, q * _s), true);
            double xf = side * 2.3 * _b, zf = -5.6 * _s;
            Funnel((xf, zf), (0.6 * _b, 0.85 * _s), [(-1, -0.5), (-0.5, -1), (0.5, -1), (1, -0.5), (1, 0.6), (0.5, 1), (-0.5, 1), (-1, 0.6)],
                (up + 0 * _h, up + 1.6 * _h, Material.Paint2), (up + 1.6 * _h, up + 2.3 * _h, Material.Paint), (up + 2.3 * _h, up + 2.75 * _h, Material.Trim));
            if (Near) foreach (double q in new[] { -0.35, 0.35 }) Kit.Tube(Body, [new(xf, up + 2.7 * _h, zf + q), new(xf, up + 3.05 * _h, zf + q)], 0.12, Material.Mechanical);
        }
    }

    /// <summary>A lifeboat with a roof, on its two davits.</summary>
    private void DrawLifeboat(int side, char letter, double deck)
    {
        double x = side * (Half - 1.15 * _b), y = deck + 1.0, z = -1.8 * _s, length = 2.6 * _s;
        Vec3[] Ring(double along, double r, double roof) =>
            [.. new[] { (0, -0.62 * r), (0.8 * r, -0.2 * r), (0.86 * r, 0.22 * r), (0.5 * r, 0.22 * r + roof), (-0.5 * r, 0.22 * r + roof), (-0.86 * r, 0.22 * r), (-0.8 * r, -0.2 * r) }.Select(p => new Vec3(x + p.Item1 * _b, y + p.Item2, z + along * length))];
        string boat = Kit.AddNode(new($"Lifeboat_{letter}", Body, new(x, y, z)) { Part = "lifeboat" });
        Kit.Claim(Vintage.Loft(Kit.Car, [Ring(1, 0.18, 0.08), Ring(0.72, 0.8, 0.45), Ring(0.2, 1, 0.75), Ring(-0.6, 1, 0.75), Ring(-1, 0.7, 0.35)], _ => Material.LifeOrange, 30), boat);
        if (!Near) return;
        Kit.Box(boat, new(x, y + 0.13, z), 1.8 * _b, 0.07, length * 1.5, Material.Trim);
        foreach (double q in new[] { -0.62, 0.62 })
        {
            double zd = z + q * length;
            Kit.Tube(Body, [new(x - side * 1.1 * _b, deck, zd), new(x - side * 1.05 * _b, y + 1.35, zd), new(x - side * 0.3 * _b, y + 1.85, zd), new(x + side * 0.15, y + 1.8, zd)], 0.08, Material.Plate, 6);
            Kit.Tube(Body, [new(x, y + 1.8, zd), new(x, y + 0.7, zd)], 0.02, Material.Trim, 4);
            Kit.Box(Body, new(x, deck + 0.18, zd), 0.9 * _b, 0.36, 0.14, Material.Mechanical);
        }
    }

    /// <summary>The wheelhouse on its own step, mast and radar on the roof.</summary>
    private void DrawBridge()
    {
        double deck = _sunDeck + 0.08, half = 2.5 * _b, front = 3.4 * _s, length = 4.4 * _s, floor = deck + 1.0 * _h, height = 2.35 * _h, roof = floor + height, mast = front - length * 0.55;
        House((front - length - 0.5, front + 0.35), half + 0.35, (deck, floor), (0.5, 0.3), Material.Paint2);
        DrawWheelhouse(new(front, length, half, floor, height) { Sill = 0.8 * _h, Taper = -0.1, Lean = 0.22, Bow = 0.2, Cuts = [-1, -0.95, -0.56, -0.19, 0.19, 0.56, 0.95, 1] });
        Kit.Tube(Body, [new(0, roof - 0.05, mast), new(0, D.Height - 0.2, mast)], [0.11, 0.06], Material.Plate);
        Lantern("Light_Mast", new(0, D.Height - 0.09, mast), 0.09);
        Radar(new(0, roof, front - 1.0 * _s), 1.9);
        if (Near) Kit.Box(Body, new(0, Maths.Lerp(roof, D.Height, 0.6), mast), 1.8, 0.07, 0.07, Material.Plate);
        foreach (int side in CarBuild.BothSides)
        {
            NavLight(side, new(side * (half + 0.16), roof - 0.4, front - 0.6), Body);
            Lantern($"Headlight_Search_{CarBuild.Letter(side)}", new(side * half * 0.7, roof + 0.12, front - 0.1), 0.13);
        }
    }

    /// <summary>One under each end. The whole leg turns, so she goes sideways as easily as forwards.</summary>
    private void DrawThrusters()
    {
        foreach (var (way, letter) in Ends)
        {
            double z = way * (_end - 4.4 * _s), r = Math.Min(0.8, _draught * 0.29), y = -_draught + r + 0.06;
            string leg = Kit.AddNode(new($"Thruster_{letter}", Body, new(0, y, z)) { Part = "thruster", Joint = new(Vec3.Up, -Math.PI, Math.PI), Cycle = [.. HelmBeats(0.7).Select(q => q * way + 0.0)] });
            Kit.Tube(leg, [new(0, y, z), new(0, 0.35, z)], [0.2, 0.34], Material.Antifoul, 9);
            Kit.Tube(leg, [new(0, y, z + 0.62), new(0, y, z + 0.35), new(0, y, z - 0.5)], [0.08, 0.27, 0.2], Material.Antifoul, 9);
            Screw($"_{letter}", new(0, y, z - 0.56), r, 0, 0, parent: leg);
        }
    }
}
