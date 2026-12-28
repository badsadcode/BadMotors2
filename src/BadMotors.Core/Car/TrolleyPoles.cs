namespace BadMotors.Core;

/// <summary>
/// What makes a trolleybus of a bus: two poles on turning bases, the housings in front of them, hooks to park them on, and a ladder up the back.
/// They're built with the poles on the wires. `Trolley_*` turns left and right, `Pole_*` on it goes up and down, and the shoe at the tip stays level by itself.
/// </summary>
internal sealed class TrolleyPoles(BodyKit kit, double tail, double low)
{
    private const string Body = "Body";
    private readonly double _half = kit.Car.Design.Width / 2, _length = kit.Car.Design.Length, _roof = kit.Car.Design.Height;
    private double Base => -_length * 0.02;

    public void Draw()
    {
        kit.Box(Body, new(0, _roof + 0.07, Base), 1.25, 0.12, 0.95, Material.Paint2, 0.03);
        Housings();
        if (kit.Detail > 0) foreach (int side in Workshop.BothSides) kit.Box(Body, new(side * 0.62, _roof - 0.01, Maths.Lerp(Base - 0.6, tail + 0.7, 0.5)), 0.22, 0.05, Base - tail - 1.4, Material.Mechanical); // planks for the fitter
        Hooks();
        foreach (int side in Workshop.BothSides) Pole(side);
        if (kit.Detail > 0) Ladder();
    }

    /// <summary>Resistors and switchgear.</summary>
    private void Housings()
    {
        const double gap = 0.18;
        double front = _length / 2 - 1.5, back = Base + 0.95;
        int n = kit.Detail > 0 ? 2 : 1;
        double box = (front - back - gap * (n - 1)) / n;
        for (int i = 0; i < n; i++)
        {
            double z = back + box / 2 + i * (box + gap);
            kit.Box(Body, new(0, _roof + 0.16, z), 1.5, 0.34, box, Material.Paint2, 0.08);
            if (kit.Detail == 0) continue;
            foreach (int side in Workshop.BothSides)
            {
                kit.Box(Body, new(side * 0.746, _roof + 0.15, z), 0.02, 0.16, box * 0.8, Material.Trim);
                if (kit.Fine) foreach (double q in BodyKit.Spread(-box * 0.38, box * 0.38, 7)) kit.Box(Body, new(side * 0.757, _roof + 0.15, z + q), 0.02, 0.15, 0.035, Material.Paint2);
            }
        }
    }

    private void Hooks()
    {
        double z = tail + 0.55;
        foreach (int side in Workshop.BothSides) kit.Box(Body, new(side * 0.31, _roof + 0.13, z), 0.05, 0.46, 0.05, Material.Trim);
        kit.Box(Body, new(0, _roof + 0.2, z), 0.66, 0.04, 0.04, Material.Trim);
        if (kit.Detail == 0) return;
        foreach (int side in Workshop.BothSides)
            foreach (int q in Workshop.BothSides) kit.Box(Body, new(side * 0.31 + q * 0.06, _roof + 0.39, z), 0.025, 0.12, 0.05, Material.Trim);
        foreach (int side in Workshop.BothSides) kit.Box(Body, new(side * 0.31, _roof + 0.345, z), 0.14, 0.025, 0.05, Material.Trim);
    }

    private void Pole(int side)
    {
        double x = side * 0.31, z = Base, y = _roof + 0.42, wire = _roof + 2.5, tip = -_length / 2 - 0.4;
        double angle = Math.Atan2(wire - 0.14 - y, z - tip), length = (z - tip) / Math.Cos(angle), down = Maths.Fixed(0.01 - angle, 3);
        Vec3 At(double along, double x, double off = 0) => new(x, y + Math.Sin(angle) * along + Math.Cos(angle) * off, z - Math.Cos(angle) * along + Math.Sin(angle) * off);
        char letter = Workshop.Letter(side);

        string turning = kit.AddNode(new($"Trolley_{letter}", Body, new(x, _roof + 0.13, z)) { Part = "trolley", Joint = new(Vec3.Up, -0.7, 0.7), Cycle = [0, 0.07, 0.03, 0, 0, 0, 0, 0, 0, -0.07, -0.05] });
        string pole = kit.AddNode(new($"Pole_{letter}", turning, new(x, y, z))
        {
            Part = "pole", Joint = new(Vec3.Right, down, 0.12),
            Cycle = side > 0 ? [0, 0.01, -0.01, down, down, down, down, 0, 0, 0.01, 0] : [0, 0.01, -0.01, 0, down, down, down, down, 0, 0.01, 0], // one after the other
        });
        string shoe = kit.AddNode(new($"Shoe_{letter}", pole, At(length, x)) { Part = "shoe", Hangs = true });

        kit.Tube(turning, [new(x, _roof + 0.1, z), new(x, _roof + 0.2, z), new(x, _roof + 0.21, z), new(x, _roof + 0.27, z)], [0.15, 0.15, 0.11, 0.11], Material.Trim, 12);
        foreach (int q in Workshop.BothSides) kit.Box(turning, new(x + q * 0.065, y - 0.05, z), 0.02, 0.24, 0.2, Material.Mechanical);
        kit.Tube(turning, [new(x - 0.09, y, z), new(x + 0.09, y, z)], 0.035, Material.Mechanical, 8);

        kit.Tube(pole, [At(-0.38, x), At(0.9, x), At(length, x)], [0.042, 0.04, 0.02], Material.Trim, 7);
        if (kit.Detail > 0) // the springs that press it up
        {
            foreach (int q in Workshop.BothSides) kit.Tube(pole, [At(-0.34, x + q * 0.1, -0.02), At(0.62, x + q * 0.1, -0.02)], 0.03, Material.Mechanical, 6);
            foreach (double end in new[] { -0.34, 0.62 }) kit.Tube(pole, [At(end, x - 0.13, -0.02), At(end, x + 0.13, -0.02)], 0.018, Material.Mechanical, 5);
        }

        var top = At(length, x);
        kit.Tube(shoe, [top + new Vec3(0, -0.05, 0), top + new Vec3(0, 0.08, 0)], 0.03, Material.Mechanical, 6);
        kit.Box(shoe, top + new Vec3(0, 0.1, 0), 0.05, 0.06, 0.26, Material.Mechanical);
        if (kit.Fine) foreach (int q in Workshop.BothSides) kit.Box(shoe, top + new Vec3(q * 0.022, 0.145, 0), 0.012, 0.05, 0.24, Material.Chrome);
    }

    private void Ladder()
    {
        const double width = 0.17;
        double x = _half * 0.45, z = tail - 0.1;
        foreach (double q in new[] { width, -width })
        {
            kit.Tube(Body, [new(x + q, low, z), new(x + q, _roof + 0.16, z), new(x + q, _roof + 0.2, z + 0.08), new(x + q, _roof + 0.14, z + 0.5)], 0.016, Material.Trim, 5);
            foreach (double y in new[] { low + 0.05, low + 0.55 }) kit.Box(Body, new(x + q, y, z + 0.05), 0.025, 0.025, 0.12, Material.Trim);
        }
        if (kit.Fine) for (double y = low + 0.12; y < _roof + 0.1; y += 0.3) kit.Tube(Body, [new(x - width, y, z), new(x + width, y, z)], 0.013, Material.Trim, 5);
    }
}
