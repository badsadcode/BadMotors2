namespace BadMotors.Core;

/// <summary>A rocket launcher: a block of tubes on a turntable. The tubes point over the cab, and lie flat on the road.</summary>
internal static class RocketRack
{
    private const string Deck = "Bed", Launcher = "Launcher", Rack = "Rack";
    private const int Columns = 10, Rows = 4;

    public static void Build(CarBuild car, BedPlace at)
    {
        var kit = new BodyKit(car, spareFine: true);
        var (w, y, back) = (at.Width, at.Y, at.Back);
        double z = back + Math.Min(0.95, at.Length * 0.3);
        Side hub = new(back + 0.5, y + 0.52), foot = new(hub.Z + 0.15, y + 0.2), head = new(hub.Z + 1.15, hub.Y + 0.02);
        var range = BodyKit.FitRange(foot, head, hub, -0.88, 0);

        car.AddNode(new(Deck, "Body", new(0, y, at.Middle)) { Part = "bed" });
        kit.Box(Deck, new(0, y - 0.03, at.Middle), w, 0.1, at.Length, Material.Paint);
        if (kit.Detail > 0) kit.Box(Deck, new(0, y + 0.024, at.Middle), w - 0.14, 0.012, at.Length - 0.12, Material.Mechanical);
        kit.Tube(Deck, [new(0, y, z), new(0, y + 0.1, z)], 0.55, Material.Trim, 18);

        car.AddNode(new(Launcher, "Body", new(0, y + 0.1, z)) { Part = "turntable", Joint = new(Vec3.Up, -1.7, 1.7), Cycle = [0, 0, 0, 0.7, 0.7, 0.7, 0.7, -0.4, -0.4, 0, 0, 0] });
        kit.Tube(Launcher, [new(0, y + 0.1, z), new(0, y + 0.18, z)], 0.52, Material.Paint, 18);
        foreach (int side in CarBuild.BothSides)
            kit.Plate(Launcher, [new(hub.Z - 0.13, y + 0.17), new(z + 0.4, y + 0.17), new(hub.Z + 0.12, hub.Y + 0.05), new(hub.Z - 0.13, hub.Y + 0.05)], side * 0.42, side * 0.48, Material.Paint);
        kit.Pin(Launcher, hub, 0.52, 0.055);

        double[] raised = [0, 0.4, 0.8, 0.8, 0.8, 0.8, 0.5, 0.5, 0.9, 0.9, 0.4, 0];
        car.AddNode(new(Rack, Launcher, hub.At(0)) { Part = "rocket rack", Joint = new(Vec3.Right, range.Min, range.Max), Cycle = [.. raised.Select(q => q != 0 ? q * range.Min : 0)] });
        MakeTubes(kit, hub.Y + 0.1, back + 0.04, at.Front - 0.1, Math.Min(0.2, (w - 0.24) / Columns));
        foreach (int side in CarBuild.BothSides) kit.Ram($"Rack_{CarBuild.Letter(side)}", Launcher, foot, Rack, head, hub, range, side * 0.3, 0.05);
    }

    private static void MakeTubes(BodyKit kit, double foot, double z0, double z1, double step)
    {
        double wide = Columns * step, high = Rows * step, middle = (z0 + z1) / 2, radius = step * 0.45;
        kit.Box(Rack, new(0, foot - 0.04, middle), wide * 0.92, 0.07, z1 - z0 - 0.5, Material.Paint);
        if (kit.Detail == 0)
        {
            kit.Box(Rack, new(0, foot + high / 2, middle), wide, high, z1 - z0, Material.Paint);
            foreach (double z in new[] { z1, z0 }) kit.Box(Rack, new(0, foot + high / 2, z), wide * 0.94, high * 0.9, 0.02, Material.Underbody);
            return;
        }
        for (int i = 0; i < Columns; i++)
            for (int j = 0; j < Rows; j++)
            {
                double x = (i - (Columns - 1) / 2.0) * step, h = foot + (j + 0.5) * step;
                var tube = kit.Tube(Rack, [new(x, h, z0), new(x, h, z1)], radius, Material.Frame, kit.Fine ? 8 : 6);
                CarBuild.Paint(tube.Where(f => f.Corners.Length != 4 || Math.Abs(kit.Car.Mesh.AreaNormal(f).Z) >= 1e-6), Material.Underbody); // the dark mouths
                if (kit.Fine) kit.Tube(Rack, [new(x, h, z1), new(x, h, z1 + 0.05)], [radius * 0.55, radius * 0.12], Material.Mechanical, 5);
            }
        foreach (double t in new[] { 0.1, 0.5, 0.9 }) // frames round the block
        {
            double z = Maths.Lerp(z0, z1, t);
            foreach (int side in CarBuild.BothSides) kit.Box(Rack, new(side * (wide / 2 + 0.015), foot + high / 2, z), 0.05, high + 0.08, 0.07, Material.Paint);
            kit.Box(Rack, new(0, foot + high + 0.02, z), wide + 0.08, 0.04, 0.07, Material.Paint);
        }
    }
}
