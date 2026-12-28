namespace BadMotors.Core;

/// <summary>What the tractor and the backhoe loader share: engine, gearbox, cab, fenders and four wheels, of which the front ones steer.</summary>
internal abstract class TractorKit : MachineKit
{
    protected const double CabFront = 0.06, CabLength = 1.36;

    /// <summary>Radius of a front wheel, distance from the middle to each axle, and half the width between the rear wheels.</summary>
    protected readonly double FrontRadius, Axle, Between;
    /// <summary>Height of the gearbox, the cab's floor, the hood and the roof.</summary>
    protected readonly double Low, Floor, Hood, Top;
    /// <summary>Half the width of the hood, its front, and the back of the gearbox.</summary>
    protected readonly double HalfHood, Nose, Rear;
    /// <summary>Width of a rear and of a front wheel.</summary>
    private readonly double _wide, _narrow;

    protected TractorKit(BodyKit kit) : base(kit)
    {
        FrontRadius = Radius * 0.6;
        _wide = Math.Min(0.42, Half * 0.42);
        _narrow = _wide * 0.66;
        Axle = Math.Max(D.Wheelbase, Radius + FrontRadius + 0.35) / 2;
        Between = Half - _wide;
        Floor = Radius + 0.3;
        Top = Math.Max(D.Height, Floor + 1.35);
        Nose = Axle + FrontRadius + 0.06;
        Hood = Maths.Lerp(Floor, Top, 0.36);
        Low = Radius * 0.62;
        HalfHood = Math.Min(0.32, Between - 0.14);
        Rear = -Axle - 0.3;
    }

    protected Drawn Finish(double mass, int openEdges) =>
        new(new("road", mass) { Gauge = Maths.Fixed(2 * Half - _wide, 3), Wheelbase = 2 * Axle }, OpenEdges: openEdges);

    private double Up(double t) => Maths.Lerp(Low, Hood, t);

    /// <param name="steering">What the front wheels do all day.</param>
    /// <param name="rolling">How far the rear wheels turn.</param>
    /// <returns>Edges where the cab gapes.</returns>
    protected int DrawChassis(double[] steering, double[] rolling)
    {
        double hw = Between - 0.06;
        Kit.Slab(Body, (-0.2, 0.2), (Low, Floor - 0.02), (-Axle - 0.3, 0.2), Material.Trim);
        Kit.Slab(Body, (-0.23, 0.23), (Low + 0.03, Hood - 0.12), (0.16, Nose - 0.24), Material.Mechanical);
        Kit.Tube(Body, [new(-Between - 0.02, Radius, -Axle), new(Between + 0.02, Radius, -Axle)], 0.15, Material.Trim, 10);
        Kit.Slab(Body, (-hw, hw), (Floor - 0.1, Floor), (CabFront - CabLength - 0.02, CabFront + 0.03), Material.Trim);
        DrawHood();
        foreach (var (side, letter) in Sides) DrawWheels(side, letter, steering, rolling);
        Kit.Box(Body, new(0, FrontRadius + 0.03, Axle), 2 * (Half - _narrow - 0.1), 0.12, 0.14, Material.Paint2);
        Kit.Box(Body, new(0, Maths.Lerp(FrontRadius, Low + 0.1, 0.5), Axle), 0.24, Math.Abs(Low - FrontRadius) + 0.2, 0.24, Material.Trim);
        return new DriversCab(0, hw, Floor, Top, CabFront, CabLength, SteeringWheel: true).Build(Kit, Body);
    }

    private void DrawHood()
    {
        double hh = HalfHood, high = Hood - Low, side = Up(0.55);
        Kit.Beam(Body, [new(CabFront + 0.02, Hood, side, hh), new(Nose - 0.2, Hood - 0.07, side, hh * 0.92), new(Nose, Hood - 0.17, side, hh * 0.86)], Material.Paint);
        Kit.Box(Body, new(0, Up(0.4), Nose - 0.1), hh * 1.5, high * 0.34, 0.22, Material.Trim);
        if (!Near) return;
        Kit.Box(Body, new(0, Up(0.72), Nose + 0.006), hh * 1.45, high * 0.26, 0.02, Material.Trim);
        if (Fine)
        {
            foreach (double q in BodyKit.Spread(-1, 1, 5)) Kit.Box(Body, new(0, Up(0.72 + q * 0.11), Nose + 0.018), hh * 1.4, 0.014, 0.014, Material.Mechanical);
            foreach (int m in CarBuild.BothSides)
                foreach (double z in BodyKit.Spread(CabFront + 0.25, Nose - 0.35, 7)) Kit.Box(Body, new(m * hh * 0.965, Hood - 0.27, z), 0.05, 0.14, 0.03, Material.Trim);
        }
        double x = -hh * 0.6, pipe = CabFront + 0.55;
        Kit.Tube(Body, [new(x, Hood - 0.06, pipe), new(x, Top - 0.35, pipe), new(x, Top - 0.24, CabFront + 0.48)], 0.035, Material.Mechanical, 8);
        Kit.Tube(Body, [new(x, Hood + 0.1, pipe), new(x, Hood + 0.55, pipe)], 0.06, Material.Trim, 10);
        foreach (var (m, letter) in Sides)
        {
            Lamp($"Headlight_{letter}", Body, new(m * hh * 0.55, Hood - 0.19, Nose + 0.02), 0.055, 1);
            Lamp($"Taillight_{letter}", Body, new(m * (Half - 0.1), 2 * Radius + 0.02, -Axle - Radius * 0.62), 0.045, -1, Material.LightTail);
        }
    }

    private void DrawWheels(int side, char letter, double[] steering, double[] rolling)
    {
        int n = Near ? 7 : 3;
        Kit.Beam(Body, [.. Enumerable.Range(0, n + 1).Select(i =>
        {
            double a = Maths.Lerp(-0.95, 1.0, (double)i / n), r = Radius + 0.07;
            Side At(double q) => new(-Axle + Math.Sin(a) * q, Radius + Math.Cos(a) * q);
            return new BeamStation(At(r + 0.035), At(r), _wide * 0.54);
        })], Material.Paint, side * (Half - _wide / 2 - 0.01)); // fender
        new MachineTyre(Radius, _wide, Lugs: 12).Fit(Kit, $"Wheel_R{letter}", Body, new(side * (Half - _wide / 2), Radius, -Axle), axle: 1, cycle: rolling);
        if (Near) Kit.Box(Body, new(side * (Between - 0.03), Floor + 0.2, -Axle + 0.16), 0.08, 0.4, Radius * 1.1, Material.Paint);

        double x = side * (Half - _narrow / 2 - 0.05), pin = x - side * (_narrow / 2 + 0.05);
        string knuckle = Kit.AddNode(new($"Steer_{letter}", Body, new(pin, FrontRadius, Axle)) { Part = "steering", Joint = new(Vec3.Up, -0.6, 0.6), Cycle = steering });
        Kit.Tube(knuckle, [new(pin, FrontRadius - 0.1, Axle), new(pin, FrontRadius + 0.16, Axle)], 0.045, Material.Trim, 8);
        new MachineTyre(FrontRadius, _narrow, 0.6).Fit(Kit, $"Wheel_F{letter}", knuckle, new(x, FrontRadius, Axle), steer: 0.6, cycle: [.. rolling.Select(v => v / 0.6)]);

        if (!Fine || side < 0) return;
        double step = side * (Between - 0.06 + 0.1), z = CabFront - 0.24;
        foreach (int i in new[] { 0, 1 }) Kit.Box(Body, new(step, Maths.Lerp(Low - 0.05, Floor - 0.1, i / 2.0), z), 0.24, 0.03, 0.3, Material.Mechanical);
        foreach (double q in new[] { -0.14, 0.14 }) Kit.Box(Body, new(step, (Low + Floor) / 2 - 0.08, z + q), 0.05, Floor - Low + 0.06, 0.03, Material.Trim);
    }
}
