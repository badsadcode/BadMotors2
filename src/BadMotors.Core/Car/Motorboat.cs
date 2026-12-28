namespace BadMotors.Core;

/// <summary>A small open cruiser: a cuddy in front, a cockpit behind the screen, one big outboard.</summary>
internal sealed class Motorboat(BodyKit kit) : ShipKit(kit)
{
    private const double Floor = 0.2, CuddyHeight = 0.34;

    private double _s, _b, _stern, _bow, _step;
    private Vessel _hull = null!;

    public Drawn Draw()
    {
        (_s, _b, _bow, _stern) = (D.Length / 7.2, D.Width / 2.5, D.Length / 2, -(D.Length / 2) + 0.62 * (D.Length / 7.2));
        _step = 0.35 * _s; // where the cockpit ends
        _hull = DrawHull();
        double front = _step + 0.17, width = _hull.Half(front, _hull.Rail(front)) - 0.26;
        DrawCuddy(front, width);
        DrawScreen(front, width);
        if (Near) DrawCockpit();
        DrawArch();
        DrawFittings();
        DrawOutboard();
        return Afloat(_hull, 0.157);
    }

    private Vessel DrawHull()
    {
        double w = Half, draught = D.Draught!.Value, side = Math.Min(0.86, D.Height * 0.36);
        var rise = Vessel.Sheer(side, side + 0.02, side + 0.42, 0.3);
        var full = Vessel.Outline(0.93, 0.35, 0.42, 2.3);
        var low = Vessel.Outline(0.94, 0.3, 0.34, 1.7);
        return new(Kit, new()
        {
            Rail = 0.13,
            Lines =
            [
                new(_stern, _bow, rise, t => full(t) * w, Material.Paint2),
                new(_stern - 0.02, _bow - 0.14, t => rise(t) - 0.2, t => full(t) * w * 0.985, Material.Paint),
                new(_stern - 0.05, _bow - 0.55 * _s, t => 0.02 + 0.46 * Math.Pow(t, 3), t => low(t) * w * 0.86, Material.Paint2),
                new(_stern - 0.07, _bow - 0.75 * _s, t => -draught * 0.72 + (draught * 0.72 + 0.16) * Math.Pow(Math.Max(0, (t - 0.55) / 0.45), 2.4), Always(0)),
            ],
            Decks =
            [
                new(_step + 0.15, Always(Floor), Material.WoodPale),
                new(99, z => rise(Math.Min(1, Math.Max(0, (z - _stern) / (_bow - _stern)))), Material.Paint2, 0.1),
            ],
        });
    }

    /// <summary>A low lid on the foredeck with windows in its sides.</summary>
    private void DrawCuddy(double back, double width)
    {
        double front = Maths.Lerp(back, _bow, 0.62);
        Vec3[] Ring(double z, double share, double height)
        {
            double y = _hull.Rail(z) - 0.02, x = Math.Min(width * share, _hull.Half(z) - 0.14);
            return [new(-x, y, z), new(x, y, z), new(x * 0.84, y + height + 0.02, z), new(0, y + height + 0.07, z), new(-x * 0.84, y + height + 0.02, z)];
        }
        Vec3[][] rings = [Ring(back, 1, CuddyHeight), Ring(Maths.Lerp(back, front, 0.55), 0.92, CuddyHeight * 0.86), Ring(front, 0.62, 0.05)];
        Kit.Claim(Vintage.Loft(Kit.Car, rings, _ => Material.Paint2, 24), Body);
        foreach (int side in CarBuild.BothSides)
        {
            Vec3 OnWall(double along, double up)
            {
                var p = Vec3.Mix(Vec3.Mix(rings[0][1], rings[0][2], up), Vec3.Mix(rings[1][1], rings[1][2], up), along);
                return new(side * (p.X + 0.012), p.Y, p.Z);
            }
            Pane(Body, [OnWall(0.16, 0.3), OnWall(0.9, 0.34), OnWall(0.9, 0.76), OnWall(0.16, 0.78)], 0.02, Material.GlassDark);
        }
        if (!Near) return;
        double door = _step + 0.15, top = _hull.Rail(door) + CuddyHeight;
        Kit.Box(Body, new(0, _hull.Rail(Maths.Lerp(back, front, 0.4)) + CuddyHeight + 0.06, Maths.Lerp(back, front, 0.36)), 0.5, 0.05, 0.5, Material.GlassDark, 0.015);
        Kit.Box(Body, new(-0.3 * _b, (Floor + top) / 2, door - 0.02), 0.6, top - Floor - 0.12, 0.04, Material.WoodPale);
    }

    /// <summary>Three panes a side, and the frame along their top.</summary>
    private void DrawScreen(double z, double width)
    {
        var glass = Opens ? Material.Glass : Material.GlassDark;
        double low = _hull.Rail(z) + CuddyHeight, high = low + 0.5, x = width * 0.84, end = _step - 0.95 * _s;
        string screen = Kit.AddNode(new("Windshield", Body, new(0, low, z)) { Part = "window" });
        Vec3 middleLow = new(0, low + 0.05, z + 0.3), middleHigh = new(0, high + 0.02, z - 0.12);
        foreach (int side in CarBuild.BothSides)
        {
            Vec3 frontLow = new(side * x, low, z + 0.1), frontHigh = new(side * (x * 0.88), high, z - 0.28);
            Vec3 cornerLow = new(side * (width + 0.02), _hull.Rail(z) + 0.02, z), cornerHigh = new(side * (width - 0.02), high - 0.02, z - 0.32);
            Vec3 endLow = new(side * (width + 0.12), _hull.Rail(end) + 0.02, end), endHigh = new(side * (width + 0.02), _hull.Rail(end) + 0.42, end - 0.02);
            Pane(screen, [frontLow, middleLow, middleHigh, frontHigh], 0.012, glass);
            Pane(screen, [cornerLow, frontLow, frontHigh, cornerHigh], 0.012, glass);
            Pane(screen, [cornerLow, cornerHigh, endHigh, endLow], 0.012, glass);
            if (!Near) continue;
            Kit.Tube(screen, [new(0, high + 0.03, z - 0.12), frontHigh, cornerHigh with { Y = high - 0.01 }, endHigh, endLow], 0.018, Material.Chrome, 5);
            Kit.Tube(screen, [frontLow, frontHigh], 0.013, Material.Chrome, 4);
            Kit.Tube(screen, [cornerLow, cornerHigh], 0.013, Material.Chrome, 4);
        }
    }

    private void DrawCockpit()
    {
        double w = Half, z = _step - 0.28, x = -w * 0.42;
        Kit.Box(Body, new(x, Floor + 0.42, z + 0.1), 0.72 * _b, 0.84, 0.42, Material.Paint2, 0.04);
        Kit.Box(Body, new(x, Floor + 0.88, z + 0.02), 0.6 * _b, 0.1, 0.3, Material.Trim, 0.03);
        string wheel = Kit.AddNode(new("SteeringWheel", Body, new(x, Floor + 0.72, z - 0.18)) { Part = "steering" });
        SteeringWheel(wheel, new(x, Floor + 0.72, z - 0.2), 0.18, 1.2);
        Kit.Tube(wheel, [new(x, Floor + 0.72, z - 0.2), new(x, Floor + 0.7, z - 0.1)], 0.025, Material.Trim, 6);
        Chair("Seat_Driver", -1 * w * 0.42, Floor + 0.12, z - 0.78 * _s);
        Chair("Seat_Passenger", w * 0.42, Floor + 0.12, z - 0.78 * _s);

        double bench = _stern + 0.42;
        foreach (int q in new[] { 1, 0, -1 }) Kit.AddPlace(new(Body, new(q * w * 0.48, Floor + 0.51, bench + 0.03)));
        Kit.Box(Body, new(0, Floor + 0.2, bench), w * 1.5, 0.4, 0.46, Material.Paint2);
        Kit.Box(Body, new(0, Floor + 0.45, bench), w * 1.48, 0.12, 0.5, Material.Seat, 0.04);
        Kit.Box(Body, new(0, Floor + 0.66, bench - 0.22), w * 1.48, 0.34, 0.1, Material.Seat, 0.03);
    }

    /// <summary>The arch over the cockpit, with the lamps on it.</summary>
    private void DrawArch()
    {
        double z = _stern + 1.15 * _s, x = _hull.Half(z) - 0.07, foot = _hull.Rail(z) - 0.02, top = D.Height;
        Kit.Tube(Body, [new(x, foot, z + 0.3), new(x * 0.96, top - 0.55, z - 0.05), new(x * 0.8, top - 0.34, z - 0.14), new(-x * 0.8, top - 0.34, z - 0.14), new(-x * 0.96, top - 0.55, z - 0.05), new(-x, foot, z + 0.3)], 0.055, Material.Paint2);
        Kit.Tube(Body, [new(0, top - 0.34, z - 0.14), new(0, top - 0.07, z - 0.14)], 0.018, Material.Chrome, 5);
        Lantern("Light_Mast", new(0, top - 0.05, z - 0.14), 0.05);
        if (Near) Kit.Tube(Body, [new(0.35, top - 0.29, z - 0.14), new(0.35, top - 0.17, z - 0.14)], 0.19, Material.Plate, 12); // radar
    }

    /// <summary>Bow rail, cleats, fenders and lamps.</summary>
    private void DrawFittings()
    {
        if (Near)
        {
            Vec3[] rail = [.. _hull.Along(0, Fine ? 6 : 4, -0.07, 0.6, 0.985).Select(p => p with { X = Math.Max(0.03, p.X) })];
            foreach (int side in CarBuild.BothSides)
            {
                Guard([.. rail.Select(p => p.OnSide(side))], 0.38, 0, 0.016, Material.Chrome);
                foreach (double z in new[] { _stern + 0.3, _step - 0.4, _bow - 1.3 * _s }) Kit.Box(Body, new(side * (_hull.Half(z) - 0.065), _hull.Rail(z) + 0.035, z), 0.045, 0.05, 0.2, Material.Chrome);
                if (!Fine) continue;
                foreach (double z in new[] { _stern + 1.0 * _s, _step - 0.2 })
                {
                    double y = _hull.Rail(z), x = side * (_hull.Half(z, y - 0.3) + 0.09);
                    Kit.Tube(Body, [new(x, y - 0.62, z), new(x, y - 0.56, z), new(x, y - 0.16, z), new(x, y - 0.1, z)], [0.03, 0.09, 0.09, 0.03], Material.Plate, 9);
                    Kit.Tube(Body, [new(x, y - 0.1, z), new(side * (_hull.Half(z) - 0.06), y + 0.02, z)], 0.01, Material.Trim, 4);
                }
            }
            Kit.Tube(Body, [new(0, _hull.Rail(_bow) - 0.03, _bow - 0.2), new(0, _hull.Rail(_bow) - 0.01, _bow)], [0.05, 0.03], Material.Chrome, 7);
        }
        foreach (int side in CarBuild.BothSides)
        {
            double z = _bow - 0.9 * _s, y = _hull.Rail(z) - 0.08;
            NavLight(side, new(side * _hull.Half(z, y), y, z), Body);
        }
    }

    /// <summary>The swim step and the motor. All of it steers, only the screw turns.</summary>
    private void DrawOutboard()
    {
        double draught = D.Draught!.Value, z = _stern - 0.27 * _s, top = _hull.Rail(_stern), shaft = -draught + 0.21;
        if (Near) Kit.Box(Body, new(0, 0.16, _stern - 0.2 * _s), Half * 1.5, 0.05, 0.36 * _s, Material.WoodPale, 0.01);
        string motor = Kit.AddNode(new("Outboard", Body, new(0, top, z)) { Part = "engine", Joint = new(Vec3.Up, -0.55, 0.55), Cycle = HelmBeats(0.45) });
        Kit.Box(Body, new(0, top - 0.12, z + 0.17), 0.3, 0.34, 0.2, Material.Trim);
        Kit.Box(motor, new(0, top + 0.3, z - 0.02), 0.4, 0.5, 0.56 * _s, Material.Plastic, 0.09, taper: 0.88);
        if (Near) Kit.Box(motor, new(0, top + 0.16, z - 0.02), 0.415, 0.07, 0.575 * _s, Material.Rim, 0.05);
        Kit.Box(motor, new(0, (top + shaft) / 2 + 0.05, z), 0.13, top - shaft + 0.1, 0.24, Material.Plastic, 0.03);
        Kit.Box(motor, new(0, shaft + 0.24, z - 0.03), 0.3, 0.025, 0.42, Material.Plastic);
        Kit.Tube(motor, [new(0, shaft, z + 0.2), new(0, shaft, z + 0.08), new(0, shaft, z - 0.18)], [0.02, 0.075, 0.07], Material.Plastic);
        Kit.Plate(motor, [new(z + 0.1, shaft), new(z - 0.1, shaft), new(z - 0.16, -draught), new(z - 0.06, -draught)], -0.014, 0.014, Material.Plastic);
        Screw("", new(0, shaft, z - 0.22), 0.17, 0, 0, blades: 3, run: 11, parent: motor, material: Material.Rim);
    }
}
