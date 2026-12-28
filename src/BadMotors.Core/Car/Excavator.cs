namespace BadMotors.Core;

/// <summary>
/// A tracked excavator, built with its bucket resting on the ground. The length slider stretches the boom.
/// Swing (the house) carries Boom, that carries Arm, and that carries Bucket.
/// </summary>
internal sealed class Excavator : MachineKit
{
    private const string House = "Swing", Boom = "Boom", Stick = "Arm", Bucket = "Bucket";
    private const double CabLength = 1.66, CabFront = 1.72;
    /// <summary>Half the thickness of the boom and of the stick.</summary>
    private const double HalfBoom = 0.19, HalfStick = 0.145;

    private readonly BodyKit _on;
    private readonly CrawlerTracks _tracks;
    /// <summary>Lower and upper side of the deck, top of the cab and of the engine room.</summary>
    private readonly double _deckLow, _deck, _top, _roof;
    /// <summary>Half the width of the house, how far it reaches back, half the cab, and the ends of the engine room.</summary>
    private readonly double _half, _tail, _halfCab, _engineFront, _engineRear;

    public Excavator(BodyKit kit) : base(kit)
    {
        _tracks = new(Radius, D.Wheelbase, Half, Math.Min(D.Shoe!.Value, Half * 0.6), Math.Min(D.Clearance, 2 * Radius - 0.25));
        _on = kit.Onto(House);
        _deckLow = 2 * Radius + 0.13;
        _deck = _deckLow + 0.17;
        _top = Math.Max(D.Height, _deck + 1.5);
        _roof = Maths.Lerp(_deck, _top, 0.54);
        _half = Half - 0.06;
        _tail = Math.Max(2.1, D.Wheelbase * 0.5 + Radius * 0.45 + 0.75);
        _halfCab = Math.Min(0.47, (_half - 0.4) / 2);
        _engineFront = CabFront - CabLength - 0.03;
        _engineRear = -_tail + 0.72;
    }

    public Drawn Draw()
    {
        _tracks.Fit(Kit);
        Kit.AddNode(new(House, Body, new(0, _deckLow, 0)) { Part = "house", Spin = Vec3.Up, Cycle = [0, 0, 0, 0, 0, 0, 1.3, 1.3, 0.3] });
        Kit.Tube(Body, [new(0, 2 * Radius - 0.06, 0), new(0, _deckLow + 0.01, 0)], Math.Min(0.62, Half - _tracks.Shoe * 0.6), Material.Mechanical, 20);
        DrawHouse();
        if (Near) HouseDetails();
        int open = new DriversCab(_half - _halfCab, _halfCab, _deck, _top, CabFront, CabLength).Build(Kit, House);
        DrawArm();
        double mass = RoundTo(21000 * (D.Width / 2.8) * (D.Wheelbase / 3.4) * (D.Height / 3), 100);
        return new(new("tracks", mass) { Gauge = _tracks.Gauge }, OpenEdges: open);
    }

    /// <summary>A height in the engine room, from its floor to its roof.</summary>
    private double Up(double t) => Maths.Lerp(_deck, _roof, t);
    /// <summary>A place along the engine room, from its front to its back.</summary>
    private double Back(double t) => Maths.Lerp(_engineFront, _engineRear, t);

    /// <summary>Deck, engine room, counterweight, and a tank and a tool box beside the boom.</summary>
    private void DrawHouse()
    {
        double w = _half, rear = _engineRear;
        // In convex pieces: a plate can't have a corner that points inwards.
        _on.FlatPlate(House, [(-w, rear), (w, rear), (w, 1.25), (-w, 1.25)], _deckLow, _deck, Material.Paint2);
        _on.FlatPlate(House, [(0.3, 1.25), (w, 1.25), (w, CabFront - 0.02), (w - 2 * _halfCab, CabFront - 0.02)], _deckLow, _deck, Material.Paint2);
        _on.FlatPlate(House, [(-w, 1.25), (-0.3, 1.25), (-w + 0.1, 1.45), (-w, 1.35)], _deckLow, _deck, Material.Paint2);
        _on.Box(House, new(0, (_deck + _roof) / 2, (_engineFront + rear) / 2), 2 * w - 0.02, _roof - _deck, _engineFront - rear, Material.Paint, 0.07);

        (double X, double Z)[] weight = [(w, rear + 0.03), (w, rear - 0.22), (w * 0.82, rear - 0.52), (w * 0.45, rear - 0.69), (0, -_tail), (-w * 0.45, rear - 0.69), (-w * 0.82, rear - 0.52), (-w, rear - 0.22), (-w, rear + 0.03)];
        double top = _roof - 0.05;
        _on.FlatPlate(House, weight, _deckLow - 0.06, top - 0.12, Material.Paint2);
        _on.FlatPlate(House, [.. weight.Select(p => (p.X * 0.95, rear + (p.Z - rear) * 0.9))], top - 0.12, top, Material.Paint2);

        double x = -(w + 0.42) / 2, wide = w - 0.42;
        _on.Box(House, new(x, Up(0.44), _engineFront + 0.36), wide, (_roof - _deck) * 0.88, 0.72, Material.Paint, 0.05);
        _on.Box(House, new(x, Up(0.25), _engineFront + 1.02), wide, (_roof - _deck) * 0.5, 0.6, Material.Paint, 0.04);
    }

    private void HouseDetails()
    {
        double w = _half, high = _roof - _deck, front = _engineFront, rear = _engineRear;
        foreach (int side in CarBuild.BothSides)
        {
            double z = Back(0.72), wide = (front - rear) * 0.42;
            _on.Box(House, new(side * (w - 0.008), Up(0.5), z), 0.03, high * 0.6, wide, Material.Trim);
            if (!Fine) continue;
            foreach (double y in BodyKit.Spread(-1, 1, 6)) _on.Box(House, new(side * (w + 0.012), Up(0.5 + y * 0.29), z), 0.025, 0.035, wide - 0.04, Material.Paint);
            _on.Box(House, new(side * (w + 0.002), Up(0.62), Back(0.3)), 0.03, 0.05, 0.14, Material.Trim);
            _on.Box(House, new(side * (w - 0.006), Up(0.5), Back(0.47)), 0.02, high * 0.84, 0.012, Material.Trim);
        }
        _on.Box(House, new(0.1, _roof + 0.07, Back(0.55)), w * 1.1, 0.16, (front - rear) * 0.72, Material.Paint, 0.05);
        if (Fine) foreach (double z in BodyKit.Spread(-1, 1, 5)) _on.Box(House, new(0.1, _roof + 0.152, Back(0.55 + z * 0.27)), w * 0.8, 0.014, 0.05, Material.Trim);
        _on.Tube(House, [new(-w * 0.62, _roof - 0.05, Back(0.7)), new(-w * 0.62, _roof + 0.42, Back(0.7)), new(-w * 0.62, _roof + 0.52, Back(0.7) - 0.07)], 0.055, Material.Mechanical, 10); // exhaust

        double xr = -w + 0.07;
        void Rail(params Vec3[] points) => _on.Tube(House, points, 0.018, Material.Trim, 5, false);
        Rail(new(xr, _roof - 0.1, front + 0.7), new(xr, _roof + 0.36, front + 0.62), new(xr, _roof + 0.36, Back(0.4)), new(xr, _roof - 0.02, Back(0.4)));
        Rail(new(xr, Up(0.45), front + 1.28), new(xr, _roof + 0.28, front + 1.2), new(xr, _roof + 0.28, front + 0.68));
        _on.Box(House, new(-w + 0.03, _deckLow + 0.03, front + 1.02), 0.16, 0.04, 0.42, Material.Mechanical); // step
        Lamp("Headlight_H", House, new(-(w + 0.42) / 2, Up(0.34), front + 1.34), 0.07, 1);
        double low = _roof - 0.05 - 0.3;
        foreach (var (side, letter) in Sides) TailBlock(letter, House, new(side * w * 0.64, low, rear - 0.6), new(side * w * 0.64, low, rear - 0.605));

        string mirror = Kit.AddNode(new("Mirror_R", House, new(xr, _roof, front + 1.2)) { Part = "mirror" });
        _on.Tube(mirror, [new(xr, _roof + 0.26, front + 1.2), new(xr - 0.02, _roof + 0.5, front + 1.24)], 0.014, Material.Trim, 5);
        _on.Box(mirror, new(xr - 0.02, _roof + 0.6, front + 1.24), 0.2, 0.3, 0.05, Material.Trim, 0.03);
        _on.Box(mirror, new(xr - 0.02, _roof + 0.6, front + 1.213), 0.17, 0.26, 0.004, Material.Chrome);
    }

    // ---------------------------------------------------------------- the arm

    /// <summary>The boom goes from its foot up to the elbow, the stick down to the wrist, and there hangs the bucket. All in the side view.</summary>
    private void DrawArm()
    {
        double arm = D.Arm!.Value, lean = 0.26, deep = 0.4 * arm; // how far the stick leans back, and how deep the bucket is
        var foot = new Side(0.45, _deck + 0.45);
        double rise = arm * Math.Cos(lean) + deep + 0.02 - foot.Y, boom = Maths.Hypot(rise, Math.Max(2.8, D.Length - _tail - foot.Z - 0.395)), angle = Math.Asin(rise / boom);
        Side along = new(Math.Cos(angle), Math.Sin(angle)), over = new(-along.Y, along.Z);
        Side elbow = Go(foot, along, boom), down = new(-Math.Sin(lean), -Math.Cos(lean)), ahead = new(Math.Cos(lean), -Math.Sin(lean)), wrist = Go(elbow, down, arm);
        double size = arm / 2.75;
        (double, double) boomRange = (-0.75, 0.55), stickRange = (-1.25, 0.5), bucketRange = (-1.05, 1.25);
        Turning(Boom, House, foot, boomRange, [0, -0.2, 0.04, -0.1, -0.05, -0.5, -0.5, -0.45, -0.3]);
        Turning(Stick, Boom, elbow, stickRange, [0, -0.9, -0.75, -0.3, 0.2, 0.1, 0, -0.6, -0.2]);
        Turning(Bucket, Stick, wrist, bucketRange, [0, -0.6, -0.35, 0, 0.6, 1.15, 1.15, -0.9, 0]);

        // ---- boom
        Side OnBoom(double t, double up) => Go(foot, along, t * boom, over, up);
        (double T, double Bend, double Half)[] sections = [(0, 0, 0.15), (0.1, 0.13, 0.25), (0.27, 0.42, 0.33), (0.4, 0.55, 0.36), (0.52, 0.5, 0.33), (0.78, 0.23, 0.24), (0.965, 0.03, 0.17)];
        Kit.Beam(Boom, [.. sections.Where((_, i) => Near || i % 2 == 0).Select(s => new BeamStation(OnBoom(s.T, s.Bend * boom / 5.5 + s.Half), OnBoom(s.T, s.Bend * boom / 5.5 - s.Half), HalfBoom))], Material.Paint);
        Side[] cheek =
        [
            .. Enumerable.Range(0, 6).Select(i =>
            {
                double a = (i / 5.0 - 0.5) * Math.PI;
                return Go(elbow, along, Math.Cos(a) * 0.17, over, Math.Sin(a) * 0.17);
            }),
            Go(elbow, along, -0.45, over, 0.23), Go(elbow, along, -0.45, over, -0.14),
        ];
        foreach (int side in CarBuild.BothSides) Kit.Plate(Boom, cheek, side * (HalfBoom - 0.03), side * (HalfBoom + 0.02), Material.Paint);
        foreach (int side in CarBuild.BothSides)
            _on.Plate(House, [new(foot.Z - 0.3, _deck - 0.02), new(foot.Z + 0.55, _deck - 0.02), new(foot.Z + 0.2, foot.Y + 0.13), new(foot.Z - 0.12, foot.Y + 0.17)], side * (HalfBoom + 0.025), side * (HalfBoom + 0.075), Material.Paint2);
        Kit.Pin(House, foot, HalfBoom + 0.1, 0.06);
        Kit.Pin(Boom, elbow, HalfBoom + 0.05, 0.055);

        // ---- stick
        Side OnStick(double t, double forwards) => Go(elbow, down, t, ahead, forwards);
        (double T, double Off, double Half)[] stick = [(-0.74 * size, 0.12, 0.07), (-0.4 * size, 0.07, 0.17), (0, 0.03, 0.24), (0.22 * arm, 0.01, 0.23), (arm - 0.3, 0, 0.13), (arm + 0.09, 0, 0.09)];
        Kit.Beam(Stick, [.. stick.Where((_, i) => Near || i % 2 == 0 || i == 5).Select(s => new BeamStation(OnStick(s.T, s.Off + s.Half), OnStick(s.T, s.Off - s.Half), HalfStick))], Material.Paint);
        var ear = DrawBucket(wrist, deep / 1.1);

        // ---- rams
        foreach (var (side, letter) in Sides)
            Kit.Ram($"Boom_{letter}", House, new(foot.Z + 0.72, _deck + 0.08), Boom, Go(foot, along, Math.Min(0.6 * boom, Math.Max(0.41 * boom, 2.27)), over, 0.42 * boom / 5.5), foot, boomRange, side * (HalfBoom + 0.085), 0.066);
        var saddle = Go(foot, along, 0.43 * boom, over, 0.55 * boom / 5.5 + 0.45);
        foreach (int side in CarBuild.BothSides)
            Kit.Plate(Boom, [Go(saddle, along, -0.08, over, 0.07), Go(saddle, along, 0.08, over, 0.07), Go(saddle, along, 0.2, over, -0.18), Go(saddle, along, -0.2, over, -0.18)], side * 0.085, side * 0.12, Material.Paint);
        Kit.Ram("Arm", Boom, saddle, Stick, OnStick(-0.66 * size, 0.12), elbow, stickRange, 0, 0.075);
        var bracket = OnStick(0.1 * arm, 0.4);
        foreach (int side in CarBuild.BothSides)
            Kit.Plate(Stick, [Go(bracket, down, -0.08, ahead, 0.06), Go(bracket, down, 0.08, ahead, 0.06), Go(bracket, down, 0.16, ahead, -0.2), Go(bracket, down, -0.16, ahead, -0.2)], side * 0.075, side * 0.105, Material.Paint);
        Kit.Ram("Bucket", Stick, bracket, Bucket, ear, wrist, bucketRange, 0, 0.062);

        if (Fine) // oil lines, each on one part only, so nothing stretches
        {
            foreach (double x in new[] { -0.045, 0, 0.045 })
                Kit.Tube(Boom, [.. new[] { (0.02, 0.0), (0.08, 0.16), (0.24, 0.39), (0.36, 0.5) }.Select((p, i) => OnBoom(p.Item1, p.Item2 * boom / 5.5 + (i > 0 ? 0.36 : 0.2)).At(x))], 0.016, Material.Rubber, 5);
            foreach (int side in CarBuild.BothSides)
                Kit.Tube(Boom, [.. new[] { (0.55, 0.48), (0.7, 0.31), (0.9, 0.1) }.Select(p => OnBoom(p.Item1, p.Item2 * boom / 5.5).At(side * (HalfBoom + 0.018)))], 0.014, Material.Mechanical, 5);
        }
        if (Near) Lamp("Headlight_B", Boom, OnBoom(0.5, 0.3).At(HalfBoom + 0.08), 0.07, 1);
    }

    /// <summary>Returns where the ram pulls at it.</summary>
    private Side DrawBucket(Side wrist, double size)
    {
        Side At(double z, double y) => new(wrist.Z + z * size, wrist.Y + y * size);
        double half = Math.Min(D.Bucket!.Value, 2.2) / 2;
        Side[] outline = Near
            ? [At(-0.2, -0.14), At(0.14, -0.1), At(0.42, -0.25), At(0.55, -0.52), At(0.5, -0.8), At(0.28, -1.01), At(-0.06, -1.07), At(-0.42, -1.03)]
            : [At(-0.2, -0.14), At(0.35, -0.18), At(0.55, -0.6), At(0.28, -1.01), At(-0.42, -1.04)];
        Scoop(Bucket, outline, new(wrist.Z + 0.1 * size, wrist.Y - 0.6 * size), half, new(-0.99, -0.12), (int)Math.Max(3, Maths.Round(half * 4)));
        var ear = At(0.36, 0.1);
        foreach (int side in CarBuild.BothSides)
            Kit.Plate(Bucket, [At(-0.12, 0.08), At(0, 0.12), At(0.38, 0.19), At(0.46, 0.06), At(0.4, -0.27), At(-0.17, -0.17)], side * (HalfStick + 0.015), side * (HalfStick + 0.055), Material.Paint2);
        Kit.Pin(Stick, wrist, HalfStick + 0.08, 0.05);
        Kit.Pin(Bucket, ear, HalfStick + 0.07, 0.042);
        return ear;
    }
}
