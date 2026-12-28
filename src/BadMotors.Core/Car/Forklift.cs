namespace BadMotors.Core;

/// <summary>A forklift: a mast in two stages that tilts, and forks with a pallet. It steers with its rear wheels.</summary>
internal sealed class Forklift : MachineKit
{
    private const string Mast = "Mast", Inner = "Mast_Inner", Carriage = "Carriage";
    /// <summary>Height of the lowest thing on the mast.</summary>
    private const double Foot = 0.09;

    /// <summary>Radius of a rear wheel, half the wheelbase, and width of a front wheel.</summary>
    private readonly double _rearRadius, _axle, _wheel;
    private readonly double _tail, _belly, _floor, _seat, _top, _half;
    /// <summary>The front of the cowl, and the rear and front posts of the roof.</summary>
    private readonly double _cowl, _postRear, _postFront;

    public Forklift(BodyKit kit) : base(kit)
    {
        _rearRadius = Radius * 0.8;
        _axle = D.Wheelbase / 2;
        _wheel = Math.Min(0.2, Half * 0.34);
        _tail = _axle + _rearRadius + 0.2;
        _belly = Math.Min(D.Clearance, Radius * 0.6);
        _floor = 2 * _rearRadius + 0.06;
        _seat = _floor + 0.42;
        _top = Math.Max(D.Height, _seat + 1.0);
        _half = Half - 0.03;
        _cowl = _axle - Radius - 0.04;
        (_postRear, _postFront) = (-_tail + 0.3, _cowl + 0.05);
    }

    public Drawn Draw()
    {
        DrawBody();
        foreach (var (side, letter) in Sides) DrawWheels(side, letter);
        if (Fine)
        {
            foreach (double x in BodyKit.Spread(-0.3, 0.3, 6)) Kit.Box(Body, new(x, Maths.Lerp(_floor, _seat, 0.42), -_tail - 0.005), 0.05, 0.16, 0.03, Material.Trim);
            Kit.Box(Body, new(0, _seat + 0.012, -0.42), 0.62, 0.03, 0.6, Material.Trim);
        }
        if (Near) DrawSeat();
        DrawRoof();
        DrawMast();
        double mass = RoundTo(3900 * (D.Width / 1.15) * (D.Wheelbase / 1.5), 100);
        return new(new("road", mass) { Gauge = Maths.Fixed(2 * Half - _wheel, 3), Wheelbase = D.Wheelbase });
    }

    /// <summary>The counterweight over the rear wheels, a low step, and a cowl in front.</summary>
    private void DrawBody()
    {
        double hw = _half;
        Side[] weight = [new(-_tail, _floor + 0.02), new(-_tail - 0.02, Maths.Lerp(_floor, _seat, 0.62)), new(-_tail + 0.14, _seat), new(-0.12, _seat), new(-0.12, _floor)];
        foreach (int side in CarBuild.BothSides)
        {
            Kit.Plate(Body, [.. weight.Select(p => p with { Z = p.Z + (p.Z < -0.5 ? 0.03 : 0) })], side * (hw - 0.13), side * hw, Material.Paint);
            Kit.Slab(Body, (side * 0.3, side * hw), (_belly, _floor), (-_axle + _rearRadius + 0.06, _cowl), Material.Paint);
            if (Near) Kit.Box(Body, new(side * (hw - 0.1), _floor + 0.008, Maths.Lerp(-0.12, _cowl, 0.5)), 0.24, 0.02, _cowl * 0.8 + 0.1, Material.Trim);
        }
        Kit.Plate(Body, weight, -hw + 0.12, hw - 0.12, Material.Paint);
        Kit.Slab(Body, (-0.33, 0.33), (_belly, _floor + 0.03), (-_tail + 0.02, _axle + 0.1), Material.Paint2);
        Kit.Slab(Body, (-hw, hw), (_belly, _floor), (-_tail - 0.02, -_axle - _rearRadius - 0.03), Material.Paint);
        Kit.Slab(Body, (-hw + 0.02, hw - 0.02), (_floor - 0.04, _floor), (-0.14, _cowl + 0.12), Material.Trim);
        Kit.Beam(Body, [new(_cowl, _seat + 0.06, _floor - 0.02, hw - 0.08), new(_cowl + 0.12, _seat - 0.02, _floor - 0.02, hw - 0.08)], Material.Paint);
    }

    private void DrawWheels(int side, char letter)
    {
        double x = side * (Half - _wheel / 2);
        new MachineTyre(Radius, _wheel, 0.6).Fit(Kit, $"Wheel_F{letter}", Body, new(x, Radius, _axle), cycle: [0, 0.4, 1.2, 1.2, 0.4, 0, 0, 0]);
        new MachineTyre(_rearRadius, _wheel * 0.85, 0.6).Fit(Kit, $"Wheel_R{letter}", Body, new(side * (Half - _wheel / 2 - 0.05), _rearRadius, -_axle), axle: 1, steer: 0.9);
        if (!Near) return;
        Kit.Beam(Body, [.. new[] { -0.75, -0.2, 0.45 }.Select(a =>
        {
            Side At(double r) => new(_axle + Math.Sin(a) * r, Radius + Math.Cos(a) * r);
            return new BeamStation(At(Radius + 0.09), At(Radius + 0.06), _wheel * 0.55);
        })], Material.Paint, x); // fender
        Lamp($"Headlight_{letter}", Body, new(side * (_half - 0.05), _top - 0.11, _postFront - 0.08), 0.06, 1);
        Lamp($"Taillight_{letter}", Body, new(side * (_half - 0.14), _seat - 0.14, -_tail - 0.02), 0.045, -1, Material.LightTail);
    }

    private void DrawSeat()
    {
        string seat = Kit.AddNode(new("Seat_Driver", Body, new(0, _seat, -0.42)) { Part = "seat" });
        Kit.Box(seat, new(0, _seat + 0.09, -0.4), 0.46, 0.13, 0.44, Material.Seat, 0.04);
        Kit.Box(seat, new(0, _seat + 0.38, -0.63), 0.44, 0.5, 0.1, Material.Seat, 0.04);
        Kit.Tube(Body, [new(0, _floor + 0.2, _cowl + 0.02), new(0, _seat + 0.24, _cowl - 0.13)], 0.03, Material.Plastic, 6);
        SteeringWheel(Body, new(0, _seat + 0.26, _cowl - 0.14), 0.16, 0.55);
        if (Fine) foreach (double x in new[] { 0.2, 0.27, 0.34 }) Kit.Tube(Body, [new(x, _seat, _cowl + 0.03), new(x, _seat + 0.2, _cowl - 0.02)], [0.008, 0.017], Material.Trim, 5);
    }

    /// <summary>Bars over the driver's head, so that nothing falls on it.</summary>
    private void DrawRoof()
    {
        double x = _half - 0.06, y = _seat - 0.05;
        foreach (int side in CarBuild.BothSides)
        {
            Kit.Tube(Body, [new(side * x, y, _postFront), new(side * x, _top - 0.03, _postFront - 0.16)], 0.026, Material.Paint2, 6);
            Kit.Tube(Body, [new(side * x, y, _postRear), new(side * x, _top - 0.03, _postRear + 0.12)], 0.026, Material.Paint2, 6);
            Kit.Slab(Body, (side * (_half - 0.09), side * (_half - 0.03)), (_top - 0.06, _top), (_postRear + 0.08, _postFront - 0.1), Material.Paint2);
        }
        foreach (double z in BodyKit.Spread(_postRear + 0.08, _postFront - 0.1, Near ? 7 : 1))
            Kit.Slab(Body, (-_half + 0.05, _half - 0.05), (_top - 0.045, _top - 0.01), Near ? (z - 0.02, z + 0.02) : (_postRear + 0.08, _postFront - 0.1), Material.Paint2);
        if (!Near) return;
        double bx = _half - 0.2, bz = _postRear + 0.2;
        Kit.Tube(Body, [new(bx, _top, bz), new(bx, _top + 0.05, bz)], 0.05, Material.Trim, 10);
        string beacon = Kit.AddNode(new("Beacon", Body, new(bx, _top + 0.05, bz)) { Light = "beacon" });
        Kit.Tube(beacon, [new(bx, _top + 0.05, bz), new(bx, _top + 0.13, bz)], [0.045, 0.04], Material.LightIndicator, 10);
    }

    // ---------------------------------------------------------------- mast

    /// <summary>The outer stage tilts, the inner one slides in it, and the carriage slides on that.</summary>
    private void DrawMast()
    {
        double z = _axle + 0.14, high = Math.Max(D.Mast!.Value, _seat + 0.7), x = Math.Min(0.31, Half - _wheel - 0.05);
        Side hub = new(z, Foot + 0.16), foot = new(_cowl + 0.1, _floor + 0.12), head = new(z - 0.03, _seat + 0.05);
        var tilt = BodyKit.FitRange(foot, head, hub, -0.15, 0.09);
        double up = Maths.Fixed(high * 0.72, 3), free = Maths.Fixed(high - 0.62, 3); // how far the inner stage goes, and the carriage
        Turning(Mast, Body, hub, tilt, [0, 0.03, -0.1, -0.1, -0.1, -0.02, 0, 0]);
        Kit.AddNode(new(Inner, Mast, new(0, Foot, z)) { Part = "mast", Joint = new(Vec3.Up, 0, up, Slides: true), Cycle = [0, 0, 0, up * 0.35, up * 0.95, up * 0.95, up * 0.2, 0] });
        Kit.AddNode(new(Carriage, Inner, new(0, Foot, z + 0.1)) { Part = "forks", Joint = new(Vec3.Up, 0, free, Slides: true), Cycle = [0, 0.06, 0.2, free * 0.6, free, free, free * 0.4, 0] });

        foreach (int side in CarBuild.BothSides)
        {
            double ram = side * 0.17;
            Kit.Slab(Mast, (side * (x - 0.01), side * (x + 0.05)), (Foot, Foot + high), (z - 0.07, z + 0.06), Material.Paint2);
            Kit.Slab(Inner, (side * (x - 0.07), side * (x - 0.015)), (Foot + 0.02, Foot + high - 0.02), (z - 0.045, z + 0.05), Material.Mechanical);
            Kit.Tube(Mast, [new(ram, Foot + 0.05, z - 0.02), new(ram, Foot + high * 0.86, z - 0.02)], 0.035, Material.Paint2, 8);
            Kit.Tube(Inner, [new(ram, Foot + 0.2, z - 0.02), new(ram, Foot + high - 0.05, z - 0.02)], 0.02, Material.Chrome, 8);
        }
        foreach (double y in new[] { 0.05, high - 0.08 }) Kit.Slab(Mast, (-x, x), (Foot + y, Foot + y + 0.09), (z - 0.11, z - 0.07), Material.Paint2);
        Kit.Slab(Inner, (-x + 0.03, x - 0.03), (Foot + high - 0.09, Foot + high - 0.02), (z - 0.045, z + 0.04), Material.Mechanical);
        foreach (var (side, letter) in Sides) Kit.Ram($"Tilt_{letter}", Body, foot, Mast, head, hub, tilt, side * (x + 0.02), 0.03);
        DrawForks(z + 0.12);
    }

    private void DrawForks(double z)
    {
        double length = Math.Max(0.7, D.Length - _tail - z - 0.06), w = Half * 0.92, x = w * 0.52;
        foreach (double y in new[] { 0.1, 0.44 }) Kit.Slab(Carriage, (-w, w), (Foot + y, Foot + y + 0.09), (z - 0.05, z), Material.Paint2);
        if (Near) // the grid that the load leans on
        {
            Kit.Slab(Carriage, (-w, w), (Foot + 1.14, Foot + 1.18), (z - 0.045, z - 0.01), Material.Paint2);
            foreach (double q in BodyKit.Spread(-1.14, 1.14, Fine ? 8 : 4)) Kit.Slab(Carriage, (q * w * 0.99 - 0.014, q * w * 0.99 + 0.014), (Foot + 0.5, Foot + 1.16), (z - 0.04, z - 0.015), Material.Paint2);
        }
        foreach (int side in CarBuild.BothSides)
        {
            Kit.Slab(Carriage, (side * x - 0.055, side * x + 0.055), (Foot - 0.03, Foot + 0.56), (z, z + 0.045), Material.Mechanical);
            Kit.Beam(Carriage, [new(z + 0.03, Foot + 0.02, Foot - 0.03, 0.055), new(z + length * 0.75, Foot + 0.012, Foot - 0.03, 0.055), new(z + length, Foot - 0.016, Foot - 0.03, 0.04)], Material.Mechanical, side * x);
        }

        double wide = Math.Min(1.2, D.Width), deep = Math.Min(1.0, length), floor = Foot + 0.02;
        if (D.Cargo == "none")
        {
            var (rear, front) = (z + 0.09, z + 0.09 + deep);
            Kit.AddSpace(new(Carriage, new(0, floor, (rear + front) / 2), wide, 1.5, front - rear));
            return;
        }
        double middle = z + 0.09 + deep / 2;
        foreach (int q in new[] { -1, 0, 1 }) Kit.Slab(Carriage, (q * (wide / 2 - 0.05) - 0.05, q * (wide / 2 - 0.05) + 0.05), (floor, floor + 0.1), (middle - deep / 2, middle + deep / 2), Material.WoodPale);
        if (Near) foreach (double q in BodyKit.Spread(-1, 1, 5)) Kit.Slab(Carriage, (-wide / 2, wide / 2), (floor + 0.1, floor + 0.122), (middle + q * deep * 0.62 - 0.07, middle + q * deep * 0.62 + 0.07), Material.WoodPale);
        else Kit.Slab(Carriage, (-wide / 2, wide / 2), (floor + 0.1, floor + 0.122), (middle - deep / 2, middle + deep / 2), Material.WoodPale);
        Cargo.Load(Kit.Car, D.Cargo, new(wide - 0.06, deep - 0.04, floor + 0.122, middle), Carriage);
    }
}
