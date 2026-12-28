namespace BadMotors.Core;

/// <summary>A small aeroplane with a high wing, one propeller and four seats.</summary>
internal sealed class LightAircraft : AircraftKit
{
    /// <summary>Half the span, and the chord of the wing.</summary>
    private readonly double _reach, _chord;
    /// <summary>Half the width of the cabin.</summary>
    private double Cabin => Wide;

    public LightAircraft(BodyKit kit) : base(kit, 8.2, 2.7, 2) => (_reach, _chord) = (D.Width / 2, D.Chord!.Value);

    public Drawn Draw()
    {
        var hull = DrawBody();
        DrawPropeller();
        if (Near) DrawNose();
        foreach (var (side, letter) in Sides) DrawWing(side, letter);
        DrawTail();
        DrawWheels();
        if (Fine) DrawSmallParts();
        if (Opens) DrawCabin();
        return Flying(hull, 780 * Long * (_reach / 5.5) * High, D.Wheelbase);
    }

    private RoundHull DrawBody() => new(Kit, new()
    {
        Keys =
        [
            Key("nose", 2.06, 0.98, 1.17, 1.33, 0.5, 2.3, 2.3),
            Key("lip", 2.0, 0.88, 1.17, 1.41, 0.72, 2.5, 2.5),
            Key("cowl", 1.72, 0.76, 1.18, 1.5, 0.9, 2.6, 2.8),
            Key("wall", 1.3, 0.68, 1.22, 1.57, 0.97, 2.6, 3),
            Key("base", 0.98, 0.65, 1.27, 1.6, 0.99, 2.6, 3, true),
            Key("brow", 0.36, 0.64, 1.3, 2.1, 1, 3.4, 3.2, true),
            Key("mid", -0.6, 0.65, 1.31, 2.11, 1, 3.4, 3.2),
            Key("end", -1.42, 0.7, 1.32, 2.08, 0.94, 3.2, 3, true),
            Key("rear", -2.2, 0.82, 1.33, 1.66, 0.72, 2.6, 2.7, true),
            Key("tail", -5.35, 1.2, 1.36, 1.5, 0.1, 2.2, 2.2),
        ],
        Cuts = [("d0", Z(0.27)), ("d1", Z(-0.62)), ("q0", Z(-0.74)), ("q1", Z(-1.36)), ("x0", Z(0.14))],
        Lines = [("keel", -1), ("step", -0.6), ("band", -0.22), ("belt", 0), ("sill", 0.05), ("top", 0.43), ("ridge", 1)],
        Strips = [[1, 1, 1, 1, 1, 2], [2, 1, 1, 1, 2, 3], [3, 3, 2, 1, 3, 4]],
        Step = [2.2, 0.8, 0.36],
        Frame = 0.035,
        Openings =
        [
            new("base", "brow", "sill", "ridge") { Name = "Windshield", Across = true, Frame = 0.03 },
            new("d0", "d1", "step", "top") { Name = "Door", Kind = HullLid.Door, Pane = ("sill", "top") },
            new("q0", "q1", "sill", "top"),
            new("end", "rear", "top", "ridge") { Name = "RearWindow", Across = true },
        ],
        Cabin = ("base", "rear"),
        Paint = (t, z) => (t > 0 && z < Z(0.98)) || t is > -0.22 and < 0 ? Material.Paint2 : Material.Paint,
        Inside = Material.Lining,
    });

    private void DrawPropeller()
    {
        double z = Z(2.06), y = Y(1.17), r = Math.Min(0.94 * High, y - 0.2);
        string part = Kit.AddNode(new("Propeller", Body, new(0, y, z + 0.07)) { Part = "propeller", Spin = Vec3.Ahead, Run = 14 });
        Kit.Tube(part, [new(0, y, z - 0.02), new(0, y, z + 0.05), new(0, y, z + 0.15), new(0, y, z + 0.24), new(0, y, z + 0.3)], [0.17, 0.17, 0.145, 0.085, 0.01], Material.Paint2, 16);
        foreach (int m in CarBuild.BothSides)
        {
            WingSection Blade(double q, double chord, double twist, double thick) => new(
                new(-m * Math.Cos(twist) * chord / 2, y + m * q * r, z + 0.07 + Math.Sin(twist) * chord / 2),
                new(m * Math.Cos(twist) * chord, 0, -Math.Sin(twist) * chord), new(m * Math.Sin(twist), 0, Math.Cos(twist)), thick);
            Aerofoil.Draw(Kit, part, [Blade(0.1, 0.09, 1.1, 0.3), Blade(0.35, 0.15, 0.72, 0.13), Blade(0.7, 0.15, 0.42, 0.1), Blade(0.94, 0.11, 0.3, 0.08), Blade(1, 0.05, 0.28, 0.06)], (0, 1), Material.Trim, crease: 50);
        }
    }

    /// <summary>Holes for the engine to breathe through, a lamp and an exhaust pipe.</summary>
    private void DrawNose()
    {
        foreach (int side in CarBuild.BothSides) Kit.Box(Body, new(side * Cabin * 0.42, Y(1.24), Z(2.05)), Cabin * 0.4, 0.11, 0.05, Material.Underbody, 0.04);
        Kit.Box(Body, new(0, Y(0.93), Z(1.97)), Cabin * 0.6, 0.12, 0.12, Material.Underbody, 0.03);
        Lamp("Headlight_C", Body, new(0, Y(1.03), Z(2.03)), 0.05, 1);
        Kit.Tube(Body, [new(Cabin * 0.4, Y(0.8), Z(1.35)), new(Cabin * 0.42, Y(0.6), Z(1.27)), new(Cabin * 0.42, Y(0.55), Z(1.15))], 0.035, Material.Mechanical, 8);
    }

    private double WingHeight => Y(2.13);
    private double WingFront => Z(0.46);

    /// <summary>A wing that rises a little towards its tip, with a flap inside and an aileron outside.</summary>
    private void DrawWing(int side, char letter)
    {
        const double rise = 0.03, hinge = 0.74;
        double y = WingHeight, z = WingFront;
        WingSection Rib(double q, double chord, double thick, double camber) =>
            new(q, new(side * q * _reach, y + rise * q * _reach, z - (_chord - chord) * 0.35), new(0, -0.03 * chord, -chord), Vec3.Up, thick, camber);
        WingSection[] ribs = [Rib(0, _chord, 0.12, 0.025), Rib(0.5, _chord, 0.12, 0.025), Rib(0.965, _chord * 0.72, 0.11, 0.02), Rib(1, _chord * 0.52, 0.05, 0.01)];
        string wing = Kit.AddNode(new($"Wing_{letter}", Body, new(side * Cabin, y, z - _chord * 0.3)) { Part = "wing" });
        double root = Math.Min(0.2, (Cabin + 0.05) / _reach);
        void Skin((double, double) stretch, params WingSection[] list) => Aerofoil.Draw(Kit, wing, list, stretch, Material.Paint2, Aerofoil.FromAbove);
        Skin((0, hinge), ribs);
        Skin((hinge, 1), Aerofoil.Along(ribs, 0), Aerofoil.Along(ribs, root - 0.002));
        Skin((hinge, 1), Aerofoil.Along(ribs, 0.94), ribs[2], ribs[3]);
        Aerofoil.Draw(Kit, wing, ribs, hinge, new ControlSurface($"Flap_{letter}", (root, 0.52), (-0.7, 0), [0, -0.6, -0.6, 0, 0, 0, 0, 0]) { Mirrored = side < 0 }, Material.Paint2, Aerofoil.FromAbove);
        Aerofoil.Draw(Kit, wing, ribs, hinge, new ControlSurface($"Aileron_{letter}", (0.523, 0.938), (-0.35, 0.35), [0, 0, 0, 0, side * 0.32, -side * 0.32, 0, 0]) { Mirrored = side < 0 }, Material.Paint, Aerofoil.FromAbove);

        var tip = Aerofoil.Along(ribs, 0.985).Edge;
        NavLight(side, tip with { Z = tip.Z - 0.12 }, wing);
        var middle = Aerofoil.Along(ribs, 0.47).Edge;
        Vec3 foot = new(side * Cabin * 0.93, Y(0.86), Z(-0.12)), head = new(middle.X, middle.Y - 0.05, middle.Z - _chord * 0.36);
        Kit.Strut(Body, foot, head, 0.12, 0.034, Material.Frame);
        if (Fine) foreach (var end in new[] { foot, head }) Kit.Box(Body, end, 0.07, 0.06, 0.17, Material.Frame, 0.02);
    }

    private void DrawTail()
    {
        string tail = Kit.AddNode(new("Tail", Body, new(0, Y(1.4), Z(-5))) { Part = "tail" });
        WingSection Fin(double q, double z, double chord, double thick = 0.09) => new(q, new(0, Maths.Lerp(Y(1.42), D.Height, q), Z(z)), new(0, 0, -chord * Long), Vec3.Right, thick, 0);
        WingSection[] fin = [Fin(0, -4.3, 1.42), Fin(0.9, -5.02, 0.84), Fin(1, -5.2, 0.6, 0.05)];
        Aerofoil.Draw(Kit, tail, fin, (0, 0.6), Material.Paint);
        Aerofoil.Draw(Kit, tail, [Aerofoil.Along(fin, 0.93), fin[2]], (0.6, 1), Material.Paint);
        Aerofoil.Draw(Kit, tail, fin, 0.6, new ControlSurface("Rudder", (0.02, 0.925), (-0.4, 0.4), [0, 0, 0, 0, -0.3, 0.3, 0, 0]), Material.Paint);
        Aerofoil.Draw(Kit, tail, [new(new(0, Y(1.42), Z(-3.2)), new(0, 0, Z(-1.7)), Vec3.Right, 0.05, 0), new(new(0, Y(1.66), Z(-4.3)), new(0, 0, Z(-0.6)), Vec3.Right, 0.05, 0)], (0, 1), Material.Paint); // the ridge in front of the fin

        double reach = _reach * 0.31;
        foreach (var (side, letter) in Sides)
        {
            WingSection Rib(double q, double z, double chord, double thick = 0.09) => new(q, new(side * q * reach, Y(1.4), Z(z)), new(0, 0, -chord * Long), Vec3.Up, thick, 0);
            WingSection[] ribs = [Rib(0, -4.62, 1.1), Rib(0.95, -4.86, 0.78), Rib(1, -4.98, 0.56, 0.05)];
            Aerofoil.Draw(Kit, tail, ribs, (0, 0.58), Material.Paint2, Aerofoil.FromAbove);
            Aerofoil.Draw(Kit, tail, [Aerofoil.Along(ribs, 0.95), ribs[2]], (0.58, 1), Material.Paint2, Aerofoil.FromAbove);
            Aerofoil.Draw(Kit, tail, ribs, 0.58, new ControlSurface($"Elevator_{letter}", (0.07, 0.945), (-0.4, 0.4), [0, 0, 0, 0, 0, 0, 0.32, -0.3]) { Mirrored = side < 0 }, Material.Paint, Aerofoil.FromAbove);
        }
        Vec3 Light(double up) => new(0, D.Height + up, Z(-5.42));
        Kit.Tube(Kit.AddNode(new("Taillight", tail, Light(0)) { Light = "tail" }), [Light(0), Light(0.05), Light(0.08)], [0.045, 0.045, 0.02], Material.LightTail, 8);
    }

    /// <summary>Three wheels in spats.</summary>
    private void DrawWheels()
    {
        double z = Z(-0.5), r = Radius, track = Math.Max(Cabin + 0.62, 1.12);
        foreach (var (side, letter) in Sides)
        {
            Kit.Strut(Body, new(side * Cabin * 0.75, Y(0.76), z), new(side * track, r + 0.05, z), 0.15, 0.035, Material.Frame);
            Tyre($"Wheel_R{letter}", Body, new(side * (track + 0.04), r, z), r, 0.15, axle: 1);
            Spat(Kit.AddNode(new($"Spat_{letter}", Body, new(side * track, r, z)) { Part = "fairing" }), new(side * (track + 0.04), r, z), r);
        }
        double front = z + D.Wheelbase, small = r * 0.88;
        string leg = Kit.AddNode(new("Nose_Leg", Body, new(0, Y(0.8), front)) { Part = "fork", Joint = new(Vec3.Up, -0.4, 0.4), Cycle = [0, 0, 0, 0, -0.3, 0.3, 0, 0] });
        Kit.Tube(leg, [new(0, Y(0.85), front), new(0, small * 2.05, front)], 0.035, Material.Chrome, 10);
        Kit.Tube(leg, [new(0, Y(0.9), front), new(0, Y(0.66), front)], 0.05, Material.Trim, 10);
        Tyre("Wheel_N", leg, new(1e-4, small, front), small, 0.13, steer: 0.4);
        Spat(leg, new(0, small, front), small);
    }

    private void Spat(string part, Vec3 hub, double radius)
    {
        PodRing Ring(double t, double width, double height) => new(hub.Z + t * radius * 1.9, hub.Y + radius * 0.26 + (t < 0 ? -t * 0.05 : 0), 0.125 * width, radius * 0.98 * height);
        Kit.Pod(part, [Ring(0.62, 0.1, 0.05), Ring(0.5, 0.75, 0.55), Ring(0.2, 1, 0.92), Ring(-0.2, 0.95, 0.88), Ring(-0.7, 0.55, 0.45), Ring(-1.1, 0.12, 0.1)], Material.Paint, hub.X, 2.6, 12);
    }

    private void DrawSmallParts()
    {
        Kit.Strut(Body, new(0, Y(1.62), Z(-2.5)), new(0, Y(1.95), Z(-2.62)), 0.012, 0.012, Material.Trim); // aerial
        double x = -_reach * 0.45, y = WingHeight, z = WingFront;
        Kit.Tube("Wing_R", [new(x, y, z - 0.1), new(x, y - 0.16, z - 0.12), new(x, y - 0.16, z + 0.12)], 0.009, Material.Chrome, 5); // measures the airspeed
        foreach (int side in CarBuild.BothSides) Kit.Box(Body, new(side * Cabin * 0.98, Y(0.7), Z(0.0)), 0.16, 0.025, 0.16, Material.Mechanical);
    }

    /// <summary>Two seats, a bench, and a panel with a yoke for each pilot.</summary>
    private void DrawCabin()
    {
        double y = Y(0.76), w = Cabin;
        Kit.Box(Body, new(0, y, Z(-0.3)), w * 1.3, 0.03, Z(2.1), Material.Interior);
        foreach (int side in CarBuild.BothSides)
        {
            double x = side * w * 0.46;
            Chair(side > 0 ? "Seat_Pilot" : "Seat_Copilot", x, y, Z(-0.15));
            Kit.Tube(Body, [new(x, Y(1.3), Z(0.72)), new(x, Y(1.3), Z(0.46))], 0.014, Material.Trim, 6);
            Kit.Tube(Body, [new(x - 0.13, Y(1.36), Z(0.45)), new(x - 0.11, Y(1.29), Z(0.45)), new(x + 0.11, Y(1.29), Z(0.45)), new(x + 0.13, Y(1.36), Z(0.45))], 0.015, Material.Trim, 6);
        }
        string bench = Kit.AddNode(new("Seat_Rear", Body, new(0, y, Z(-1.0))) { Part = "seat" });
        Kit.Box(bench, new(0, y + 0.22, Z(-1.0)), w * 1.5, 0.22, 0.44, Material.Seat, 0.05);
        Kit.Box(bench, new(0, y + 0.55, Z(-1.0) - 0.25), w * 1.45, 0.58, 0.1, Material.Seat, 0.05);
        Kit.Box(Body, new(0, Y(1.29), Z(0.8)), w * 1.72, 0.3, 0.12, Material.Plastic, 0.04);
        if (!Fine) return;
        for (int i = 0; i < 6; i++)
        {
            double x = (i % 3 - 1) * 0.15 + w * 0.42, up = Y(1.35) - i / 3 * 0.13;
            Kit.Tube(Body, [new(x, up, Z(0.8) - 0.062), new(x, up, Z(0.8) - 0.068)], 0.05, Material.Chrome, 10);
        }
    }
}
