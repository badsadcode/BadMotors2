namespace BadMotors.Core;

/// <summary>A steamroller: a boiler with an engine on top, a flywheel, a roll in front that steers and two great wheels behind, all under a tin roof.</summary>
internal sealed class Steamroller : MachineKit
{
    /// <summary>One working day of rolling there and back, in steps.</summary>
    private static readonly double[] Way = [0, 0.5, 1, 1.5, 1.5, 1, 0.5, 0, 0];
    private const double StepTurn = 1.5;

    /// <summary>Radius of the front roll, width of a rear wheel, and half the width between those.</summary>
    private readonly double _roll, _wheel, _between;
    /// <summary>The front roll and the rear axle, as Z.</summary>
    private readonly double _front, _axle;
    /// <summary>The boiler: its radius, the height of its middle and of its top, and its ends.</summary>
    private readonly double _boiler, _middle, _boilerTop, _smoke, _fire;
    private readonly double _top, _tail;
    /// <summary>Height of the driver's floor.</summary>
    private readonly double _floor;

    public Steamroller(BodyKit kit) : base(kit)
    {
        _roll = Radius * 0.68;
        _wheel = Math.Min(0.46, Half * 0.44);
        _between = Half - _wheel;
        _front = D.Wheelbase / 2;
        _axle = -_front;
        _boiler = Math.Min(0.42, _between - 0.16);
        _middle = 2 * _roll + 0.22 + _boiler;
        _boilerTop = _middle + _boiler;
        _top = Math.Max(D.Height, _boilerTop + 0.86);
        _tail = Math.Max(_front + Radius * 0.7, D.Length - _front - _roll - 0.05);
        _smoke = _front - 0.24;
        _fire = Math.Min(-0.42, _axle + Radius + 0.05);
        _floor = Math.Max(0.5, Radius * 0.72);
    }

    public Drawn Draw()
    {
        DrawBoiler();
        (double Rear, double Front) bin = (-_tail, Math.Min(_fire - 1.2, -_tail + 0.72));
        DrawTender(bin);
        DrawRolls();
        DrawEngine();
        if (Fine) DrawControls();
        if (Opens) DrawBench(bin.Front);
        DrawRoof();
        double mass = RoundTo(10000 * (D.Width / 2.1) * (Radius / 0.8) * (D.Wheelbase / 2.9), 100);
        return new(new("rolls", mass) { Gauge = Maths.Fixed(2 * Half - _wheel, 3), Wheelbase = D.Wheelbase });
    }

    private void DrawBoiler()
    {
        const int sides = 20;
        double r = _boiler, y = _middle, z = _front;
        void Drum(double from, double to, double radius, Material material) => Kit.Tube(Body, [new(0, y, from), new(0, y, to)], radius, material, sides);
        Drum(_fire - 0.1, _smoke, r, Material.Paint);
        Drum(_smoke - 0.01, z + 0.3, r * 1.03, Material.Trim);
        if (Near)
        {
            foreach (double t in new[] { 0.06, 0.36, 0.68, 0.97 }) // bands
            {
                double at = Maths.Lerp(_fire, _smoke, t);
                Drum(at - 0.025, at + 0.025, r + 0.012, Material.Chrome);
            }
            Kit.Tube(Body, [new(0, y, z + 0.29), new(0, y, z + 0.33), new(0, y, z + 0.36)], [r * 0.8, r * 0.78, r * 0.6], Material.Trim, sides); // the door of the smokebox
            Kit.Tube(Body, [new(0, y, z + 0.35), new(0, y, z + 0.41)], 0.035, Material.Chrome, 8);
            Kit.Strut(Body, new(-r * 0.72, y, z + 0.375), new(r * 0.72, y, z + 0.375), 0.03, 0.03, Material.Mechanical);
        }
        if (Fine)
            for (int i = 0; i < 10; i++)
            {
                double a = i / 10.0 * Math.PI * 2;
                Kit.Box(Body, new(Math.Cos(a) * r * 0.92, y + Math.Sin(a) * r * 0.92, z + 0.305), 0.035, 0.035, 0.03, Material.Mechanical);
            }
        string chimney = Kit.AddNode(new("Chimney", Body, new(0, _boilerTop, z + 0.02)) { Part = "chimney" });
        Kit.Tube(chimney, [.. new[] { _boilerTop - 0.08, _boilerTop + 0.08, _top - 0.12, _top - 0.09, _top + 0.02 }.Select(h => new Vec3(0, h, z + 0.02))], [0.17, 0.115, 0.1, 0.155, 0.17], Material.Trim, 14);
    }

    /// <summary>Firebox, the driver's floor and the coal bin behind it.</summary>
    private void DrawTender((double Rear, double Front) bin)
    {
        double w = _between, y = _floor;
        Kit.Slab(Body, (-w + 0.05, w - 0.05), (y, _boilerTop - 0.06), (_fire - 0.62, _fire - 0.02), Material.Paint);
        Kit.Slab(Body, (-w + 0.05, w - 0.05), (y, y + 0.09), (-_tail + 0.05, _fire - 0.6), Material.Trim);
        Kit.Slab(Body, (-w + 0.03, w - 0.03), (y + 0.05, y + 0.66), bin, Material.Paint);
        if (Near)
        {
            foreach (int side in CarBuild.BothSides) Kit.Slab(Body, (side * (w - 0.05), side * (w - 0.03)), (y + 0.1, y + 0.8), (bin.Rear + 0.02, _fire - 0.6), Material.Paint);
            Kit.Slab(Body, (-w + 0.04, w - 0.04), (y + 0.66, y + 0.8), (bin.Rear, bin.Rear + 0.03), Material.Paint);
        }
        Cargo.Load(Kit.Car, "coal", new(2 * (w - 0.08), bin.Front - bin.Rear - 0.06, y + 0.66, (bin.Rear + bin.Front) / 2, 0.05), Body, room: false);
        Kit.Tube(Body, [new(-Half + _wheel * 0.5, Radius, _axle), new(Half - _wheel * 0.5, Radius, _axle)], 0.07, Material.Mechanical, 10);
        foreach (int side in CarBuild.BothSides) Kit.Box(Body, new(side * (w - 0.07), Radius, _axle), 0.12, 0.34, 0.34, Material.Paint2);
    }

    /// <summary>They all roll, and the front one also steers.</summary>
    private void DrawRolls()
    {
        double z = _front, r = _roll;
        foreach (var (side, letter) in Sides)
        {
            Vec3 hub = new(side * (Half - _wheel / 2), Radius, _axle);
            string part = Kit.AddNode(new($"Wheel_R{letter}", Body, hub)
            {
                Part = "wheel", Wheel = new(Maths.Fixed(Radius, 3), Maths.Fixed(_wheel, 3), side, 1, 0), Cycle = [.. Way.Select(q => Maths.Fixed(q * StepTurn, 3))],
            });
            Spoked(part, hub, Radius, Radius * 0.9, _wheel / 2, 12, Material.Mechanical, Material.Frame, 32, 0.13);
        }

        double half = Math.Min(0.62, Half * 0.56), fork = half + 0.09;
        string yoke = Kit.AddNode(new("Yoke", Body, new(0, 2 * r + 0.1, z)) { Part = "yoke", Joint = new(Vec3.Up, -0.45, 0.45), Cycle = [0, 0.12, 0.2, 0, -0.2, -0.15, 0, 0.1, 0] });
        Kit.Box(yoke, new(0, 2 * r + 0.09, z), 2 * fork + 0.1, 0.09, 0.24, Material.Paint);
        foreach (int side in CarBuild.BothSides)
            Kit.Beam(yoke, [new(new(z + 0.12, 2 * r + 0.12), new(z - 0.12, 2 * r + 0.12), 0.035), new(new(z + 0.07, r - 0.08), new(z - 0.07, r - 0.08), 0.035)], Material.Paint, side * (fork + 0.02));
        Kit.Tube(Body, [new(0, 2 * r + 0.1, z), new(0, _middle - _boiler * 0.7, z)], 0.13, Material.Mechanical, 12);

        string roll = Kit.AddNode(new("Roll_Front", yoke, new(0, r, z)) { Part = "roller", Spin = Vec3.Right, Cycle = [.. Way.Select(q => Maths.Fixed(q * StepTurn * Radius / r, 3))] });
        foreach (int side in CarBuild.BothSides) Kit.Tube(roll, [new(side * 0.012, r, z), new(side * half, r, z)], r, Material.Mechanical, 28);
        Kit.Tube(yoke, [new(-fork - 0.07, r, z), new(fork + 0.07, r, z)], 0.06, Material.Mechanical, 8);
        if (!Fine) return;
        foreach (int side in CarBuild.BothSides)
            for (int i = 0; i < 6; i++)
            {
                double a = i / 6.0 * Math.PI * 2;
                Kit.Box(roll, new(side * (half + 0.005), r + Math.Cos(a) * r * 0.6, z + Math.Sin(a) * r * 0.6), 0.02, 0.09, 0.09, Material.Trim);
            }
    }

    /// <summary>The engine on top of the boiler.</summary>
    private void DrawEngine()
    {
        double r = _boiler, top = _boilerTop, y = top + 0.24, shaft = _fire - 0.12, side = _between + 0.05, wheel = Math.Min(0.46, _top - y - 0.2);
        string flywheel = Kit.AddNode(new("Flywheel", Body, new(side, y, shaft)) { Part = "flywheel", Spin = Vec3.Right, Run = 4 });
        Spoked(flywheel, new(side, y, shaft), wheel, wheel * 0.83, 0.055, 6, Material.Mechanical, Material.Frame, 26, 0.07);
        Kit.Tube(Body, [new(-_between + 0.02, y, shaft), new(side - 0.02, y, shaft)], 0.04, Material.Chrome, 8);
        foreach (int m in CarBuild.BothSides) Kit.Box(Body, new(m * r * 0.7, top + 0.08, shaft), 0.09, 0.42, 0.22, Material.Paint);
        double rear = Maths.Lerp(shaft, _smoke, 0.62), front = _smoke - 0.06;
        Kit.Box(Body, new(-0.06, top + 0.12, (rear + front) / 2), 0.36, 0.32, front - rear, Material.Paint, 0.08); // cylinder
        if (!Near) return;

        Kit.Tube(Body, [new(-0.06, top + 0.17, front - 0.02), new(-0.06, top + 0.17, front + 0.05)], 0.1, Material.Chrome, 12);
        Kit.Strut(Body, new(-0.06, top + 0.17, rear), new(-0.06, y, shaft), 0.05, 0.05, Material.Chrome);
        double valve = Maths.Lerp(shaft, _smoke, 0.8);
        Kit.Tube(Body, [new(0.18, top - 0.04, valve), new(0.18, top + 0.32, valve), new(0.18, top + 0.36, valve)], [0.05, 0.05, 0.02], Material.Chrome, 10);
        Hoop(Body, new(-_between, y, shaft), 0.17, 0.05, 0.035, Material.Mechanical, 16);
        Hoop(Body, new(-_between, Radius + 0.35, _axle + 0.32), 0.3, 0.06, 0.035, Material.Mechanical, 20);
        foreach (var (m, letter) in Sides) Lamp($"Headlight_{letter}", Body, new(m * (r + 0.12), _middle + 0.12, _front + 0.2), 0.085, 1, ring: Material.Chrome);
        foreach (int m in CarBuild.BothSides) Kit.Box(Body, new(m * r * 1.08, _middle + 0.1, _front + 0.16), 0.16, 0.03, 0.05, Material.Mechanical);
    }

    private void DrawControls()
    {
        double top = _boilerTop, z = _fire;
        Kit.Tube(Body, [new(-0.2, _floor + 0.05, z - 0.72), new(-0.2, top + 0.02, z - 0.82)], 0.02, Material.Mechanical, 6);
        SteeringWheel(Body, new(-0.2, top + 0.04, z - 0.83), 0.2, 0.35);
        foreach (double x in new[] { 0.05, 0.16, 0.27 }) Kit.Tube(Body, [new(x, top - 0.25, z - 0.63), new(x, top + 0.02, z - 0.72)], [0.01, 0.018], Material.Chrome, 5);
        Kit.Box(Body, new(0.05, _floor + 0.35, z - 0.63), 0.36, 0.3, 0.03, Material.Trim); // fire door
        Kit.Tube(Body, [new(0.28, top - 0.02, z - 0.625), new(0.28, top - 0.02, z - 0.66)], 0.07, Material.Chrome, 12);
    }

    private void DrawBench(double z)
    {
        string seat = Kit.AddNode(new("Seat_Driver", Body, new(0, _floor + 0.7, z - 0.12)) { Part = "seat" });
        Kit.Box(seat, new(-0.18, _floor + 0.78, z + 0.02), 0.5, 0.05, 0.3, Material.Wood);
        Kit.Box(seat, new(-0.18, _floor + 0.45, z + 0.04), 0.4, 0.62, 0.04, Material.Wood);
    }

    /// <summary>A roof on four posts, with a valance all round.</summary>
    private void DrawRoof()
    {
        double rear = -_tail - 0.05, front = Math.Min(_smoke - 0.35, _front - 0.45), w = Half - 0.06, y = _top - 0.17;
        double[] steps = Near ? [-1, -0.6, -0.2, 0.2, 0.6, 1] : [-1, -0.3, 0.3, 1];
        Kit.FrontPlate(Body, [(-w, y), .. steps.Select(q => (q * w, y + 0.17 * (1 - q * q) + 0.03)), (w, y)], rear, front, Material.Paint2);
        foreach (int side in CarBuild.BothSides)
        {
            Kit.Slab(Body, (side * (w - 0.02), side * (w + 0.012)), (y - 0.1, y + 0.035), (rear, front), Material.Paint);
            foreach (double z in new[] { rear + 0.12, front - 0.1 })
            {
                double x = side * (z < 0 ? _between - 0.06 : _boiler * 0.8), foot = z < 0 ? _floor + 0.6 : _middle + _boiler * 0.5;
                Kit.Tube(Body, [new(x, foot, z), new(x, y + 0.01, z)], 0.024, Material.Trim, 6);
            }
        }
        foreach (double z in new[] { rear, front }) Kit.Slab(Body, (-w, w), (y - 0.1, y + 0.035), (z - 0.012, z + 0.02), Material.Paint);
    }
}
