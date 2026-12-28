namespace BadMotors.Core;

/// <summary>A moon rover: a pressurised barrel on six wire wheels, with a dish, a sun panel that lifts and an arm that picks up rocks.</summary>
internal sealed class MoonRover(BodyKit kit) : SciFiKit(kit)
{
    private double _end, _wheel, _tyre, _wheelX, _axle;
    /// <summary>Height of the frame.</summary>
    private double _frame;
    /// <summary>The barrel: its radius, the height of its middle, its ends.</summary>
    private double _r, _middle, _back, _nose;

    public Drawn Draw()
    {
        _end = D.Length / 2;
        (_wheel, _tyre) = (Math.Min(D.WheelRadius, D.Length * 0.13), Math.Min(0.46, D.Width * 0.13));
        (_wheelX, _axle, _frame) = (Half - _tyre / 2, _end - _wheel, _wheel * 1.25 + 0.3);
        _r = Math.Min(Half - _tyre - 0.12, (D.Height - _frame - 0.75) / 2);
        (_middle, _back, _nose) = (_frame + _r + 0.08, -_end * 0.36, _end - 0.1);

        if (Opens)
            foreach (int side in CarBuild.BothSides) Kit.AddPlace(new(Body, new(side * Math.Min(0.42, _r * 0.45), _frame + 0.45, _end * 0.55), side > 0 ? "driver" : "passenger"));
        Kit.Box(Body, new(0, _frame - 0.02, 0), _r * 1.3, 0.2, D.Length * 0.86, Material.Mechanical, 0.04);
        foreach (var (side, letter) in Sides) DrawWheels(side, letter);
        DrawBarrel();
        DrawBackDoor();
        DrawPlatform();
        DrawSunPanel();
        DrawRoof();
        DrawArm();
        DrawTrimmings();
        return new(new("road", Maths.Round(2.05 * D.Length * D.Width * D.Height * 2) * 10 + 3000) { Gauge = Maths.Fixed(2 * _wheelX, 3), Wheelbase = Maths.Fixed(2 * _axle, 3) });
    }

    // ---------------------------------------------------------------- wheels

    /// <summary>Rocker arms and three wire wheels.</summary>
    private void DrawWheels(int side, char letter)
    {
        double x = _wheelX - _tyre / 2 - 0.07, y = _frame - 0.02, z = _axle, front = z * 0.45, back = -z * 0.4;
        foreach (var (from, to, isHub) in new[] { (front, z, true), (front, 0, true), (back, -z, true), (back, front, false) })
            Kit.Tube(Body, [new(side * x, y, from), new(side * x, isHub ? _wheel : y, to)], 0.055, Material.Paint2);
        foreach (double q in new[] { front, back }) Kit.Tube(Body, [new(side * _r * 0.5, y, q), new(side * (x + 0.06), y, q)], 0.075, Material.Mechanical, 10);

        (double Z, char Letter, double Steer)[] wheels = [(z, 'F', 0.6), (0, 'M', 0), (-z, 'R', -0.6)];
        for (int i = 0; i < 3; i++)
        {
            var (at, id, steer) = wheels[i];
            Vec3 hub = new(side * _wheelX, _wheel, at);
            string wheel = Kit.AddNode(new($"Wheel_{id}{letter}", Body, hub) { Part = "wheel", Wheel = new(Maths.Fixed(_wheel, 3), Maths.Fixed(_tyre, 3), side, i, steer), Run = 1.4 });
            Spoked(wheel, hub, _wheel - 0.018, _wheel * 0.86, _tyre / 2, 8, Material.Mechanical, Material.Rim, 24, 0.11);
            Kit.Tube(Body, [new(side * x, _wheel, at), new(side * (x + 0.12), _wheel, at)], 0.07, Material.Mechanical);
            if (!Near) continue;
            int cleats = Fine ? 14 : 7;
            for (int j = 0; j < cleats; j++)
            {
                double a = (double)j / cleats * Math.PI * 2, c = Math.Cos(a), s = Math.Sin(a);
                Kit.Box(wheel, new(hub.X, _wheel + c * (_wheel - 0.012), at + s * (_wheel - 0.012)), _tyre, 0.024, 0.05, Material.Rim, frame: new(Vec3.Right, new(0, c, s), new(0, -s, c)));
            }
        }
    }

    // ---------------------------------------------------------------- barrel

    /// <summary>A point on the barrel, `angle` radians up from its belly on the left side.</summary>
    private Vec3 OnBarrel(double z, double angle, double off = 0) => new(Math.Sin(angle) * (_r + off), _middle - Math.Cos(angle) * (_r + off), z);

    /// <summary>The barrel is rounded, with a big window over the nose.</summary>
    private void DrawBarrel()
    {
        int n = Kit.Car.ByDetail(6, 8, 12), low = (int)Maths.Round(n * 0.42), high = (int)Maths.Round(n * 0.84);
        double nose = _nose, back = _back, middle = Maths.Lerp(nose, back, 0.55);
        HalfSection Ring(double z, double share, double dy = 0) => new(z, [.. Enumerable.Range(0, n + 1).Select(j =>
        {
            double a = (double)j / n * Math.PI;
            return new Vec3(j == 0 || j == n ? 0 : Math.Sin(a) * _r * share, _middle + dy - Math.Cos(a) * _r * share, z);
        })]);
        HalfSection[] rings = [Ring(nose, 0.4, -0.06), Ring(nose - 0.14, 0.62, -0.03), Ring(nose - 0.52, 0.9), Ring(nose - 0.85, 1), Ring(middle, 1), Ring(back + 0.22, 1), Ring(back + 0.05, 0.9), Ring(back, 0.72)];
        Skin(Body, rings, (i, j) => i is > 0 and < 3 && j >= low && j < high ? Material.GlassDark : j < n * 0.25 ? Material.Paint2 : Material.Paint, crease: 28);

        double eye = _middle - 0.06;
        Kit.Tube(Body, [new(0, eye, nose - 0.03), new(0, eye, nose + 0.05)], _r * 0.36, Material.Paint2, 18);
        Kit.Tube(Body, [new(0, eye, nose), new(0, eye, nose + 0.056)], _r * 0.26, Material.GlassDark, 18);
        if (!Near) return;

        // the frame of the window
        IEnumerable<Vec3> Line(int j) => rings[1..4].Select(r => r.Points[j]);
        foreach (int j in new[] { low, high }) BothTubes(Body, Line(j), 0.028, Material.Trim);
        Kit.Tube(Body, [.. Line(n)], 0.02, Material.Paint, 5);
        BothTubes(Body, rings[2].Points[low..(high + 1)].Select(p => p with { X = p.X * 1.005 }), 0.022, Material.Paint);

        // hoops and portholes
        int steps = Fine ? 12 : 6;
        foreach (double z in new[] { nose - 0.87, middle, back + 0.26 }) BothTubes(Body, Enumerable.Range(0, steps + 1).Select(i => OnBarrel(z, (double)i / steps * Math.PI, 0.008)), 0.028, Material.Paint2);
        foreach (int side in CarBuild.BothSides)
            foreach (double share in new[] { 0.4, 0.7 })
            {
                Vec3 Out(double off) => OnBarrel(Maths.Lerp(nose, back, share), 1.78, off).OnSide(side);
                Kit.Tube(Body, [Out(-0.03), Out(0.03)], 0.21, Material.Paint2, 14);
                Kit.Tube(Body, [Out(-0.03), Out(0.036)], 0.16, Material.GlassDark, 14);
            }
    }

    // ---------------------------------------------------------------- back

    private void DrawBackDoor()
    {
        double z = _back - 0.02, r = _r, y = _middle;
        string door = Kit.AddNode(new("Door_R", Body, new(r * 0.42, y, z)) { Part = "door", Hinge = new(Vec3.Up, 1.9) });
        Kit.Box(Body, new(0, y - 0.03, z), r * 0.84, r * 1.12, 0.03, Material.Underbody);
        Kit.Box(door, new(0, y - 0.03, z - 0.035), r * 0.8, r * 1.08, 0.05, Material.Paint2, r * 0.16);
        if (!Near) return;
        Kit.Tube(door, [new(0, y + r * 0.2, z - 0.05), new(0, y + r * 0.2, z - 0.068)], r * 0.17, Material.GlassDark, 12);
        Kit.Box(door, new(-r * 0.28, y - 0.1, z - 0.075), 0.05, 0.22, 0.04, Material.Trim);
    }

    /// <summary>The platform behind the barrel with its tanks, and the lamps.</summary>
    private void DrawPlatform()
    {
        Kit.Box(Body, new(0, _frame + 0.11, (_back - _end) / 2 - 0.02), Half * 1.15, 0.07, _end + _back - 0.16, Material.DeckGrey);
        foreach (var (side, letter) in Sides)
        {
            double x = side * Half * 0.46, front = _back - 0.3, back = -_end + 0.42;
            foreach (int q in new[] { 0, 1 })
            {
                double y = _frame + 0.33 + q * 0.36;
                Kit.Tube(Body, [new(x, y, front), new(x, y, front - 0.08), new(x, y, back + 0.08), new(x, y, back)], [0.1, 0.17, 0.17, 0.1], q > 0 ? Material.Plate : Material.Gilt, 12);
            }
            Lamp($"Taillight_{letter}", Body, new(side * Half * 0.52, _frame + 0.06, -_end + 0.12), 0.06, -1, Material.LightTail);
            Lamp($"Headlight_{letter}", Body, new(side * _r * 0.55, _frame + 0.02, _end - 0.16), 0.1, 1);
            if (Near) Lamp($"Light_Roof_{letter}", Body, new(side * _r * 0.5, _middle + _r * 0.93, _nose - 0.95), 0.08, 1);
        }
    }

    /// <summary>The sun panel over the back tips up when there's work to do.</summary>
    private void DrawSunPanel()
    {
        double y = _frame + 1.02, front = _back - 0.12, back = -_end + 0.02, w = Half * 1.5, z = (front + back) / 2, length = front - back;
        string panel = Kit.AddNode(new("Panel_Sun", Body, new(0, y, front)) { Part = "panel", Joint = new(Vec3.Right, 0, 0.9), Cycle = [0, 0.6, 0.6, 0.6, 0.6, 0.6, 0.3, 0] });
        Kit.Box(panel, new(0, y + 0.02, z), w, 0.04, length, Material.Rim);
        Kit.Box(panel, new(0, y + 0.043, z), w - 0.06, 0.012, length - 0.06, Material.SolarBlue);
        if (Fine)
        {
            foreach (double q in BodyKit.Spread(-1, 1, 7)) Kit.Box(panel, new(q * w * 0.48, y + 0.052, z), 0.012, 0.008, length - 0.07, Material.Rim);
            foreach (double q in new[] { 0.33, 0.67 }) Kit.Box(panel, new(0, y + 0.052, Maths.Lerp(front, back, q)), w - 0.07, 0.008, 0.012, Material.Rim);
        }
        foreach (int side in CarBuild.BothSides) Kit.Tube(Body, [new(side * Half * 0.3, _frame + 0.1, front - 0.02), new(side * Half * 0.3, y, front)], 0.035, Material.Mechanical, 6);
    }

    // ---------------------------------------------------------------- roof and arm

    /// <summary>On the roof: a hatch, the dish on its mast, an aerial.</summary>
    private void DrawRoof()
    {
        double top = _middle + _r, hatch = Maths.Lerp(_nose, _back, 0.45), z = Maths.Lerp(_nose, _back, 0.78), x = _r * 0.4, mast = D.Height - 0.11;
        Kit.Tube(Body, [new(0, top - 0.03, hatch), new(0, top + 0.05, hatch)], 0.32, Material.Paint2, 16);
        Kit.Tube(Body, [new(x, top - 0.14, z), new(x, mast - 0.36, z)], 0.035, Material.Mechanical, 7);
        string dish = Kit.AddNode(new("Dish", Body, new(x, mast - 0.36, z)) { Part = "radar", Joint = new(Vec3.Up, -Math.PI, Math.PI), Cycle = [0, 0.5, 0.9, 0.9, 0.2, -0.6, -0.6, 0] });
        Vec3 centre = new(x, mast - 0.3, z), looks = new Vec3(0.2, 0.62, 0.75).Unit();
        Vec3 At(double q) => centre + looks * q;
        Kit.Tube(dish, [At(-0.02), At(0.02), At(0.1), At(0.17)], [0.06, 0.17, 0.32, 0.4], Material.Plate, 16, caps: false);
        Kit.Tube(dish, [At(-0.01), At(0.03), At(0.105), At(0.17)], [0.02, 0.16, 0.31, 0.4], Material.Plate, 16, caps: false).ForEach(f => f.TurnInsideOut()); // the inside of the bowl
        Kit.Tube(dish, [At(0), At(0.3)], [0.018, 0.012], Material.Mechanical, 5);
        Kit.Tube(dish, [At(0.29), At(0.34)], 0.035, Material.Trim, 7);
        Kit.Tube(Body, [new(-_r * 0.45, top - 0.12, z), new(-_r * 0.47, D.Height, z - 0.1)], [0.018, 0.007], Material.Trim, 5);
    }

    /// <summary>The arm lies folded along the right side. Its angles are worked out for where the claw has to be.</summary>
    private void DrawArm()
    {
        const double upperRest = -1.35, lowerRest = 1.75;
        Side hub = new(_nose - 0.75, _frame + 0.36);
        double x = -(_r + 0.2), a = Math.Min(1.5, (hub.Z - _back) * 0.72), b = a * 0.94;
        Side elbow = new(hub.Z + Math.Sin(upperRest) * a, hub.Y + Math.Cos(upperRest) * a), tip = new(elbow.Z + Math.Sin(lowerRest) * b, elbow.Y + Math.Cos(lowerRest) * b);

        // Over the rock, down to it, back with it, up.
        Limb[] poses = [.. new Side[] { new(_end + a * 0.55, 1.25), new(_end + a * 0.55, 0.52), new(_end + a * 0.5, 0.52), new(_end + a * 0.3, 1.5) }.Select(t => Reach(hub, t, a, b, -1))];
        int[] day = [0, 1, 2, 2, 3, 4, 4, 0]; // 0 is at rest
        double[] upper = [0, .. poses.Select(p => p.Upper - upperRest)], lower = [0, .. poses.Select(p => p.Lower - p.Upper - (lowerRest - upperRest))];
        double[] claw = [.. day.Select(i => i > 0 ? Maths.Fixed(Math.PI - poses[i - 1].Lower - (Math.PI - lowerRest) + 0, 3) : 0)]; // it always hangs down

        Kit.Box(Body, new(x, _frame + 0.14, hub.Z), 0.3, 0.32, 0.4, Material.Mechanical, 0.04);
        Kit.Box(Body, new(x * 0.7, _frame + 0.04, hub.Z), Math.Abs(x) * 0.7, 0.12, 0.26, Material.Mechanical);
        string Hinged(string name, string parent, Side at, double[] angles, double[] cycle, string part) =>
            Kit.AddNode(new(name, parent, at.At(x)) { Part = part, Joint = new(Vec3.Right, Maths.Fixed(angles.Min() - 0.05, 3), Maths.Fixed(angles.Max() + 0.05, 3)), Cycle = cycle });
        double[] Day(double[] angles) => [.. day.Select(i => Maths.Fixed(angles[i], 3) + 0.0)];
        string arm = Hinged("Arm", Body, hub, upper, Day(upper), "arm"), forearm = Hinged("Forearm", arm, elbow, lower, Day(lower), "arm"), hand = Hinged("Claw", forearm, tip, claw, claw, "claw");

        Kit.Tube(arm, [hub.At(x), elbow.At(x)], [0.085, 0.085 * 0.8], Material.Paint2, 9);
        Kit.Tube(forearm, [elbow.At(x), tip.At(x)], [0.07, 0.07 * 0.8], Material.Paint2, 9);
        Kit.Pin(arm, hub, 0.15, 0.13, x: x);
        Kit.Pin(forearm, elbow, 0.12, 0.11, x: x);
        Kit.Pin(hand, tip, 0.1, 0.085, x: x);
        Side along = new(Math.Sin(lowerRest), Math.Cos(lowerRest)), across = new(along.Y, -along.Z);
        foreach (int side in CarBuild.BothSides)
        {
            Vec3 Finger(double far, double off) => Go(tip, along, far, across, off * side).At(x);
            Kit.Tube(hand, [Finger(0.05, 0.03), Finger(0.17, 0.11), Finger(0.31, 0.03)], [0.03, 0.03, 0.012], Material.Rim, 6);
        }
    }

    /// <summary>A bumper in front, a step behind.</summary>
    private void DrawTrimmings()
    {
        if (!Near) return;
        double x = Half * 0.3;
        Kit.Box(Body, new(0, _frame + 0.13, _end - 0.27), _r * 1.5, 0.05, 0.24, Material.Trim);
        Kit.Box(Body, new(x, _frame - 0.24, -_end + 0.1), 0.44, 0.03, 0.12, Material.Mechanical);
        if (Fine) foreach (double q in new[] { -0.18, 0.18 }) Kit.Tube(Body, [new(x + q, _frame + 0.08, -_end + 0.12), new(x + q, _frame - 0.25, -_end + 0.1)], 0.014, Material.Mechanical, 5);
    }
}
