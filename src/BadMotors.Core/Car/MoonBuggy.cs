namespace BadMotors.Core;

/// <summary>An open car for the moon: a frame, four wire wheels, two seats and a dish to phone home.</summary>
internal sealed class MoonBuggy(BodyKit kit) : FutureKit(kit)
{
    private double _wheel, _tyre, _frame;

    public Drawn Draw()
    {
        (_wheel, _tyre) = (Math.Min(D.WheelRadius, 0.17 * D.Length), 0.26 * B);
        _frame = _wheel + 0.14 * H;
        double axle = D.Length / 2 - _wheel - 0.05, x = Half - _tyre / 2;
        Kit.Box(Body, new(0, _frame, 0), 1.15 * B, 0.07, D.Length * 0.8, Material.DeckGrey, 0.02);
        foreach (int side in CarBuild.BothSides) Kit.Tube(Body, [new(side * 0.6 * B, _frame, D.Length * 0.42), new(side * 0.6 * B, _frame, -D.Length * 0.42)], 0.045, Material.Paint, 8);
        foreach (double z in new[] { 0.42, 0, -0.42 }) Kit.Tube(Body, [new(-0.6 * B, _frame, z * D.Length), new(0.6 * B, _frame, z * D.Length)], 0.04, Material.Paint, 8);
        foreach (var (side, letter) in Sides)
        {
            DrawWheel($"F{letter}", side, new(side * x, _wheel, axle), 0, 0.5);
            DrawWheel($"R{letter}", side, new(side * x, _wheel, -axle), 1, -0.5);
            Lamp($"Headlight_{letter}", Body, new(side * 0.42 * B, _frame + 0.1, D.Length * 0.43), 0.07, 1);
            TailBlock(letter, Body, new(side * 0.42 * B, _frame + 0.02, -D.Length * 0.44), new(side * 0.42 * B, _frame + 0.02, -D.Length * 0.44));
        }
        Chair("Seat_Driver", 0.33 * B, _frame + 0.03, -0.12 * S);
        Chair("Seat_Passenger", -0.33 * B, _frame + 0.03, -0.12 * S);
        DrawConsole();
        double bed = 0.8 * S, floor = _frame + 0.04;
        Load(Kit.AddFixed("Cargo"), new(0, floor, -1.05 * S), 0.95 * B, 0.5 * H, bed);
        Kit.AddSpace(new(Body, new(0, floor, -1.05 * S), 0.95 * B, 0.6 * H, bed) { Open = true });
        Dish(Body, new(-0.42 * B, _frame + 0.75 * H, 1.1 * S), 0.38 * U);
        Kit.Tube(Body, [new(-0.42 * B, _frame, 1.1 * S), new(-0.42 * B, _frame + 0.76 * H, 1.1 * S)], 0.03, Material.Mechanical, 7);
        if (Detailed) DrawFittings();
        return new(new("road", Maths.Round(50 * D.Length * D.Width / 10) * 10) { Gauge = Maths.Fixed(2 * x, 3), Wheelbase = Maths.Fixed(2 * axle, 3) });
    }

    private void DrawWheel(string id, int side, Vec3 hub, int axle, double steer)
    {
        string wheel = Kit.AddNode(new($"Wheel_{id}", Body, hub) { Part = "wheel", Wheel = new(Maths.Fixed(_wheel, 3), Maths.Fixed(_tyre, 3), side, axle, steer), Run = 1.4 });
        Spoked(wheel, hub, _wheel - 0.012, _wheel * 0.86, _tyre / 2, 8, Material.Mechanical, Material.Rim, 22, 0.1);
        if (Near)
        {
            int cleats = Fine ? 16 : 8;
            for (int i = 0; i < cleats; i++)
            {
                double a = (double)i / cleats * Math.PI * 2, c = Math.Cos(a), s = Math.Sin(a);
                Kit.Box(wheel, new(hub.X, _wheel + c * (_wheel - 0.01), hub.Z + s * (_wheel - 0.01)), _tyre, 0.02, 0.045, Material.Rim, frame: new(Vec3.Right, new(0, c, s), new(0, -s, c)));
            }
        }
        double inner = Half - _tyre - 0.05;
        foreach (double z in new[] { -0.2, 0.2 }) Kit.Tube(Body, [new(side * 0.56 * B, _frame - 0.02, hub.Z + z * S), new(side * inner, _wheel, hub.Z)], 0.026, Material.Mechanical, 6);
        Kit.Tube(Body, [new(side * inner, _wheel, hub.Z), new(side * (Half - _tyre * 0.5), _wheel, hub.Z)], 0.06, Material.Mechanical, 9);
        Kit.Mudguard(Body, new(hub.Z, _wheel), _wheel + 0.07, 0.02, BodyKit.Spread(0.15, Math.PI - 0.15, 7), _tyre * 0.55, Material.Paint, side * (Half - _tyre / 2));
        Kit.Tube(Body, [new(side * 0.6 * B, _frame, hub.Z), new(side * (Half - _tyre * 0.6), _wheel * 2 + 0.07, hub.Z)], 0.02, Material.Mechanical, 5);
    }

    /// <summary>The panel between the two of them, with a stick instead of a wheel.</summary>
    private void DrawConsole()
    {
        double z = 0.62 * S, y = _frame + 0.52 * H;
        Kit.Strut(Body, new(0, _frame, z), new(0, y, z), 0.12, 0.1, Material.Mechanical, Vec3.Ahead);
        Kit.Box(Body, new(0, y, z - 0.03), 0.62 * B, 0.3 * H, 0.1, Material.Paint2, 0.03);
        if (!Near) return;
        foreach (double x in new[] { -0.17, 0.17 }) Kit.Box(Body, new(x * B, y + 0.03, z - 0.085), 0.22 * B, 0.14 * H, 0.02, Material.LightGlow);
        Kit.Tube(Body, [new(0.05, _frame + 0.2, -0.05 * S), new(0.05, _frame + 0.55 * H, 0.05 * S)], 0.02, Material.Trim, 6);
        Kit.Tube(Body, [new(-0.02, _frame + 0.55 * H, 0.05 * S), new(0.12, _frame + 0.55 * H, 0.05 * S)], 0.025, Material.Rubber, 7);
    }

    private void DrawFittings()
    {
        // a roll bar over the seats, a battery in front, a whip aerial and a lamp on a post
        double top = Math.Min(D.Height, _frame + 1.42 * H), z = -0.5 * S;
        Kit.Tube(Body, [new(-0.58 * B, _frame, z), new(-0.54 * B, top - 0.12, z), new(-0.42 * B, top, z), new(0.42 * B, top, z), new(0.54 * B, top - 0.12, z), new(0.58 * B, _frame, z)], 0.032, Material.Paint, 8);
        BothTubes(Body, [new(0.52 * B, top - 0.16, z), new(0.58 * B, _frame, z - 0.75 * S)], 0.024, Material.Paint, 7);
        foreach (var (side, letter) in Sides) Lamp($"Light_Roof_{letter}", Body, new(side * 0.3 * B, top + 0.05, z + 0.05), 0.055, 1);
        Kit.Box(Body, new(0.1 * B, _frame + 0.14, 1.12 * S), 0.6 * B, 0.2, 0.42 * S, Material.Gilt, 0.03);
        Vents(Body, new(0.1 * B, _frame + 0.25, 1.12 * S), 0.44 * B, 0.3 * S, 5);
        Aerial(Body, new(0.52 * B, _frame, -1.4 * S), 1.5 * H);
        foreach (int side in CarBuild.BothSides) Kit.Box(Body, new(side * 0.36 * B, _frame + 0.05, 0.42 * S), 0.36 * B, 0.03, 0.34 * S, Material.Mechanical);
    }
}
