namespace BadMotors.Core;

/// <summary>
/// A river pusher: a flat box with a square bow, two screws, two tall knees to shove a barge with,
/// and a wheelhouse that rides up on a column to see over the load and down to get under a bridge.
/// </summary>
internal sealed class RiverPusher(BodyKit kit) : ShipKit(kit)
{
    /// <summary>Height of the deck, and of the point where the barge begins.</summary>
    private const double Deck = 1.3, Contact = 0.95;

    private double _s, _b, _h, _draught, _bow, _stern;
    /// <summary>Where the deck ends; the knees stand out in front of it.</summary>
    private double _deckEnd;
    /// <summary>The ends of the house, half its width, and its roof.</summary>
    private double _back, _front, _houseHalf, _roof;

    public Drawn Draw()
    {
        (_s, _b, _h, _draught) = (D.Length / 19, Half / 4.1, (D.Height - Deck) / 7.6, D.Draught!.Value);
        (_bow, _stern) = (D.Length / 2, -D.Length / 2);
        _deckEnd = _bow - 0.45;
        (_back, _front, _houseHalf, _roof) = (-0.33 * D.Length, 0.2 * D.Length, 0.74 * Half, Deck + 2.35 * _h);
        var hull = DrawHull();
        if (Near) foreach (int side in CarBuild.BothSides) Kit.Tube(Body, [new(side * (Half * 0.9), Deck - 0.11, _stern + 0.02), new(side * Half, Deck - 0.11, _stern + 1.4 * _s), new(side * Half, Deck - 0.11, _deckEnd - 0.6)], 0.1, Material.Rubber, 6);
        DrawKnees();
        DrawHouse();
        DrawWheelhouseOnColumn();
        DrawWinches();

        Coupling knees = new("push knees", new(0, Contact, Maths.Fixed(_bow, 3)));
        var (barge, gaps) = D.Push == "barge" ? (knees, DrawBarge()) : (null, 0);
        return Afloat(0.7786, hull.OpenEdges + gaps, hull.Shape) with { Coupling = barge, Offers = knees };
    }

    private Vessel DrawHull()
    {
        double w = Half;
        double Soft(double t) => t < 0.08 ? 1 - 0.1 * Math.Pow(1 - t / 0.08, 2) : t > 0.95 ? 1 - 0.05 * Math.Pow((t - 0.95) / 0.05, 2) : 1;
        return new(Kit, new()
        {
            Rail = 0.12, RailMaterial = Material.Trim,
            Cuts = [_stern + 0.08 * (_deckEnd - _stern)],
            Lines =
            [
                new(_stern, _deckEnd, Always(Deck), t => Soft(t) * w, Material.Paint2),
                new(_stern, _deckEnd, Always(Deck - 0.22), t => Soft(t) * w, Material.Paint),
                new(_stern + 0.1, _deckEnd - 0.05, Always(0.16), t => Soft(t) * w * 0.985),
                new(_stern + 3.4 * _s, _deckEnd - 1.3 * _s, Always(-_draught + 0.1), Always(w * 0.95)),
                new(_stern + 3.5 * _s, _deckEnd - 1.4 * _s, Always(-_draught), Always(0)),
            ],
            Decks = [new(99, Always(Deck), Material.DeckGreen, 0.01)],
        });
    }

    private void DrawKnees()
    {
        string knees = Kit.AddNode(new("Push_Knees", Body, new(0, Contact, _bow)) { Part = "coupling", Couples = "push plate" });
        double top = Deck + 1.75;
        foreach (int side in CarBuild.BothSides)
        {
            double x = side * (0.55 * Half);
            foreach (double q in new[] { -0.36, 0.36 })
                Kit.Plate(knees, [new(_bow - 0.08, -0.15), new(_bow - 0.08, top), new(_bow - 0.5, top), new(_deckEnd - 1.5 * _s, Deck - 0.02), new(_deckEnd - 0.1, -0.15)], x + q - 0.07, x + q + 0.07, Material.Frame);
            Kit.Box(knees, new(x, (top - 0.15) / 2, _bow - 0.3), 0.6, top + 0.15, 0.3, Material.Frame);
            Kit.Box(knees, new(x, (top - 0.15) / 2, _bow - 0.075), 0.95, top + 0.12, 0.15, Material.Rubber);
            if (Fine) foreach (double y in BodyKit.Spread(0.1, top - 0.1, 5)) Kit.Box(knees, new(x, y, _bow - 0.012), 0.9, 0.07, 0.024, Material.Mechanical);
        }
    }

    /// <summary>Cabins and the engine, with rails, funnels and a raft on the roof.</summary>
    private void DrawHouse()
    {
        double w = _houseHalf, middle = (_back + _front) / 2, length = _front - _back;
        House((_back, _front), w, (Deck - 0.02, _roof), (0.3, 0.2), Material.Paint2);
        Kit.Box(Body, new(0, _roof + 0.04, middle), 2 * w + 0.3, 0.09, length + 0.3, Material.DeckGreen);
        if (Near) Kit.Box(Body, new(0, _roof - 0.06, middle), 2 * w + 0.2, 0.12, length + 0.2, Material.Paint);
        foreach (int side in CarBuild.BothSides)
        {
            foreach (double z in BodyKit.Spread(_back + 3.2 * _s, _front - 0.5, Fine ? 4 : 2)) Sash(side, w, (z - 0.42 * _s, z + 0.42 * _s), (Deck + 1.05 * _h, Deck + 1.75 * _h));
            WallDoor(side, w, _back + 2.5 * _s, Deck + 0.04, Math.Min(1.85, _roof - Deck - 0.3));
            if (Fine) for (int i = 0; i < 4; i++) Kit.Box(Body, new(side * (w + 0.01), Deck + (0.85 + i * 0.22) * _h, _back + 1.1 * _s), 0.04, 0.09, 1.1 * _s, Material.Trim);
            Lifebuoy(new(side * w, Deck + 1.15 * _h, _front - 0.55 * _s), side, 0.3);
        }
        if (Near) foreach (double x in new[] { -0.5, 0.5 }) Kit.Box(Body, new(x * w, Deck + 1.4 * _h, _front + 0.01), 0.6 * w, 0.7 * _h, 0.03, Material.GlassDark);

        double up = _roof + 0.085, edge = w + 0.05;
        foreach (int side in CarBuild.BothSides) Guard([.. Posts(_back + 0.05, _front - 0.1, 7).Select(z => new Vec3(side * edge, up, z))], 0.9, 2, 0.024);
        Guard([.. Posts(-edge, edge, 5).Select(x => new Vec3(x, up, _back - 0.05))], 0.9, 2, 0.024);
        foreach (int side in CarBuild.BothSides)
        {
            double x = side * 0.62 * w, z = _back + 1.2 * _s;
            Funnel((x, z), (0.42 * _b, 0.55 * _s), [(-1, -0.5), (-0.5, -1), (0.5, -1), (1, -0.5), (1, 0.5), (0.5, 1), (-0.5, 1), (-1, 0.5)],
                (_roof, _roof + 1.35 * _h, Material.Paint), (_roof + 1.35 * _h, _roof + 1.7 * _h, Material.Trim));
            if (Near) Kit.Tube(Body, [new(x, _roof + 1.65 * _h, z), new(x, _roof + 2.0 * _h, z - 0.05)], 0.12, Material.Mechanical);
        }
        Raft(new(0, up, _back + 0.65 * _s));
    }

    private void DrawWheelhouseOnColumn()
    {
        double rise = 1.7 * _h, half = 0.5 * Half, front = _front - 0.55 * _s, length = 3.1 * _s, floor = _roof + 0.55 * _h, middle = front - length / 2;
        Kit.Box(Body, new(0, _roof + 0.15 * _h, middle), 1.5 * half, 0.3 * _h, 0.75 * length, Material.Mechanical);
        string cab = Kit.AddNode(new("Wheelhouse", Body, new(0, floor, middle)) { Part = "cab", Joint = new(Vec3.Up, 0, rise, true), Cycle = [.. new[] { 0, 0, 0.5, 1, 1, 0.5, 0, 0 }.Select(q => q * rise)] });
        Kit.Box(cab, new(0, floor - 0.12, middle), 2 * half + 0.25, 0.22, length + 0.35, Material.Paint);
        double ram = floor - Deck - 0.3; // most of it inside the house
        foreach (double x in new[] { -0.5, 0.5 }) Kit.Box(cab, new(x * half, floor - 0.2 - ram / 2, middle), 0.3, ram, 0.36, Material.Chrome);
        new RaisedBridge(Kit.Onto(cab)).Draw(new(front, length, half, floor, 2.35 * _h) { Sill = 0.78 * _h, Taper = -0.08, Lean = 0.2, Bow = 0.25, Cuts = [-1, -0.95, -0.42, 0.42, 0.95, 1] }, _s, _b);
    }

    /// <summary>The part of the bridge that rides up and down, with everything on its roof.</summary>
    private sealed class RaisedBridge(BodyKit kit) : ShipKit(kit)
    {
        public void Draw(Wheelhouse h, double s, double b)
        {
            DrawWheelhouse(h);
            double roof = h.Floor + h.Height, z = h.Front - h.Length * 0.6, top = D.Height - 0.15;
            Kit.Tube(Body, [new(0, roof - 0.05, z), new(0, top, z)], [0.09, 0.05], Material.Paint2);
            if (Near) Kit.Box(Body, new(0, Maths.Lerp(roof, top, 0.55), z), 1.5 * b, 0.05, 0.05, Material.Paint2);
            Lantern("Light_Mast", new(0, D.Height - 0.08, z), 0.08);
            Radar(new(0, roof - 0.02, h.Front - 0.35 * s), 1.5);
            foreach (int side in CarBuild.BothSides)
            {
                NavLight(side, new(side * (h.HalfWidth + 0.18), roof - 0.33, h.Front - 0.45), Body);
                Lantern($"Headlight_Search_{CarBuild.Letter(side)}", new(side * 0.7 * h.HalfWidth, roof + 0.14, h.Front - 0.25), 0.13);
            }
        }
    }

    private double WinchZ => _deckEnd - 1.9 * _s;
    private double WinchX => 0.55 * Half;

    /// <summary>The winches that hold the barge tight, bollards, tyres and screws.</summary>
    private void DrawWinches()
    {
        double z = WinchZ;
        foreach (var (side, letter) in Sides)
        {
            Vec3 at = new(side * WinchX, Deck + 0.45, z);
            Vec3 Beside(double x) => at with { X = at.X + x };
            string winch = Kit.AddNode(new($"Winch_{letter}", Body, at) { Part = "winch", Spin = Vec3.Right, Cycle = [.. HelmBeats(side).Select(q => q * 0.5)] });
            Kit.Tube(winch, [Beside(-0.3), Beside(0.3)], 0.22, Material.Rope, 10);
            foreach (double q in new[] { -0.32, 0.32 })
            {
                Kit.Tube(winch, [Beside(q - 0.025), Beside(q + 0.025)], 0.36, Material.Frame, 12);
                Kit.Box(Body, new(at.X + q * 1.35, Deck + 0.24, z), 0.1, 0.5, 0.42, Material.Mechanical);
            }
            foreach (double zb in new[] { _deckEnd - 0.75, _stern + 1.0 * _s }) Bollard(new(side * 0.86 * Half, Deck, zb), 1.3);
            foreach (double share in new[] { -0.18, 0.12 }) Bumper(new(side * (Half + 0.08), 0.6, share * D.Length), 0.4, side);
            Screw($"_{letter}", new(side * 0.5 * Half, -_draught * 0.55, _stern + 1.45 * _s), Math.Min(0.62, _draught * 0.38), 2.0 * _s, 0.85);
        }
        if (Near) Guard([.. Posts(-0.8 * Half, 0.8 * Half, 6).Select(x => new Vec3(x, Deck, _stern + 0.15))], 0.9, 1, 0.024);
    }

    /// <summary>The barge in front, always as long and wide as the River barge comes, and loaded as deep as the pusher.</summary>
    /// <returns>Edges where its skin gapes.</returns>
    private int DrawBarge()
    {
        var type = CarType.Get("barge").Bones;
        double length = (double)type["length"], width = (double)type["width"], height = RiverBarge.WallHeight((double)type["height"], D.Freight!);
        string barge = Kit.AddNode(new("Barge", Body, new(0, Contact, _bow)) { Part = "barge" });
        var hull = new RiverBarge(Kit.Towing(barge), new(length, width, height, _draught, _bow + 0.01, D.Freight!)).Draw();
        if (Near)
            foreach (int side in CarBuild.BothSides) // the ropes between them
                Kit.Tube(Body, [new(side * WinchX, Deck + 0.66, WinchZ), new(side * 0.78 * Half, Deck + 0.3, _deckEnd - 0.75), new(side * 0.78 * width / 2, 1.2, _bow + 2.4 * (length / 40))], 0.028, Material.Trim, 4);
        return hull.OpenEdges;
    }
}
