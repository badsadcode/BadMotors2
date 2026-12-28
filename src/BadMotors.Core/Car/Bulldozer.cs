namespace BadMotors.Core;

/// <summary>A bulldozer: tracks, a curved blade on two push arms, a ripper behind. The blade rests on the ground.</summary>
internal sealed class Bulldozer : MachineKit
{
    private const string Blade = "Blade", Ripper = "Ripper";
    private const double CabLength = 1.45, CabFront = 0.42;

    private readonly CrawlerTracks _tracks;
    /// <summary>Half the width between the tracks and half the width of the hood.</summary>
    private readonly double _between, _halfHood;
    /// <summary>Height of the deck, of the hood and of the cab.</summary>
    private readonly double _deck, _hood, _top;
    /// <summary>The front of the engine, the back wall of the cab and the very back.</summary>
    private readonly double _nose, _cabRear, _tail;

    public Bulldozer(BodyKit kit) : base(kit)
    {
        _tracks = new(Radius, D.Wheelbase, Half, Math.Min(D.Shoe!.Value, Half * 0.48), Math.Min(D.Clearance, 2 * Radius - 0.25));
        _between = Half - _tracks.Shoe;
        _deck = 2 * Radius + 0.12;
        _top = Math.Max(D.Height, _deck + 1.7);
        _nose = D.Wheelbase / 2 + Radius * 0.42;
        _hood = _deck + (_top - _deck) * 0.42;
        _halfHood = Math.Min(0.5, _between - 0.04);
        _cabRear = CabFront - CabLength - 0.05;
        _tail = Math.Min(_cabRear - 0.3, -D.Wheelbase / 2 - Radius * 0.75);
    }

    /// <summary>A height on the hood, from the deck to its top.</summary>
    private double Up(double t) => Maths.Lerp(_deck, _hood, t);

    public Drawn Draw()
    {
        _tracks.Fit(Kit);
        DrawBody();
        int open = new DriversCab(0, Math.Min(0.72, Half - 0.42), _deck + 0.04, _top, CabFront, CabLength).Build(Kit, Body);
        double blade = D.Wheelbase / 2 + Radius + 0.2;
        DrawBlade(blade);
        DrawRipper(blade);
        double mass = RoundTo(19000 * (D.Width / 2.5) * (D.Wheelbase / 2.6) * (D.Height / 3.1), 100);
        return new(new("tracks", mass) { Gauge = _tracks.Gauge }, OpenEdges: open);
    }

    private void DrawBody()
    {
        double hh = _halfHood, high = _hood - _deck;
        Kit.Slab(Body, (-_between + 0.03, _between - 0.03), (_tracks.Clear + 0.12, _deck), (_tail + 0.05, _nose - 0.06), Material.Paint2);
        Kit.Beam(Body, [new(CabFront - 0.03, _hood, _deck - 0.03, hh), new(_nose - 0.14, _hood - 0.1, _deck - 0.03, hh), new(_nose, _hood - 0.17, _deck - 0.03, hh - 0.05)], Material.Paint);
        Kit.Box(Body, new(0, Up(0.42), _nose + 0.012), hh * 1.55, high * 0.66, 0.04, Material.Trim);
        foreach (int side in CarBuild.BothSides) // fenders, and a tank and a tool box on them
        {
            double middle = Maths.Lerp(CabFront, _nose, 0.5), shoe = _tracks.Shoe;
            Kit.Slab(Body, (side * (_between - 0.05), side * Half), (_deck - 0.02, _deck + 0.05), (_tail, CabFront + 0.3), Material.Paint);
            Kit.Box(Body, new(side * (Half - 0.2), _deck + 0.25, _cabRear + 0.42), 0.34, 0.42, 0.72, Material.Paint, 0.05);
            if (Near)
            {
                Kit.Beam(Body, [new(CabFront + 0.29, _deck + 0.05, _deck - 0.02, shoe / 2), new(CabFront + 0.55, _deck - 0.02, _deck - 0.06, shoe / 2)], Material.Paint, side * (Half - shoe / 2));
                Kit.Box(Body, new(side * (hh + 0.006), Up(0.45), middle), 0.02, high * 0.62, (_nose - CabFront) * 0.62, Material.Trim);
            }
            if (Fine) foreach (double y in BodyKit.Spread(-1, 1, 5)) Kit.Box(Body, new(side * (hh + 0.02), Up(0.45 + y * 0.29), middle), 0.02, 0.035, (_nose - CabFront) * 0.58, Material.Paint);
        }
        if (Fine) foreach (double y in BodyKit.Spread(-1, 1, 7)) Kit.Box(Body, new(0, Up(0.42 + y * 0.32), _nose + 0.04), hh * 1.5, 0.025, 0.03, Material.Mechanical);
        Kit.Box(Body, new(0, Up(0.5) + 0.02, (_cabRear + _tail) / 2), 2 * Math.Min(_between + 0.1, Half - 0.25), high + 0.04, _cabRear - _tail, Material.Paint, 0.1);
        if (!Near) return;

        double z = Maths.Lerp(CabFront, _nose, 0.62), x = hh * 0.5;
        Kit.Tube(Body, [new(-x, _hood - 0.12, z), new(-x, _top - 0.42, z), new(-x, _top - 0.3, z - 0.08)], 0.055, Material.Mechanical, 10); // exhaust
        Kit.Tube(Body, [new(x, _hood - 0.12, z), new(x, _hood + 0.2, z), new(x, _hood + 0.21, z), new(x, _hood + 0.38, z), new(x, _hood + 0.42, z)], [0.05, 0.05, 0.11, 0.11, 0.05], Material.Trim, 10); // air filter
        foreach (var (side, letter) in Sides)
        {
            Lamp($"Headlight_{letter}", Body, new(side * hh * 0.72, _hood - 0.12, _nose + 0.05), 0.07, 1);
            Lamp($"Taillight_{letter}", Body, new(side * hh * 1.1, _hood - 0.1, _tail - 0.02), 0.055, -1, Material.LightTail);
        }
    }

    /// <param name="front">Where the blade is.</param>
    private void DrawBlade(double front)
    {
        double h = Math.Max(0.8, D.Height * 0.36), w = D.Blade!.Value / 2;
        Side hub = new(-0.05, Radius), foot = new(_nose - 0.34, _hood - 0.24), head = new(front - 0.1, h * 0.52);
        var range = BodyKit.FitRange(foot, head, hub, -0.34, 0.07);
        Turning(Blade, Body, hub, range, [0, -0.2, -0.2, 0.03, 0.05, 0, -0.12, -0.3, -0.1]);

        (double Z, double Y)[] curve = Near ? [(0.3, 0.015), (0.14, 0.2), (0.05, 0.45), (0.06, 0.72), (0.19, 1)] : [(0.3, 0.015), (0.05, 0.45), (0.06, 0.72), (0.19, 1)];
        Side[] face = [.. curve.Select((p, i) => new Side(front + p.Z, i == 0 ? p.Y : p.Y * h))];
        Kit.Beam(Blade, [.. face.Select((p, i) => new BeamStation(p, new(p.Z - (i > 0 ? 0.07 : 0.03), p.Y + (i == 4 ? -0.02 : 0)), w))], Material.Paint);
        if (Near) Kit.Box(Blade, new(0, 0.07, front + 0.27), w * 2 + 0.02, 0.13, 0.035, Material.Mechanical, frame: new(Vec3.Right, new(0, 0.77, -0.64), new(0, 0.64, 0.77))); // cutting edge
        foreach (int side in CarBuild.BothSides)
            Kit.Plate(Blade, [new(front + 0.33, 0.02), new(front + 0.24, h * 1.0), new(front - 0.05, h * 0.8), new(front - 0.05, h * 0.3), new(front + 0.1, 0.03)], side * w, side * (w + 0.03), Material.Paint);
        foreach (double y in new[] { 0.3, 0.72 }) Kit.Box(Blade, new(0, h * y, front - 0.06), w * 1.86, 0.13, 0.13, Material.Paint);

        foreach (int side in CarBuild.BothSides) // push arms
        {
            double x = side * (Half + 0.1), low = h * 0.3;
            Kit.Beam(Blade, [new(hub.Z - 0.1, hub.Y + 0.09, hub.Y - 0.09, 0.055), new(front - 0.5, low + 0.16, low - 0.1, 0.055), new(front - 0.02, low + 0.1, low - 0.1, 0.055)], Material.Paint2, x);
            Kit.Pin(Body, hub, 0.09, 0.075, Material.Mechanical, x);
            if (Fine) Kit.Strut(Blade, new(x, h * 0.34, front - 0.75), new(x - side * 0.02, h * 0.72, front - 0.06), 0.06, 0.06, Material.Paint2);
        }
        foreach (var (side, letter) in Sides)
        {
            double x = side * (_halfHood + 0.1);
            Kit.Ram($"Blade_{letter}", Body, foot, Blade, head, hub, range, x, 0.055);
            Kit.Box(Body, new(side * (_halfHood + 0.02), foot.Y, foot.Z), 0.12, 0.16, 0.16, Material.Paint2);
            if (Near)
                foreach (int e in new[] { -1, 1 })
                    Kit.Plate(Blade, [new(head.Z - 0.07, head.Y + 0.05), new(head.Z - 0.07, head.Y - 0.05), new(front - 0.01, head.Y - 0.1), new(front - 0.01, head.Y + 0.1)], x + e * 0.065, x + e * 0.09, Material.Paint2);
        }
    }

    private void DrawRipper(double blade)
    {
        double z = -Math.Max(D.Wheelbase / 2 + Radius + 0.45, D.Length - blade - 0.52);
        var hub = new Side(_tail + 0.1, 2 * Radius - 0.2);
        double y = hub.Y + 0.02;
        Side foot = new(_tail - 0.03, _hood - 0.18), head = new(z + 0.12, y + 0.2);
        var range = BodyKit.FitRange(foot, head, hub, -0.3, 0.2);
        Turning(Ripper, Body, hub, range, [0, 0.15, 0.15, 0.15, 0.15, 0.1, -0.3, -0.2, 0]);
        Kit.Pin(Body, hub, 0.5, 0.06);
        Kit.Box(Ripper, new(0, y, z), Math.Min(1.7, Half * 1.45), 0.22, 0.24, Material.Paint2, 0.04);
        foreach (var (side, letter) in Sides)
        {
            double x = side * 0.24;
            Kit.Beam(Ripper, [new(hub.Z, hub.Y + 0.09, hub.Y - 0.09, 0.05), new(z + 0.05, y + 0.09, y - 0.09, 0.05)], Material.Paint2, side * 0.4);
            Kit.Ram($"Ripper_{letter}", Body, foot, Ripper, head, hub, range, x, 0.05);
            Kit.Plate(Ripper, [new(head.Z - 0.07, head.Y + 0.05), new(head.Z + 0.07, head.Y + 0.05), new(head.Z + 0.05, y + 0.05), new(head.Z - 0.14, y + 0.05)], x - 0.03, x + 0.03, Material.Paint2);
        }
        foreach (int x in new[] { -1, 0, 1 }) // teeth
            Kit.Beam(Ripper,
            [
                new(new(z + 0.09, y + 0.32), new(z - 0.09, y + 0.32), 0.035), new(new(z + 0.07, 0.42), new(z - 0.1, 0.42), 0.035), new(new(z + 0.2, 0.2), new(z + 0.12, 0.2), 0.03),
            ], Material.Mechanical, x * Math.Min(0.7, Half * 0.6));
    }
}
