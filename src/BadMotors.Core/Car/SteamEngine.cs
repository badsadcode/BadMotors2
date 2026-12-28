namespace BadMotors.Core;

/// <summary>A small steam engine that carries its water in tanks beside the boiler.</summary>
internal sealed class SteamEngine(BodyKit kit) : RailKit(kit)
{
    /// <summary>Height of the running plate, height and radius of the boiler, and length of the cab.</summary>
    private const double Plate = 1.36, BoilerY = 2.42, Boiler = 0.74, Cab = 2.0;
    private const int Segments = 18;

    private readonly double _half = kit.Car.Design.Width / 2, _front = kit.Car.Design.Length / 2;
    private double CabFront => -_front + 1.35 + Cab;
    private double CabBack => CabFront - Cab;
    /// <summary>Where the smokebox ends and the boiler begins.</summary>
    private double SmokeBox => _front - 1.55;

    public Drawn Draw()
    {
        Frame(Plate, D.Width - 0.1, D.Length - 0.5, Material.Paint2, 0.2);
        Kit.Box(Body, new(0, 1.0, 0.2), 0.9, 0.5, D.Length - 1.4, Material.Underbody);
        Kit.Slab(Body, (-_half + 0.05, _half - 0.05), (Plate - 0.02, Plate + 0.03), (-_front + 0.25, _front - 0.25), Material.Paint);
        DrawBoiler();
        foreach (int side in Workshop.BothSides) WaterTank(side);
        ChimneyAndDomes();

        var wall = new EndWall { Cuts = [-1, -0.6, 0.6, 1], Windows = [[0], [2]] };
        var cab = new BayBody(Kit, new()
        {
            Front = CabFront, Profile = Section(_half - 0.06, Plate + 0.03, Plate + 1.16, Plate + 1.98, Plate + 2.08, D.Height - 0.14), Windows = (2, 3), Nose = wall, Tail = wall, Doors = BayDoors.Hinged,
            Bays = [new(0.3), new(0.8, BayKind.Window), new(0.68, BayKind.Door), new(Cab - 1.78)], Paint = (r, _) => r < 4 ? Material.Paint : Material.Roof, Lined = true, Frame = 0.09,
        });
        foreach (var (side, role) in new[] { (-1, "driver"), (1, "crew") }) Kit.AddPlace(new(Body, new(side * 0.55, Plate + 0.03, CabFront - 0.75), role, "stand"));
        CoalBunker();
        WheelsAndRods();

        Buffers(_front - 0.25);
        foreach (var (way, letter) in Ends)
            foreach (int side in Workshop.BothSides) RoundLamp.Draw(Kit, $"Headlight_{letter}{Workshop.Letter(side)}", new(side * 0.92, Plate + 0.24, way * (_front - 0.24)), 0.11, way);
        RoundLamp.Draw(Kit, "Headlight_FT", new(0, BoilerY + Boiler + 0.1, _front - 0.5), 0.13, 1);
        return Finish(5500, cab.OpenEdges);
    }

    private static Vec3 Axis(double z) => new(0, BoilerY, z);

    private void DrawBoiler()
    {
        Kit.Tube(Body, [Axis(_front - 0.42), Axis(_front - 0.48), Axis(_front - 0.62), Axis(SmokeBox)], [Boiler * 0.5, Boiler * 0.9, Boiler + 0.03, Boiler + 0.03], Material.Trim, Segments);
        Kit.Tube(Body, [Axis(SmokeBox + 0.01), Axis(CabFront - 0.02)], Boiler, Material.Paint, Segments);
        if (Detail > 0)
            foreach (double t in new[] { 0.02, 0.34, 0.67 }) // bands
            {
                double z = Maths.Lerp(SmokeBox, CabFront, t);
                Kit.Tube(Body, [Axis(z + 0.03), Axis(z - 0.03)], Boiler + 0.014, Material.Chrome, Segments);
            }
        Kit.Tube(Body, [Axis(_front - 0.44), Axis(_front - 0.36)], [0.09, 0.05], Material.Chrome, 8);
        if (Fine) Kit.Tube(Body, [Axis(_front - 0.36), new(0.2, BoilerY - 0.16, _front - 0.35)], 0.02, Material.Chrome, 5);
        Kit.Box(Body, new(0, Plate + 0.22, _front - 1.0), 0.95, 0.55, 1.1, Material.Trim, taper: 0.92);
    }

    private void WaterTank(int side)
    {
        double back = CabFront, front = SmokeBox - 0.35, outside = _half - 0.06;
        string tank = Kit.AddNode(new($"Tank_{Workshop.Letter(side)}", Body, new(side, Plate, (back + front) / 2)) { Part = "water tank" });
        Kit.Slab(tank, (side * 0.62, side * outside), (Plate + 0.03, Plate + 1.22), (back, front), Material.Paint, 0.06);
        if (!Fine) return;
        foreach (double low in new[] { 0.2, 1.02 }) Kit.Slab(tank, (side * (_half - 0.064), side * (_half - 0.05)), (Plate + low, Plate + low + 0.04), (back + 0.12, front - 0.12), Material.Paint2);
        Kit.Tube(tank, [new(side * 0.95, Plate + 1.2, front - 0.4), new(side * 0.95, Plate + 1.3, front - 0.4)], 0.16, Material.Trim, 10);
        Kit.Tube(Body, [new(side * (Boiler + 0.06), BoilerY + 0.34, SmokeBox + 0.1), new(side * (Boiler + 0.06), BoilerY + 0.34, CabFront)], 0.018, Material.Chrome, 5);
    }

    private void ChimneyAndDomes()
    {
        double top = BoilerY + Boiler, z = _front - 1.02, height = D.Height;
        string chimney = Kit.AddNode(new("Chimney", Body, new(0, top, z)) { Part = "chimney" });
        Kit.Tube(chimney, [new(0, top - 0.1, z), new(0, top + 0.06, z), new(0, height - 0.18, z), new(0, height - 0.14, z), new(0, height - 0.05, z)], [0.3, 0.2, 0.23, 0.29, 0.28], Material.Trim, 14);
        Kit.Tube(chimney, [new(0, height - 0.055, z), new(0, height - 0.045, z)], 0.2, Material.Underbody, 12);

        void Dome(double at, double r, double h) =>
            Kit.Tube(Body, [new(0, top - 0.12, at), new(0, top - 0.02, at), new(0, top + h * 0.6, at), new(0, top + h * 0.88, at), new(0, top + h, at)], [r * 1.25, r, r * 0.96, r * 0.7, r * 0.2], Material.Paint, 14);
        Dome(Maths.Lerp(SmokeBox, CabFront, 0.24), 0.27, 0.5);
        Dome(Maths.Lerp(SmokeBox, CabFront, 0.6), 0.32, 0.58);
        if (Fine) foreach (double x in new[] { 0.1, -0.1 }) Kit.Tube(Body, [new(x, top - 0.02, CabFront + 0.35), new(x, top + 0.34, CabFront + 0.35)], [0.05, 0.035], Material.Chrome, 7); // safety valves
    }

    private void CoalBunker()
    {
        double back = -_front + 0.3;
        string bunker = Kit.AddNode(new("Bunker", Body, new(0, Plate, CabBack - 0.5)) { Part = "bunker" });
        foreach (int side in Workshop.BothSides) Kit.Slab(bunker, (side * (_half - 0.12), side * (_half - 0.06)), (Plate + 0.03, Plate + 1.32), (back, CabBack), Material.Paint);
        Kit.Slab(bunker, (-_half + 0.12, _half - 0.12), (Plate + 0.03, Plate + 1.32), (back, back + 0.06), Material.Paint);
        Cargo.Load(Kit.Car, "coal", new(D.Width - 0.25, CabBack - back - 0.07, Plate + 0.03, (back + 0.06 + CabBack) / 2, 1.4), bunker, room: false);
    }

    private void WheelsAndRods()
    {
        double radius = D.WheelRadius, first = _front - 2.75;
        double[] axles = [first, first - radius * 2.55, first - radius * 5.1];
        foreach (double z in axles) Wheelset(z, radius, spokes: Fine ? 11 : 7);
        Wheelset(-_front + 1.5, radius * 0.66);

        foreach (int side in Workshop.BothSides) // cylinder, piston rod, coupling rod and connecting rod
        {
            double x = side * 0.97, y = radius + 0.02, cylinder = _front - 1.35, crank = radius * 0.42, outside = side * 1.06, cross = cylinder - 1.0;
            Vec3 Rod(double z) => new(outside, y + 0.06, z);
            Kit.Tube(Body, [Rod(cylinder + 0.48), Rod(cylinder + 0.42), Rod(cylinder - 0.42), Rod(cylinder - 0.48)], [0.2, 0.26, 0.26, 0.2], Material.Paint, 14);
            Kit.Box(Body, new(side * 0.98, y + 0.36, cylinder), 0.36, 0.3, 0.72, Material.Paint, 0.06);

            string rods = Kit.AddNode(new($"Rods_{Workshop.Letter(side)}", Body, new(x, y, axles[1])) { Part = "rods" });
            var (up, ahead) = side > 0 ? (crank, 0.0) : (0.0, crank); // the two sides are a quarter turn apart
            Kit.Strut(rods, new(x, radius + up, axles[0] + ahead + 0.1), new(x, radius + up, axles[2] + ahead - 0.1), 0.045, 0.1, Material.Rim);
            foreach (double z in axles) Kit.Tube(rods, [new(x - side * 0.12, radius + up, z + ahead), new(x + side * 0.05, radius + up, z + ahead)], 0.075, Material.Mechanical, 8);

            Kit.Tube(Body, [Rod(cylinder - 0.46), Rod(cross)], 0.032, Material.Chrome, 6);
            Kit.Box(Body, Rod(cross), 0.1, 0.2, 0.2, Material.Mechanical);
            Kit.Box(Body, new(outside, y + 0.2, cylinder - 0.95), 0.08, 0.05, 1.0, Material.Mechanical);
            Kit.Strut(rods, Rod(cross), new(side * 1.05, radius + up, axles[1] + ahead), 0.05, 0.11, Material.Rim);
            Step(side * (_half - 0.14), 0.72, (CabBack + CabFront) / 2 - 0.35, 0.5);
        }
    }
}
