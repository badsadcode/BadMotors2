namespace BadMotors.Core;

/// <summary>
/// A container ship with her own cranes. The ship stretches with the sliders, the boxes never do: they're always 12.19 m long.
/// So a longer ship gets more bays, a wider one more rows, and a higher bridge lets them pile up higher.
/// </summary>
internal sealed class ContainerShip(BodyKit kit) : SailingKit(kit)
{
    /// <summary>Between two bays, and where a crane stands.</summary>
    private const double Gap = 1.35, CraneGap = 4.4;

    private double _s, _b, _h, _draught, _bow, _stern;
    /// <summary>The main deck, the rail of the raised foredeck and where that begins.</summary>
    private double _deck, _foredeck, _foredeckBack;
    /// <summary>The floor of the bridge, and the ends of the house below it with half its width.</summary>
    private double _bridge, _houseBack, _houseFront, _houseHalf;
    private Vessel _hull = null!;

    private double ForedeckFloor => _foredeck - 1.1 * _h;

    public Drawn Draw()
    {
        (_s, _b, _h, _draught) = (D.Length / 150, D.Width / 23, D.Height / 34, D.Draught!.Value);
        (_bow, _stern) = (D.Length / 2, -D.Length / 2);
        _deck = 5.4 * _h;
        (_foredeck, _foredeckBack) = (_deck + 3.9 * _h, _bow - 15.5 * _s);
        (_bridge, _houseBack, _houseFront, _houseHalf) = (_deck + 16.8 * _h, _stern + 12.4 * _s, _stern + 24.2 * _s, 8.4 * _b);
        _hull = DrawHull();
        DrawBulb();
        double screw = Math.Min(2.7, _draught * 0.33);
        Screw("", new(0, -_draught + screw + 0.35, _stern + 7.2 * _s), screw, 7.5 * _s, Math.Min(screw * 1.25, 3.4), blades: 5, run: 2.5);
        DrawContainers();
        DrawHouse();
        DrawBridge();
        DrawFunnel();
        DrawLifeboat();
        DrawDeckFittings();
        return Afloat(_hull, 0.695);
    }

    // ---------------------------------------------------------------- hull

    /// <summary>Long straight sides, a flared bow, a flat stern that hangs over the screw.</summary>
    private Vessel DrawHull()
    {
        double w = Half, step = 2.2 * _s;
        double Rail(double t)
        {
            double z = Maths.Lerp(_stern, _bow, t);
            return Maths.Lerp(_deck, _foredeck + 0.7 * _h * Maths.Clamp((z - _foredeckBack) / (_bow - _foredeckBack), 0, 1), Maths.Clamp((z - _foredeckBack) / step, 0, 1));
        }
        var full = Vessel.Outline(0.9, 0.12, 0.76, 2.5);
        var side = Vessel.Outline(0.84, 0.16, 0.72, 2.2);
        var water = Vessel.Outline(0.62, 0.24, 0.68, 1.9);
        var low = Vessel.Outline(0.12, 0.34, 0.62, 1.7);
        var flat = Vessel.Outline(0.08, 0.36, 0.6, 1.6);
        return new(Kit, new()
        {
            Rail = 0.3, RailMaterial = Material.Paint,
            Cuts = [_foredeckBack + step],
            Lines =
            [
                new(_stern, _bow, Rail, t => full(t) * w, Material.Paint),
                new(_stern + 0.5 * _s, _bow - 3.2 * _s, Always(2.6 * _h), t => side(t) * w, Material.Paint),
                new(_stern + 2.2 * _s, _bow - 5.6 * _s, Always(0.45), t => water(t) * w * 0.998),
                new(_stern + 13 * _s, _bow - 6.4 * _s, Always(-_draught * 0.78), t => low(t) * w * 0.985),
                new(_stern + 15 * _s, _bow - 7.0 * _s, Always(-_draught + 0.12), t => flat(t) * w * 0.86),
                new(_stern + 15 * _s, _bow - 7.0 * _s, Always(-_draught), Always(0)),
            ],
            Decks = [new(_foredeckBack, Always(99), Material.DeckGreen, 0), new(999, Always(ForedeckFloor), Material.DeckGreen, 0)],
        });
    }

    /// <summary>The bulb under the bow.</summary>
    private void DrawBulb()
    {
        double y = -_draught * 0.56, r = _draught * 0.3;
        int n = Kit.Car.ByDetail(6, 8, 14);
        Vec3[] Ring(double z, double share) => [.. Enumerable.Range(0, n).Select(i => (double)i / n * Math.PI * 2).Select(a => new Vec3(Math.Cos(a) * r * 0.82 * share, y + Math.Sin(a) * r * share, _bow + z * _s))];
        Kit.Claim(Vintage.Loft(Kit.Car, [Ring(-13, 0.75), Ring(-6, 1), Ring(-3.2, 0.9), Ring(-1.8, 0.62), Ring(-1.1, 0.25)], _ => Material.Antifoul, 40), Body);
    }

    // ---------------------------------------------------------------- freight

    /// <summary>Bays along the deck, with two wide gaps for the cranes.</summary>
    private void DrawContainers()
    {
        double floor = _deck + 1.75 * _h, back = _stern + 26.5 * _s, room = _foredeckBack - 1.2 * _s - back;
        int tiers = Math.Clamp((int)Math.Floor((_bridge + 0.6 * _h - floor) / ShipBox.TierHeight), 2, 7), n = 5;
        static double Need(int n) => n * ShipBox.Length + (n - 1) * Gap + 2 * (CraneGap - Gap);
        while (Need(n + 1) <= room) n++;

        int[] cranes = [0, Math.Max(2, n / 2)], held = [.. cranes.Select(i => i + 2)]; // a crane stands in front of its bay, and holds a box over the second one after it
        var bays = new double[n];
        double z = back + (room - Need(n)) / 2;
        for (int i = 0; i < n; i++)
        {
            bays[i] = z + ShipBox.Length / 2;
            z += ShipBox.Length + (cranes.Contains(i) ? CraneGap : Gap);
        }

        int boxes = n * tiers * (int)Math.Floor(D.Width / ShipBox.RowWidth), folds = (int)Maths.Clamp(Maths.Round(260.0 / (n * tiers)), 4, 10); // a bigger ship has more boxes, so each gets less
        var stack = new ContainerStacks(Kit, folds, !Near || boxes > 380);
        for (int i = 0; i < n; i++)
        {
            double at = bays[i], end = _hull.Half(at + ShipBox.Length / 2, 99);
            int rows = (int)Math.Floor((Math.Min(end, _hull.Half(at - ShipBox.Length / 2, 99)) * 2 - 0.3) / ShipBox.RowWidth);
            if (rows % 2 == 0) rows--;
            bool isHeld = held.Contains(i);
            int most = tiers - (i == n - 1 && !isHeld ? 2 : i == n - 2 && !isHeld ? 1 : 0), middle = (rows - 1) / 2;
            int[] tall = [.. Enumerable.Range(0, rows).Select(q => isHeld && q == middle ? tiers - 1 : Math.Max(1, most - (ShipBox.Chance(i, q, 90) < 0.22 ? 1 : 0) - (ShipBox.Chance(i, q, 91) < 0.07 ? 1 : 0)))];
            double half = Math.Min(end, Half) - 1.5;
            Kit.Box(Body, new(0, (_deck + floor) / 2 - 0.2, at), half * 2, floor - _deck - 0.3, ShipBox.Length - 0.1, Material.Paint2);
            Kit.Box(Body, new(0, floor - 0.2, at), half * 2 + 0.3, 0.32, ShipBox.Length + 0.2, Material.DeckGrey);
            stack.Draw(i + 1, at, floor, tall, i == 0, i == n - 1);
            Kit.AddSpace(new(Body, new(0, floor, at), rows * ShipBox.RowWidth, tiers * ShipBox.TierHeight, ShipBox.Length) { Kind = "container", Exact = true, Open = true });
            DrawLashing(at, floor, rows, Near && i + 1 < n && !cranes.Contains(i), tiers);
        }

        double top = floor + tiers * ShipBox.TierHeight, reach = CraneGap / 2 + ShipBox.Length * 1.5 + Gap;
        for (int q = 0; q < cranes.Length; q++)
            new DeckCrane(Kit, stack).Draw("BA"[q], bays[cranes[q]] + ShipBox.Length / 2 + CraneGap / 2, _deck - 0.05, top + 3.6, reach, top - 0.03, 1 - q, q == 0 ? Material.BoxBlue : Material.Cargo);
    }

    /// <summary>Posts that carry the outer row, and a bridge to lash the boxes from.</summary>
    private void DrawLashing(double bay, double floor, int rows, bool hasBridge, int tiers)
    {
        if (Fine)
            foreach (int side in CarBuild.BothSides)
                foreach (int q in new[] { -1, 1 }) Kit.Box(Body, new(side * (rows / 2.0 * ShipBox.RowWidth - 0.5), (_deck + floor) / 2, bay + q * (ShipBox.Length / 2 - 0.35)), 0.45, floor - _deck, 0.5, Material.Mechanical);
        if (!hasBridge) return;
        double z = bay + ShipBox.Length / 2 + Gap / 2, x = rows / 2.0 * ShipBox.RowWidth - 0.3, top = floor + ShipBox.TierHeight * Math.Min(2, tiers - 1);
        foreach (int side in CarBuild.BothSides) Kit.Box(Body, new(side * x, (_deck + top) / 2, z), 0.4, top - _deck, 0.7, Material.Paint2);
        foreach (double y in new[] { floor + ShipBox.TierHeight, top }) Kit.Box(Body, new(0, y, z), x * 2, 0.18, 0.8, Material.Paint2);
    }

    // ---------------------------------------------------------------- house

    /// <summary>Six decks of cabins at the stern.</summary>
    private void DrawHouse()
    {
        double x = _houseHalf, back = _houseBack, front = _houseFront, storey = (_bridge - _deck) / 6;
        House((back, front), x, (_deck - 0.05, _bridge), (0.5, 0.5), Material.Paint2);
        if (Near)
            for (int i = 1; i < 6; i++)
            {
                double y = _deck + i * storey, w = 0.36 * _b, h = 0.42 * _h, yw = y + storey * 0.58;
                Kit.Box(Body, new(0, y, back - 0.4), x * 2 + 0.9, 0.14, 1.8 * _s, Material.Paint2);
                int columns = Fine ? 8 : 5;
                (int, double)[] ends = i > 1 ? [(1, front + 0.05), (-1, back - 0.05)] : [(-1, back - 0.05)]; // below that the boxes stand in front of the windows
                for (int q = 0; q < columns; q++)
                    foreach (var (way, z) in ends)
                    {
                        double xw = Maths.Lerp(-x + 1.3 * _b, x - 1.3 * _b, (double)q / (columns - 1));
                        Decal(Body, [[new(xw - w, yw - h, z), new(xw + w, yw - h, z)], [new(xw - w, yw + h, z), new(xw + w, yw + h, z)]], new(0, 0, way), Material.GlassDark);
                    }
                foreach (int side in CarBuild.BothSides)
                    foreach (double z in BodyKit.Spread(back + 1.4 * _s, front - 1.6 * _s, Fine ? 5 : 3))
                    {
                        double xw = side * (x + 0.05);
                        Decal(Body, [[new(xw, yw - h, z - w), new(xw, yw - h, z + w)], [new(xw, yw + h, z - w), new(xw, yw + h, z + w)]], new(side, 0, 0), Material.GlassDark);
                    }
                double rail = back - 1.2 * _s;
                if (Fine) Guard([new(-x - 0.35, y + 0.07, rail), new(0, y + 0.07, rail), new(x + 0.35, y + 0.07, rail)], 1.0, 0, 0.045, Material.Plate);
            }
        foreach (int side in CarBuild.BothSides) WallDoor(side, x, front - 2.5 * _s, _deck + 0.1, 2.1, 0.95);
    }

    /// <summary>The bridge goes across the whole ship. On its roof stand the mast and the radars.</summary>
    private void DrawBridge()
    {
        double front = _houseFront + 0.3 * _s, length = 6.2 * _s, half = 6.6 * _b, height = 2.95 * _h, y = _bridge, roof = y + height;
        Kit.Box(Body, new(0, y + 0.04, front - length / 2 - 0.2), Half * 2 - 0.3, 0.24, length + 0.9, Material.Paint2);
        DrawWheelhouse(new(front, length, half, y + 0.15, height) { Sill = 1.0 * _h, Taper = 0, Lean = 0.25, Bow = 0.1, Cuts = [-1, -0.97, -0.7, -0.42, -0.14, 0.14, 0.42, 0.7, 0.97, 1], IsEmpty = true });
        foreach (var (side, letter) in Sides)
        {
            double x = Half - 0.2, middle = (half + x) / 2;
            Kit.Box(Body, new(side * (middle + 0.15), y + 0.7, front + 0.1), x - half - 0.3, 1.15, 0.12, Material.Paint2);
            Kit.Box(Body, new(side * x, y + 0.7, front - 1.7 * _s), 0.12, 1.15, 3.5 * _s, Material.Paint2);
            Kit.FrontPlate(Body, [(side * _houseHalf, y), (side * (Half - 1.2), y), (side * _houseHalf, y - 2.4 * _h)], front - 1.9 * _s, front - 1.6 * _s, Material.Paint2);
            NavLight(side, new(side * (Half - 0.1), y + 0.75, front - 1.0 * _s), Body);
            Lantern($"Headlight_Search_{letter}", new(side * (x - 0.5), y + 1.45, front + 0.05), 0.2);
        }
        if (Opens) Kit.AddPlace(new(Body, new(0, y + 0.17, front - 1.6 * _s), "driver", "stand"));

        double mast = front - length * 0.6;
        Kit.Tube(Body, [new(0, roof - 0.1, mast), new(0, D.Height - 0.3, mast)], [0.42, 0.2], Material.Paint2);
        Lantern("Light_Mast", new(0, D.Height - 0.15, mast), 0.15);
        if (Near) foreach (var (share, width) in new[] { (0.45, 3.4), (0.75, 2.2) }) Kit.Box(Body, new(0, Maths.Lerp(roof, D.Height, share), mast), width * _b, 0.14, 0.2, Material.Paint2);
        Radar(new(0, roof, front - 1.4 * _s), 4.2 * _b);
        if (!Near) return;
        foreach (int side in CarBuild.BothSides)
        {
            Vec3 Dome(double up) => new(side * 3.6 * _b, roof + up, mast);
            Kit.Tube(Body, [Dome(-0.05), Dome(0.5), Dome(0.9), Dome(1.45), Dome(1.7)], [0.2, 0.62, 0.75, 0.6, 0.1], Material.Plate, 10);
        }
    }

    private void DrawFunnel()
    {
        double z = _houseBack - 4.6 * _s, top = _bridge + 3.4 * _h;
        Funnel((0, z), (2.6 * _b, 2.7 * _s), [(-1, -0.7), (-0.6, -1), (0.6, -1), (1, -0.7), (1, 0.75), (0.6, 1), (-0.6, 1), (-1, 0.75)],
            (_deck - 0.05, top - 4.4 * _h, Material.Paint2), (top - 4.4 * _h, top - 1.1 * _h, Material.Paint), (top - 1.1 * _h, top, Material.Trim));
        if (Near) foreach (var (x, q) in new[] { (-1, 0.4), (1, 0.4), (-0.9, -0.9), (0.9, -0.9) }) Kit.Tube(Body, [new(x * _b, top - 0.1, z + q * _s), new(x * _b, top + 0.9 * _h, z + q * _s)], 0.42, Material.Mechanical, 10);
    }

    /// <summary>The boat that slides off the stern, bow down.</summary>
    private void DrawLifeboat()
    {
        const double tilt = 0.52;
        double c = Math.Cos(tilt), s = Math.Sin(tilt), length = 4.0 * Math.Min(1, _s);
        Vec3 at = new(6.2 * _b, _deck + 5.4 * _h, _stern + 6.4 * _s);
        Vec3 On(double x, double along, double up) => new(at.X + x, at.Y + up * c + along * length * s, at.Z + along * length * c - up * s);
        Vec3[] Ring(double along, double r, double roof) => [On(0, along, -0.95 * r), On(0.95 * r, along, -0.4 * r), On(1.15 * r, along, 0.3 * r), On(0.75 * r, along, 0.3 * r + roof), On(-0.75 * r, along, 0.3 * r + roof), On(-1.15 * r, along, 0.3 * r), On(-0.95 * r, along, -0.4 * r)];
        string boat = Kit.AddNode(new("Lifeboat", Body, at) { Part = "lifeboat" });
        Kit.Claim(Vintage.Loft(Kit.Car, [Ring(-1, 0.2, 0.1), Ring(-0.7, 0.85, 0.55), Ring(-0.1, 1, 0.9), Ring(0.55, 1, 1.35), Ring(1, 0.75, 1.1)], _ => Material.LifeOrange, 34), boat);
        if (!Near) return;
        foreach (int side in CarBuild.BothSides)
        {
            Kit.Tube(Body, [On(side * 0.8, -1.25, -1.15), On(side * 0.8, 1.2, -1.15)], 0.16, Material.Plate, 6);
            foreach (double along in new[] { -0.9, 0.1, 1.1 })
            {
                var top = On(side * 0.8, along, -1.2);
                Kit.Tube(Body, [top with { Y = _deck }, top], 0.14, Material.Plate, 6);
            }
        }
    }

    /// <summary>Rails, winches and bollards, anchors, the foremast.</summary>
    private void DrawDeckFittings()
    {
        double floor = ForedeckFloor, foredeck = _foredeckBack;
        double Edge(double z) => _hull.Half(z, 99);
        foreach (int side in CarBuild.BothSides)
        {
            Guard([.. Posts(_stern + 0.6, foredeck - 0.4, Fine ? 15 : 7).Select(z => new Vec3(side * (Edge(z) - 0.18), _deck, z))], 1.1, 1, 0.045, Material.Plate);
            if (Fine)
                foreach (double z in new[] { _stern + 2.2 * _s, foredeck + 4.5 * _s })
                    foreach (double e in new[] { -0.45, 0.45 }) Kit.Box(Body, new(side * (Edge(z) - 1.6), (z > foredeck ? floor : _deck) + 0.35, z + e), 0.34, 0.8, 0.34, Material.Mechanical);
            double za = _bow - 9.5 * _s, ya = Maths.Lerp(2.6 * _h, _foredeck, 0.45), pipe = ya + 1.6 * _h;
            Anchor(_hull.Skin(side, za, ya, 0.12), 2.6, side);
            if (Fine) Kit.Tube(Body, [_hull.Skin(side, za, pipe, -0.3), _hull.Skin(side, za, pipe, 0.12)], 0.55, Material.Mechanical, 10);
        }
        Guard([.. Posts(-Half * 0.86, Half * 0.86, 5).Select(x => new Vec3(x, _deck, _stern + 0.35))], 1.1, 1, 0.045, Material.Plate);
        double zw = foredeck + 8 * _s;
        if (Near)
            foreach (int side in CarBuild.BothSides)
            {
                double x = side * 2.6 * _b;
                Kit.Box(Body, new(x, floor + 0.35, zw), 2.6, 0.7, 2.2, Material.Mechanical);
                Kit.Tube(Body, [new(x - 1.1, floor + 1.0, zw), new(x + 1.1, floor + 1.0, zw)], 0.75, Material.DeckGrey, 12);
            }
        double mast = foredeck + 5 * _s, top = _foredeck + 9.5 * _h;
        Kit.Tube(Body, [new(0, floor, mast), new(0, top, mast)], [0.4, 0.2], Material.Paint2);
        Lantern("Light_Foremast", new(0, top + 0.12, mast), 0.15);
        if (Near) Kit.Box(Body, new(0, Maths.Lerp(floor, top, 0.8), mast), 2.4, 0.14, 0.2, Material.Paint2);
    }
}
