namespace BadMotors.Core;

/// <summary>A wheel loader. It bends in the middle to steer, so the front frame turns with its wheels, arms and bucket.</summary>
internal sealed class WheelLoader : MachineKit
{
    private const string Front = "Front", Lift = "Lift", Bucket = "Bucket";
    private const double CabLength = 1.5, CabFront = -0.12, CabRear = CabFront - CabLength - 0.02;
    private static double[] Rolling => [0, 0.9, 0.9, -0.6, -0.6, 0.2, 0.2, -0.3, 0];

    /// <summary>Distance between the axles, and from the joint to each of them.</summary>
    private readonly double _wheelbase, _axle;
    /// <summary>Width of a wheel, half the width between the wheels, and half the hood.</summary>
    private readonly double _wheel, _between, _halfHood;
    /// <summary>Height of the belly, the deck, the hood and the cab.</summary>
    private readonly double _belly, _deck, _hood, _top;
    private readonly double _tail;

    public WheelLoader(BodyKit kit) : base(kit)
    {
        _wheelbase = Math.Max(D.Wheelbase, 2 * Radius + 1.05);
        _axle = _wheelbase / 2;
        _wheel = Math.Min(0.56, Half * 0.46);
        _between = Half - _wheel;
        _deck = Math.Max(Radius + 0.42, D.Clearance + 0.75);
        _top = Math.Max(D.Height, _deck + 1.6);
        _belly = Math.Min(D.Clearance, Radius * 0.75);
        _tail = _axle + Radius + 0.42;
        _hood = Maths.Lerp(_deck, _top, 0.42);
        _halfHood = Math.Min(_between + 0.1, Half - 0.2);
    }

    /// <summary>A height on the hood, from the deck to its top.</summary>
    private double Up(double t) => Maths.Lerp(_deck, _hood, t);

    public Drawn Draw()
    {
        DrawRear();
        int open = new DriversCab(0, Math.Min(0.76, Half - 0.35), _deck, _top, CabFront, CabLength, SteeringWheel: true).Build(Kit, Body);
        var hub = new Side(0.62, Maths.Lerp(_deck, _top, 0.36));
        double across = Math.Min(0.36, _between - 0.16); // from the middle to a lift arm
        DrawFront(hub, across);
        DrawLift(hub, across);
        double mass = RoundTo(14500 * (D.Width / 2.5) * (_wheelbase / 3) * (D.Height / 3.3), 100);
        return new(new("road", mass) { Gauge = Maths.Fixed(2 * Half - _wheel, 3), Wheelbase = _wheelbase }, OpenEdges: open);
    }

    /// <summary>Chassis, engine, counterweight and the rear wheels.</summary>
    private void DrawRear()
    {
        double hw = _halfHood, high = _hood - _deck, engine = (CabRear - _tail + 0.12) / 2;
        Kit.Slab(Body, (-_between + 0.08, _between - 0.08), (_belly, _deck), (-_tail + 0.3, -0.22), Material.Trim);
        Kit.Box(Body, new(0, (_deck + _hood) / 2, engine), 2 * hw, high, CabRear + _tail - 0.12, Material.Paint, 0.12);
        Kit.Box(Body, new(0, Maths.Lerp(_belly + 0.1, _deck + 0.1, 0.5), -_tail + 0.16), 2 * hw + 0.12, _deck - _belly, 0.34, Material.Paint2, 0.1);
        Kit.Slab(Body, (-_between - 0.1, _between + 0.1), (_deck - 0.1, _deck), (CabRear - 0.05, CabFront + 0.06), Material.Paint2);
        foreach (var (side, letter) in Sides)
        {
            double x = side * (Half - _wheel / 2);
            int n = Near ? 6 : 3;
            Kit.Beam(Body, [.. Enumerable.Range(0, n).Select(i =>
            {
                double a = Maths.Lerp(-0.95, 0.95, (double)i / (n - 1)), z = -_axle + Math.Sin(a) * (Radius + 0.1), y = Radius + Math.Cos(a) * (Radius + 0.1);
                return new BeamStation(z, y + 0.045, y, _wheel * 0.52);
            })], Material.Paint, x); // fender
            new MachineTyre(Radius, _wheel, Lugs: 11).Fit(Kit, $"Wheel_R{letter}", Body, new(x, Radius, -_axle), axle: 1, cycle: Rolling);
            if (Near)
            {
                Kit.Box(Body, new(side * (hw + 0.004), Up(0.5), engine - 0.1), 0.03, high * 0.55, (CabRear + _tail) * 0.42, Material.Trim);
                if (Fine) foreach (double y in BodyKit.Spread(-1, 1, 5)) Kit.Box(Body, new(side * (hw + 0.02), Up(0.5 + y * 0.25), engine - 0.1), 0.025, 0.03, (CabRear + _tail) * 0.4, Material.Paint);
                Lamp($"Taillight_{letter}", Body, new(side * hw * 0.7, _hood - 0.16, -_tail + 0.13), 0.06, -1, Material.LightTail);
            }
            if (Fine && side > 0) DrawSteps();
        }
        if (!Near) return;
        double pipe = Maths.Lerp(CabRear, -_tail, 0.35);
        Kit.Tube(Body, [new(-hw * 0.5, _hood - 0.05, pipe), new(-hw * 0.5, _hood + 0.5, pipe), new(-hw * 0.5, _hood + 0.6, pipe - 0.08)], 0.055, Material.Mechanical, 10);
        Kit.Box(Body, new(0, Up(0.5), -_tail + 0.115), hw * 1.3, high * 0.6, 0.03, Material.Trim); // radiator
        if (Fine) foreach (double y in BodyKit.Spread(-1, 1, 6)) Kit.Box(Body, new(0, Up(0.5 + y * 0.27), -_tail + 0.1), hw * 1.25, 0.025, 0.03, Material.Mechanical);
    }

    /// <summary>A ladder to the door, with a handrail.</summary>
    private void DrawSteps()
    {
        double x = _between, z = CabFront - 0.42;
        for (int i = 0; i < 4; i++) Kit.Box(Body, new(x + 0.16, Maths.Lerp(_belly + 0.12, _deck - 0.12, i / 3.0), z), 0.26, 0.03, 0.4, Material.Mechanical);
        foreach (double side in new[] { -0.2, 0.2 }) Kit.Box(Body, new(x + 0.27, Maths.Lerp(_belly + 0.1, _deck, 0.5), z + side), 0.03, _deck - _belly - 0.1, 0.03, Material.Trim);
        Kit.Tube(Body, [new(x + 0.26, _deck - 0.05, CabFront - 0.68), new(x + 0.26, _deck + 0.75, CabFront - 0.68), new(x - 0.02, _deck + 0.8, CabFront - 0.68)], 0.016, Material.Trim, 5);
    }

    /// <summary>The front frame, on the joint at the origin.</summary>
    private void DrawFront(Side hub, double across)
    {
        Kit.AddNode(new(Front, Body, new(0, (_belly + _deck) / 2, 0)) { Part = "frame", Joint = new(Vec3.Up, -0.6, 0.6), Cycle = [0, 0, 0, 0, 0.45, 0.45, 0.45, 0, 0] });
        Kit.Tube(Body, [new(0, _belly + 0.02, 0), new(0, _deck - 0.11, 0)], 0.12, Material.Mechanical, 12);
        foreach (double y in new[] { _belly + 0.12, _deck - 0.2 }) Kit.Box(Front, new(0, y, 0.16), 0.36, 0.1, 0.42, Material.Paint2);
        Kit.Slab(Front, (-_between + 0.14, _between - 0.14), (_belly, _deck - 0.04), (0.32, _axle + 0.42), Material.Trim);
        foreach (int side in CarBuild.BothSides)
            Kit.Plate(Front, [new(0.3, _deck - 0.3), new(1.1, _deck - 0.3), new(0.76, hub.Y + 0.13), new(0.48, hub.Y + 0.13)], side * (across + 0.08), side * (across + 0.14), Material.Paint);
        Kit.Box(Front, new(0, _deck + 0.05, 0.5), 2 * across + 0.2, 0.2, 0.3, Material.Paint);
        foreach (var (side, letter) in Sides)
        {
            double x = side * (Half - _wheel / 2), lamp = side * (Half - 0.14);
            new MachineTyre(Radius, _wheel, Lugs: 11).Fit(Kit, $"Wheel_F{letter}", Front, new(x, Radius, _axle), cycle: Rolling);
            if (!Near) continue;
            Kit.Box(Front, new(x, 2 * Radius + 0.09, _axle - 0.18), _wheel * 1.04, 0.045, 0.8, Material.Paint);
            Kit.Box(Front, new(side * (_between - 0.1), 2 * Radius, _axle - 0.45), 0.3, 0.16, 0.12, Material.Paint2);
            Lamp($"Headlight_{letter}", Front, new(lamp, 2 * Radius + 0.24, _axle + 0.05), 0.075, 1);
            Kit.Tube(Front, [new(lamp, 2 * Radius + 0.09, _axle), new(lamp, 2 * Radius + 0.2, _axle)], 0.02, Material.Trim, 5);
        }
    }

    /// <summary>Lift arms from the tower down to the bucket, in the side view.</summary>
    private void DrawLift(Side hub, double across)
    {
        var wrist = new Side(Math.Max(_axle + Radius + 0.42, D.Length - _tail - 1.61), 0.42);
        var arm = new Side(wrist.Z - hub.Z, wrist.Y - hub.Y);
        double length = Maths.Hypot(arm.Z, arm.Y);
        Side At(double t, double up = 0) => new(hub.Z + arm.Z * t - arm.Y / length * up, hub.Y + arm.Y * t + arm.Z / length * up);

        Side liftFoot = new(0.72, _belly + 0.16), liftHead = At(0.44, -0.1);
        var lift = BodyKit.FitRange(liftFoot, liftHead, hub, -1.15, 0.03);
        double level = -lift.Min; // turns the bucket back as far as the arms go up
        Side tipFoot = At(0.36, 0.34), tipHead = new(wrist.Z - 0.1, wrist.Y + 0.4);
        var tip = BodyKit.FitRange(tipFoot, tipHead, wrist, -0.62, level + 0.72);
        Turning(Lift, Front, hub, lift, [0, 0, 0, lift.Min * 0.35, lift.Min * 0.8, lift.Min, lift.Min, lift.Min * 0.6, lift.Min * 0.1], "arm");
        Turning(Bucket, Lift, wrist, tip, [0, 0, -0.5, -0.5 + level * 0.35, -0.45 + level * 0.8, -0.4 + level, tip.Max, level * 0.6, level * 0.1]);

        foreach (int side in CarBuild.BothSides)
            Kit.Beam(Lift, [.. new[] { (-0.04, 0.0, 0.1), (0.4, 0.13, 0.2), (0.75, 0.1, 0.15), (1.02, 0, 0.09) }.Select(s => new BeamStation(At(s.Item1, s.Item2 + s.Item3), At(s.Item1, s.Item2 - s.Item3), 0.045))], Material.Paint, side * across);
        Kit.Pin(Front, hub, across + 0.17, 0.055);
        Kit.Pin(Lift, wrist, across + 0.09, 0.05);
        Kit.Tube(Lift, [At(0.5, 0.12).At(-across), At(0.5, 0.12).At(across)], 0.09, Material.Paint, 10);
        foreach (int side in CarBuild.BothSides) Kit.Plate(Lift, [At(0.5, 0.1), At(0.44, 0.08), At(0.33, 0.33), At(0.37, 0.4), At(0.42, 0.36)], side * 0.07, side * 0.1, Material.Paint);

        double half = D.Bucket!.Value / 2;
        Side[] outline = [.. new[] { (0.3, 0.72), (0.04, 0.55), (-0.1, 0.2), (-0.06, -0.16), (0.14, -0.38), (1.12, -0.405) }.Select(p => new Side(wrist.Z + 0.22 + p.Item1, wrist.Y + p.Item2))];
        Scoop(Bucket, outline, new(wrist.Z + 0.5, wrist.Y), half, new(0.99, -0.04), (int)Math.Max(4, Maths.Round(half * 6)));
        foreach (double x in new[] { -across, across })
            foreach (int e in new[] { -1, 1 })
                Kit.Plate(Bucket, [new(wrist.Z - 0.1, wrist.Y - 0.09), new(wrist.Z - 0.1, wrist.Y + 0.09), new(wrist.Z + 0.13, wrist.Y + 0.2), new(wrist.Z + 0.15, wrist.Y - 0.13)], x + e * 0.055, x + e * 0.085, Material.Paint2);
        foreach (int e in new[] { -1, 1 })
            Kit.Plate(Bucket, [new(tipHead.Z - 0.06, tipHead.Y - 0.06), new(tipHead.Z - 0.05, tipHead.Y + 0.07), new(wrist.Z + 0.2, wrist.Y + 0.46), new(wrist.Z + 0.13, wrist.Y + 0.22)], e * 0.075, e * 0.105, Material.Paint2);
        foreach (var (side, letter) in Sides) Kit.Ram($"Lift_{letter}", Front, liftFoot, Lift, liftHead, hub, lift, side * (across - 0.13), 0.062);
        Kit.Ram("Bucket", Lift, tipFoot, Bucket, tipHead, wrist, tip, 0, 0.065);
    }
}
