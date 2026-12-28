namespace BadMotors.Core;

/// <summary>A tractor with a plough on its lift arms. The length slider stretches the plough.</summary>
internal sealed class Tractor(BodyKit kit) : TractorKit(kit)
{
    private const string Hitch = "Hitch";
    /// <summary>Height of the plough's beam.</summary>
    private const double Beam = 0.62;

    public Drawn Draw()
    {
        int open = DrawChassis([0, 0, 0, 0.45, 0.45, 0, -0.3, 0, 0], [0, 1.2, 2.4, 3.4, 4.4, 5.4, 4, 2, 0]);
        var hub = new Side(Rear + 0.06, Low + 0.05);
        double end = -Math.Max(Axle + Radius + 0.95, D.Length - Nose - 0.02), front = -Axle - Radius * 0.72;
        DrawHitch(hub, front);
        DrawPlough(front, end);
        return Finish(RoundTo(3400 * (D.Width / 2.1) * (D.Wheelbase / 2.3), 50), open);
    }

    /// <summary>The arms that lift whatever hangs on them.</summary>
    /// <param name="z">Where the plough begins.</param>
    private void DrawHitch(Side hub, double z)
    {
        Side foot = new(Rear + 0.05, Floor + 0.12), head = new(hub.Z - 0.42, hub.Y + 0.03);
        var range = BodyKit.FitRange(foot, head, hub, -0.03, 0.42);
        double up = range.Max;
        Turning(Hitch, Body, hub, range, [0, 0, up, up, up, up, up, 0, 0]);
        Kit.Pin(Body, hub, 0.36, 0.045);
        foreach (int side in CarBuild.BothSides)
        {
            Kit.Strut(Hitch, new(side * 0.3, hub.Y, hub.Z), new(side * 0.34, Beam - 0.08, z), 0.05, 0.09, Material.Mechanical);
            Kit.Strut(Hitch, new(side * 0.34, Beam - 0.1, z), new(side * 0.08, Beam + 0.5, z - 0.02), 0.06, 0.06, Material.Paint2);
        }
        Kit.Strut(Hitch, new(0, Beam + 0.48, z), new(0, hub.Y + 0.5, hub.Z - 0.05), 0.045, 0.045, Material.Mechanical);
        Kit.Box(Hitch, new(0, Beam - 0.08, z), 0.78, 0.09, 0.09, Material.Paint2);
        foreach (var (side, letter) in Sides) Kit.Ram($"Hitch_{letter}", Body, foot, Hitch, head, hub, range, side * 0.22, 0.035);
    }

    /// <summary>A slanting beam with three shares, and a small wheel at the end.</summary>
    private void DrawPlough(double front, double end)
    {
        Vec3 from = new(0.36, Beam, front - 0.02), to = new(-0.5, Beam, end + 0.3);
        Kit.Strut(Hitch, from, to, 0.1, 0.12, Material.Paint);
        const double turned = 0.72;
        double c = Math.Cos(turned), s = Math.Sin(turned);
        for (int i = 0; i < 3; i++)
        {
            double t = 0.12 + i * 0.4, x = Maths.Lerp(from.X, to.X, t), z = Maths.Lerp(from.Z, to.Z, t);
            void Sheet(double across, double y, double width, double height, double thick, Material material, double lean)
            {
                double up = Math.Cos(lean), back = -Math.Sin(lean);
                var frame = new Frame(new(c, 0, -s), new(s * back, up, c * back), new(s * up, -back, c * up));
                Kit.Box(Hitch, new(x + across * c, y, z + across * -s), width, height, thick, material, frame: frame);
            }
            Kit.Strut(Hitch, new(x, Beam, z), new(x + 0.02, 0.16, z + 0.05), 0.05, 0.12, Material.Paint, Vec3.Ahead);
            Sheet(-0.12, 0.27, 0.62, 0.34, 0.03, Material.Rim, 0.3);
            if (Near) Sheet(-0.1, 0.1, 0.56, 0.13, 0.025, Material.Mechanical, -0.35);
            if (Fine) Sheet(-0.16, 0.46, 0.5, 0.1, 0.03, Material.Rim, 0.75);
        }
        double wheel = end + 0.24;
        Kit.Tube(Hitch, [new(-0.62, 0.22, wheel), new(-0.56, 0.22, wheel)], 0.22, Material.Mechanical, 14);
        Kit.Strut(Hitch, new(-0.52, 0.22, wheel), new(-0.5, Beam + 0.12, wheel + 0.06), 0.05, 0.05, Material.Paint);
    }
}
