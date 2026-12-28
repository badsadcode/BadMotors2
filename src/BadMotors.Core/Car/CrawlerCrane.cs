namespace BadMotors.Core;

/// <summary>A crawler crane: a lattice boom held by stay ropes, and a hook on a rope of its own. The length slider stretches the boom.</summary>
internal sealed class CrawlerCrane : MachineKit
{
    private const string House = "Swing", Boom = "Boom";
    private const double CabLength = 1.5, CabFront = 1.55, EngineFront = CabFront - CabLength - 0.05;
    /// <summary>Height of the hook as it's built.</summary>
    private const double HookY = 2.7;
    /// <summary>What the boom does all day, and at which height the hook is meanwhile.</summary>
    private static readonly double[] BoomDay = [0, 0.16, 0.16, 0.16, 0, -0.15, -0.15, -0.1, 0], HookDay = [2.7, 2.7, 1.5, 1.5, 4.5, 5.5, 1.6, 1.6, 4];
    private static readonly (double Min, double Max) BoomRange = (-0.24, 0.42);

    private readonly BodyKit _on;
    private readonly CrawlerTracks _tracks;
    private readonly double _deckLow, _deck, _top, _roof;
    private readonly double _half, _tail, _halfCab, _engineRear;

    /// <summary>The boom in the side view: its foot, its length, the way it points and the way across it.</summary>
    private readonly Side _foot, _along, _over;
    private readonly double _length;

    public CrawlerCrane(BodyKit kit) : base(kit)
    {
        _tracks = new(Radius, D.Wheelbase, Half, Math.Min(D.Shoe!.Value, Half * 0.5), Math.Min(D.Clearance, 2 * Radius - 0.25));
        _on = kit.Onto(House);
        _deckLow = 2 * Radius + 0.13;
        _deck = _deckLow + 0.2;
        _top = Math.Max(D.Height, _deck + 1.55);
        _half = Half - 0.12;
        _tail = Math.Max(2.5, D.Wheelbase * 0.5 + 0.75);
        _roof = Maths.Lerp(_deck, _top, 0.8);
        _halfCab = Math.Min(0.46, (_half - 0.46) / 2);
        _engineRear = -_tail + 0.6;

        const double steep = 1.08;
        _foot = new(0.85, _deck + 0.22);
        _length = Maths.Clamp((D.Length - _tail - _foot.Z - 0.4) / Math.Cos(steep), 5, 20);
        _along = new(Math.Cos(steep), Math.Sin(steep));
        _over = new(-_along.Y, _along.Z);
    }

    public Drawn Draw()
    {
        _tracks.Fit(Kit);
        Kit.AddNode(new(House, Body, new(0, _deckLow, 0)) { Part = "house", Spin = Vec3.Up, Cycle = [0, 0, 0, 0, 0.9, 1.5, 1.5, 1.5, 0.6] });
        Kit.Tube(Body, [new(0, 2 * Radius - 0.06, 0), new(0, _deckLow + 0.01, 0)], Math.Min(0.75, Half - _tracks.Shoe * 0.6), Material.Mechanical, 22);
        DrawHouse();
        if (Near) HouseDetails();
        int open = new DriversCab(_half - _halfCab, _halfCab, _deck, _top, CabFront, CabLength).Build(Kit, House);
        DrawBoom();
        DrawRopes();
        DrawHook();
        return new(new("tracks", RoundTo(38000 * (D.Width / 3.2) * (D.Wheelbase / 3.8), 100)) { Gauge = _tracks.Gauge }, OpenEdges: open);
    }

    private double Up(double t) => Maths.Lerp(_deck, _roof, t);

    private void DrawHouse()
    {
        double w = _half, rear = _engineRear;
        _on.FlatPlate(House, [(-w, rear), (w, rear), (w, 1.05), (-w, 1.05)], _deckLow, _deck, Material.Paint2);
        _on.FlatPlate(House, [(-w, 1.05), (w, 1.05), (w, 1.2), (-0.42, 1.2)], _deckLow, _deck, Material.Paint2);
        _on.FlatPlate(House, [(0.42, 1.2), (w, 1.2), (w, CabFront), (w - 2 * _halfCab, CabFront)], _deckLow, _deck, Material.Paint2);
        _on.Box(House, new(0, (_deck + _roof) / 2, (EngineFront + rear) / 2), 2 * w - 0.02, _roof - _deck, EngineFront - rear, Material.Paint, 0.1);
        foreach (var (scale, low, high) in new[] { (1, 0, 0.36), (0.97, 0.38, 0.72) }) // counterweight
        {
            double q = w * scale;
            _on.FlatPlate(House, [(q, rear), (q, rear - 0.36), (w * 0.72, rear - 0.6), (-w * 0.72, rear - 0.6), (-q, rear - 0.36), (-q, rear)],
                Maths.Lerp(_deckLow - 0.02, _roof, low), Maths.Lerp(_deckLow - 0.02, _roof, high), Material.Paint2);
        }
        _on.Slab(House, (-w, -0.5), (_deck, Up(0.46)), (EngineFront, EngineFront + 0.85), Material.Paint);
    }

    private void HouseDetails()
    {
        double w = _half, high = _roof - _deck;
        foreach (int side in CarBuild.BothSides)
        {
            double z = Maths.Lerp(EngineFront, _engineRear, 0.6), wide = (EngineFront - _engineRear) * 0.5;
            _on.Box(House, new(side * (w - 0.008), Up(0.52), z), 0.03, high * 0.52, wide, Material.Trim);
            if (!Fine) continue;
            foreach (double y in BodyKit.Spread(-1, 1, 6)) _on.Box(House, new(side * (w + 0.012), Up(0.52 + y * 0.25), z), 0.025, 0.035, wide - 0.04, Material.Paint);
            _on.Box(House, new(side * (w - 0.006), Up(0.5), Maths.Lerp(EngineFront, _engineRear, 0.27)), 0.02, high * 0.84, 0.012, Material.Trim);
        }
        double x = -w * 0.7;
        _on.Tube(House, [new(x, _roof - 0.05, EngineFront - 0.4), new(x, _roof + 0.4, EngineFront - 0.4), new(x, _roof + 0.5, EngineFront - 0.48)], 0.055, Material.Mechanical, 10);
        foreach (var (side, letter) in Sides)
            TailBlock(letter, House, new(side * w * 0.55, _roof * 0.8, _engineRear - 0.6), new(side * w * 0.55, Maths.Lerp(_deckLow, _roof, 0.5), _engineRear - 0.59));
        Lamp("Headlight_H", House, new(x, Up(0.3), EngineFront + 0.86), 0.07, 1);
    }

    // ---------------------------------------------------------------- boom

    /// <summary>A point along the boom, from its foot (0) to its tip (1), and across it.</summary>
    private Side OnBoom(double t, double up = 0) => Go(_foot, _along, t * _length, _over, up);

    private Side Tip => OnBoom(1);
    /// <summary>The top of the frame behind the cab that the stays are tied to.</summary>
    private Side Mast => new(-1.05, _top + 1.15);

    /// <summary>One of the four corners of the lattice. It's thin at both ends.</summary>
    private Vec3 Corner(double t, int side, int up)
    {
        (double T, double X, double Y)[] sections = [(0, 0.33, 0.05), (0.13, 0.33, 0.31), (0.86, 0.33, 0.31), (1, 0.16, 0.1)];
        int i = t < sections[1].T ? 0 : t < sections[2].T ? 1 : 2;
        var (a, b) = (sections[i], sections[i + 1]);
        double s = (t - a.T) / (b.T - a.T);
        return OnBoom(t, up * Maths.Lerp(a.Y, b.Y, s)).At(side * Maths.Lerp(a.X, b.X, s));
    }

    private void DrawBoom()
    {
        Turning(Boom, House, _foot, BoomRange, BoomDay);
        foreach (int side in CarBuild.BothSides)
            foreach (int up in CarBuild.BothSides)
                Kit.Tube(Boom, [.. new[] { 0, 0.13, 0.86, 1 }.Select(t => Corner(t, side, up))], 0.042, Material.Frame, Fine ? 6 : 4);

        void Bar(Vec3 from, Vec3 to, double radius) => Kit.Tube(Boom, [from, to], radius, Material.Frame, 4, false);
        int n = Near ? (int)Maths.Round(_length / 0.72) : 6;
        for (int i = 0; i < n; i++)
        {
            double from = Maths.Lerp(0.03, 0.99, (double)i / n), to = Maths.Lerp(0.03, 0.99, (double)(i + 1) / n);
            int turn = i % 2 != 0 ? 1 : -1;
            foreach (int q in CarBuild.BothSides)
            {
                Bar(Corner(from, turn, q), Corner(to, -turn, q), 0.02);
                Bar(Corner(from, q, turn), Corner(to, q, -turn), 0.02);
            }
        }
        if (Near)
            foreach (double t in new[] { 0.13, 0.5, 0.86 })
                foreach (int q in CarBuild.BothSides)
                {
                    Bar(Corner(t, 1, q), Corner(t, -1, q), 0.026);
                    Bar(Corner(t, q, 1), Corner(t, q, -1), 0.026);
                }

        foreach (int side in CarBuild.BothSides)
            _on.Plate(House, [new(_foot.Z - 0.22, _deck - 0.02), new(_foot.Z + 0.3, _deck - 0.02), new(_foot.Z + 0.12, _foot.Y + 0.12), new(_foot.Z - 0.12, _foot.Y + 0.12)], side * 0.4, side * 0.45, Material.Paint2);
        Kit.Pin(House, _foot, 0.47, 0.05);
        foreach (double x in new[] { -0.07, 0.07 }) Kit.Tube(Boom, [Tip.At(x - 0.03), Tip.At(x + 0.03)], 0.21, Material.Mechanical, 16);
        Kit.Pin(Boom, Tip, 0.2, 0.045);
    }

    /// <summary>The frame behind the cab, the stays, and the hoist rope along the boom.</summary>
    private void DrawRopes()
    {
        foreach (int side in CarBuild.BothSides)
        {
            Kit.Tube(House, [new Side(0.3, _deck).At(side * 0.52), Mast.At(side * 0.34)], 0.05, Material.Frame, 6);
            Kit.Tube(House, [new Side(_engineRear + 0.15, _roof - 0.05).At(side * 0.52), Mast.At(side * 0.34)], 0.04, Material.Frame, 6);
        }
        Kit.Tube(House, [Mast.At(-0.42), Mast.At(0.42)], 0.06, Material.Mechanical, 8);
        foreach (var (side, letter) in Sides) Kit.Stay($"Stay_{letter}", House, Mast, $"Stay_Boom_{letter}", Boom, OnBoom(0.985, 0.13), _foot, BoomRange, side * 0.2, 0.017);
        if (Near) Kit.Tube(Boom, [OnBoom(0.03, 0.36).At(0), OnBoom(0.99, 0.24).At(0)], 0.014, Material.Trim, 4);
        var drum = new Side(EngineFront + 0.3, _deck + 0.3);
        Kit.Tube(House, [drum.At(-0.26), drum.At(0.26)], 0.22, Material.Mechanical, 14);
    }

    /// <summary>What hangs from the tip. It stays upright, and the rope reaches down to the hook, however high that is.</summary>
    private void DrawHook()
    {
        double z = Tip.Z + 0.2, y = Tip.Y;
        double Falls(double angle) => _foot.Y + new Side(Tip.Z - _foot.Z, Tip.Y - _foot.Y).Turn(angle).Y - Tip.Y; // how much higher the tip is then
        string hoist = Kit.AddNode(new("Hoist", Boom, new(0, y, z)) { Part = "hoist", Hangs = true });
        string rope = Kit.AddNode(new("Rope", hoist, new(0, y, z)) { Part = "rope", Reaches = "Hook" });
        string hook = Kit.AddNode(new("Hook", hoist, new(0, HookY, z))
        {
            Part = "hook", Joint = new(Vec3.Up, Maths.Fixed(1.0 - HookY - Falls(BoomRange.Min), 3), Maths.Fixed(y - HookY - 0.6, 3), Slides: true),
            Cycle = [.. HookDay.Select((h, i) => Maths.Fixed(h - HookY - Falls(BoomDay[i]), 3))],
        });
        foreach (double x in new[] { -0.07, 0.07 }) Kit.Tube(rope, [new(x, y, z), new(x, HookY, z)], 0.014, Material.Trim, 4);
        Kit.Box(hook, new(0, HookY - 0.2, z), 0.3, 0.52, 0.2, Material.Paint, 0.06);
        Kit.Tube(hook, [new(-0.17, HookY - 0.12, z), new(0.17, HookY - 0.12, z)], 0.13, Material.Mechanical, 12);
        (double Z, double Down, double Radius)[] curve = [(0, 0.46, 0.05), (0, 0.62, 0.045), (0.11, 0.7, 0.045), (0.14, 0.82, 0.05), (0.05, 0.93, 0.05), (-0.08, 0.92, 0.04), (-0.13, 0.82, 0.015)];
        Kit.Tube(hook, [.. curve.Select(p => new Vec3(0, HookY - p.Down, z + p.Z))], [.. curve.Select(p => p.Radius)], Material.Mechanical, 8);
    }
}
