namespace BadMotors.Core;

/// <summary>Which way a leg folds away.</summary>
internal enum Folding { Back, Front, In }

/// <summary>A leg with its wheels that folds away in flight.</summary>
/// <param name="Height">Where it hangs.</param>
/// <param name="Wheel">Radius of a wheel.</param>
/// <param name="Width">Width of a wheel.</param>
internal sealed record FoldingLeg(double X, double Height, double Z, double Wheel, double Width, Folding Fold)
{
    /// <summary>Wheels side by side.</summary>
    public int Wheels { get; init; } = 1;
    /// <summary>The cover that closes the hole behind it, how far below the leg that lies when it's up, and its width.</summary>
    public Material? Cover { get; init; }
    public double Gap { get; init; } = 0.12;
    public double CoverWidth { get; init; } = 0.34;
    public double Thick { get; init; } = 0.05;
    public double Steer { get; init; }
}

/// <summary>
/// What everything that flies has in common: wings with flaps, propellers, jet engines, legs that fold away, and rotors.
/// The numbers of an aircraft are metres on one of the usual size; <see cref="X"/>, <see cref="Y"/> and <see cref="Z"/> stretch them. z = 0 lies under the wing or the rotor.
/// </summary>
internal abstract class AircraftKit : MachineKit
{
    /// <summary>One flight in eight beats: flaps, wheels up, roll to both sides, climb and dive, wheels down.</summary>
    protected static readonly double[] FlapBeats = [0, -0.6, -0.6, 0, 0, 0, 0, 0], Roll = [0, 0, 0, 0, 1, -1, 0, 0], Pitch = [0, 0, 0, 0, 0, 0, 1, -1], GearBeats = [0, 0, 1, 1, 1, 1, 1, 0];

    /// <summary>How much longer, higher and wider than usual it is.</summary>
    protected readonly double Long, High, Wide;

    /// <param name="length">The usual length, height, and width of the body.</param>
    protected AircraftKit(BodyKit kit, double length, double height, double width) : base(kit)
    {
        (Long, High, Wide) = (D.Length / length, D.Height / height, (D.Body ?? D.Width) / width);
    }

    protected double X(double x) => x * Wide;
    protected double Y(double y) => y * High;
    protected double Z(double z) => z * Long;

    protected HullKey Key(string? name, double z, double bottom, double belt, double top, double width, double upper = 2.3, double lower = 2.3, bool sharp = false) =>
        new(Z(z), Y(bottom), Y(belt), Y(top), width * Wide, upper, lower, sharp, name);

    protected static double[] Times(double[] beats, double factor) => [.. beats.Select(v => Shapes.Tidy(v * factor, 3))];

    protected static Drawn Flying(RoundHull hull, double mass, double wheelbase, CarDeck? hold = null) => new(new("air", Maths.Round(mass)) { Wheelbase = wheelbase, Hold = hold }, OpenEdges: hull.OpenEdges);

    // ---------------------------------------------------------------- lights and seats

    /// <summary>A small red light on top of something.</summary>
    protected void Beacon(string name, Vec3 at, double radius = 0.05, string part = Body) =>
        Kit.Tube(Kit.AddNode(new(name, part, at) { Light = "tail" }), [at, at with { Y = at.Y + radius }, at with { Y = at.Y + radius * 1.6 }], [radius, radius * 0.9, radius * 0.4], Material.LightTail, 8);

    /// <summary>A pilot's place: a seat, a stick, and a panel in front.</summary>
    protected void Cockpit(Vec3 seat, Side panel, double width, string name = "Seat_Pilot")
    {
        if (!Opens) return;
        var (x, y, z) = seat;
        Chair(name, x, y, z);
        Kit.Tube(Body, [new(x, y, z + 0.36), new(x, y + 0.42, z + 0.3)], 0.018, Material.Trim, 6);
        Kit.Box(Body, panel.At(x), width, 0.24, 0.1, Material.Plastic, 0.03);
        if (!Fine) return;
        foreach (double q in new[] { -0.3, 0, 0.3 }) Kit.Tube(Body, [new(x + q * width, panel.Y + 0.02, panel.Z - 0.05), new(x + q * width, panel.Y + 0.02, panel.Z - 0.057)], 0.045, Material.Chrome, 10);
    }

    /// <summary>Two pilots side by side. The one on the left flies.</summary>
    protected void TwoPilots(double x, double y, double z, Side panel, double width)
    {
        Cockpit(new(x, y, z), panel, width);
        Cockpit(new(-x, y, z), panel, width, "Seat_Copilot");
    }

    // ---------------------------------------------------------------- wings

    /// <summary>One section in a plan of a wing: how far out it is, its height, its leading edge and its chord.</summary>
    protected readonly record struct Rib(double X, double Y, double Z, double Chord, double Thick, double Camber = 0.015);
    /// <summary>The same for a fin.</summary>
    protected readonly record struct FinRib(double Y, double Z, double Chord, double Thick = 0.09);

    protected static WingSection[] Span(int side, params Rib[] ribs)
    {
        double root = ribs[0].X, tip = ribs[^1].X;
        return [.. ribs.Select(r => new WingSection((r.X - root) / (tip - root), new(side * r.X, r.Y, r.Z), new(0, 0, -r.Chord), Vec3.Up, r.Thick, r.Camber))];
    }

    protected static WingSection[] Upright(double x, params FinRib[] ribs)
    {
        double foot = ribs[0].Y, tip = ribs[^1].Y;
        return [.. ribs.Select(r => new WingSection((r.Y - foot) / (tip - foot), new(x, r.Y, r.Z), new(0, 0, -r.Chord), Vec3.Right, r.Thick, 0))];
    }

    protected sealed record Wing(string Part, WingSection[] Sections);

    /// <summary>The left and the right wing, with the moving pieces of each side.</summary>
    protected Dictionary<int, Wing> DrawWings(Rib[] ribs, Func<int, ControlSurface[]> surfaces, double hinge = 0.74, Material material = Material.Paint2)
    {
        var wings = new Dictionary<int, Wing>();
        foreach (var (side, letter) in Sides)
        {
            string part = Kit.AddNode(new($"Wing_{letter}", Body, new(side * ribs[0].X, ribs[0].Y, ribs[0].Z - ribs[0].Chord * 0.3)) { Part = "wing" });
            wings[side] = new(part, Span(side, ribs));
            Aerofoil.Draw(Kit, part, wings[side].Sections, hinge, surfaces(side), material, Aerofoil.FromAbove);
        }
        return wings;
    }

    protected static ControlSurface Flap(int side, double from, double to) => new($"Flap_{CarBuild.Letter(side)}", (from, to), (-0.7, 0), FlapBeats) { Mirrored = side < 0 };
    protected static ControlSurface Aileron(int side, double from, double to, Material? colour = null) =>
        new($"Aileron_{CarBuild.Letter(side)}", (from, to), (-0.35, 0.35), Times(Roll, side * 0.32)) { Mirrored = side < 0, Colour = colour };
    protected static ControlSurface Elevator(int side, double from, double to, Material? colour = null) =>
        new($"Elevator_{CarBuild.Letter(side)}", (from, to), (-0.4, 0.4), Times(Pitch, 0.3)) { Mirrored = side < 0, Colour = colour };
    protected static ControlSurface Rudder(double from, double to, Material? colour = null) => new("Rudder", (from, to), (-0.4, 0.4), Times(Roll, -0.3)) { Colour = colour };

    // ---------------------------------------------------------------- engines

    protected void DrawAirscrew(string name, Vec3 at, Airscrew screw, string parent = Body) => screw.Draw(Kit, name, at, parent);

    /// <summary>A jet engine in its pod, with a fan that turns.</summary>
    /// <param name="at">The middle of its mouth.</param>
    protected void Turbofan(char letter, Vec3 at, double radius, double length)
    {
        double r = radius;
        string engine = Kit.AddNode(new($"Engine_{letter}", Body, at with { Z = at.Z - length / 2 }) { Part = "engine" });
        Vec3 At(double t) => at with { Z = at.Z - length * t };
        Kit.Tube(engine, [At(0), At(0.02), At(0.1), At(0.35), At(0.68), At(0.72)], [r * 0.88, r * 0.94, r, r, r * 0.8, r * 0.74], Material.Paint, 20, caps: false);
        Kit.Tube(engine, [At(0), At(0.01), At(0.045)], [r * 0.87, r * 0.95, r * 0.985], Material.Chrome, 20, caps: false);
        Kit.Tube(engine, [At(0), At(0.02), At(0.2)], [r * 0.875, r * 0.83, r * 0.79], Material.Underbody, 20, caps: false).ForEach(f => f.Flip()); // the inside of the mouth
        Kit.Tube(engine, [At(0.6), At(0.72), At(0.95)], [r * 0.6, r * 0.58, r * 0.4], Material.Mechanical, 16);
        Kit.Tube(engine, [At(0.9), At(1.04)], [r * 0.24, r * 0.04], Material.Underbody, 10);
        Kit.Tube(engine, [At(0.7), At(0.715)], r * 0.75, Material.Underbody, 20);

        string fan = Kit.AddNode(new($"Fan_{letter}", engine, At(0.14)) { Part = "fan", Spin = Vec3.Ahead, Run = 9 });
        Kit.Tube(fan, [At(0.2), At(0.19)], r * 0.79, Material.Underbody, 20);
        Kit.Tube(fan, [At(0.17), At(0.12), At(0.06)], [r * 0.26, r * 0.2, r * 0.02], Material.Rim, 12);
        if (!Near) return;
        int blades = Fine ? 16 : 8;
        for (int i = 0; i < blades; i++)
        {
            double a = (double)i / blades * Math.PI * 2, c = Math.Cos(a), s = Math.Sin(a);
            Kit.Box(fan, new(at.X + s * r * 0.5, at.Y + c * r * 0.5, at.Z - length * 0.15), r * (Fine ? 0.13 : 0.24), r * 0.54, 0.02, Material.Mechanical,
                frame: new(new(c * 0.8, -s * 0.8, 0.6), new(s, c, 0), new(-c * 0.6, s * 0.6, 0.8)));
        }
    }

    // ---------------------------------------------------------------- wheels

    protected void Tyre(string name, string parent, Vec3 hub, double radius, double width, int axle = 0, double steer = 0, bool plain = false) =>
        new MachineTyre(radius, width, Plain: plain).Fit(Kit, name, parent, hub, axle, steer);

    protected void Leg(string id, FoldingLeg leg)
    {
        var (x, y, z, r, w, fold) = leg;
        double thick = leg.Thick;
        int side = Math.Sign(x);
        bool inwards = fold == Folding.In;
        double up = fold switch { Folding.Back => 1.5, Folding.Front => -1.5, _ => -side * 1.5 };
        string gear = Kit.AddNode(new($"Gear_{id}", Body, new(x, y, z)) { Part = "gear", Joint = new(inwards ? Vec3.Ahead : Vec3.Right, Math.Min(0, up), Math.Max(0, up)), Cycle = Times(GearBeats, up) });
        double length = y - r;
        Kit.Tube(gear, [new(x, y, z), new(x, r + length * 0.45, z)], thick, Material.Mechanical, 10);
        Kit.Tube(gear, [new(x, r + length * 0.5, z), new(x, r, z)], thick * 0.66, Material.Chrome, 9);
        if (Near) Kit.Tube(gear, [new(x, y - length * 0.08, z + (inwards ? 0 : -0.26) * Math.Sign(up)), new(x, r + length * 0.5, z)], thick * 0.5, Material.Mechanical, 6);
        if (leg.Cover is { } cover)
        {
            double h = length * 0.72, middle = y - h / 2;
            if (inwards) Kit.Box(gear, new(x + side * leg.Gap, middle, z), 0.025, h, leg.CoverWidth, cover);
            else Kit.Box(gear, new(x, middle, z + leg.Gap * Math.Sign(up)), leg.CoverWidth, h, 0.025, cover);
        }
        double apart = w * 0.5 + 0.06;
        double[] hubs = leg.Wheels == 1 ? [x + (x != 0 ? side * (w / 2 + thick + 0.01) : 1e-4)] : [x + apart, x - apart];
        Kit.Tube(gear, [new(Math.Min(x, hubs.Min()), r, z), new(Math.Max(x + 1e-3, hubs.Max()), r, z)], thick * 0.6, Material.Mechanical, 7);
        foreach (var (i, hub) in hubs.Index())
            Tyre($"Wheel_{id}{(leg.Wheels > 1 ? i + 1 : "")}", gear, new(hub != 0 ? hub : 1e-4, r, z), r, w, leg.Steer != 0 ? 0 : 1, leg.Steer);
    }

    // ---------------------------------------------------------------- rotors

    /// <summary>The main rotor: drooping blades with painted tips.</summary>
    /// <param name="top">Height of its hub.</param>
    /// <param name="foot">Where its mast comes out.</param>
    /// <param name="chord">Width of a blade.</param>
    protected void MainRotor(double top, double foot, double radius, double chord, double z = 0, int blades = 4, string name = "Rotor", double run = 7, double phase = 0)
    {
        double y = top - 0.14, r = radius, c = chord, plate = Maths.Lerp(foot, y, 0.33);
        string rotor = Kit.AddNode(new(name, Body, new(0, top, z)) { Part = "rotor", Spin = Vec3.Up, Run = run });
        Kit.Tube(rotor, [new(0, foot, z), new(0, top, z)], 0.075, Material.Mechanical, 10);
        Kit.Tube(rotor, [new(0, y - 0.09, z), new(0, y + 0.07, z), new(0, top, z)], [0.2, 0.2, 0.08], Material.Mechanical, 12);
        if (Near) Kit.Tube(rotor, [new(0, plate - 0.04, z), new(0, plate, z)], 0.24, Material.Trim, 14);

        for (int i = 0; i < blades; i++)
        {
            double a = Math.PI / 4 + phase + i * Math.PI * 2 / blades;
            WingSection Blade(double q, double w, double thick, double droop)
            {
                double ca = Math.Cos(a), sa = Math.Sin(a);
                var back = new Vec3(-sa, 0, -ca);
                return new(new Vec3(ca * q, y - droop, z - sa * q) + back * (-w * 0.3), back * w + new Vec3(0, -0.05 * w, 0), Vec3.Up, thick, 0.01);
            }
            Vec3 Out(double angle, double q, double height) => new(Math.Cos(angle) * q, height, z - Math.Sin(angle) * q);
            Kit.Tube(rotor, [Out(a, 0.1, y), Out(a, r * 0.13, y)], [0.075, 0.055], Material.Mechanical, 8);
            Aerofoil.Draw(Kit, rotor, [Blade(r * 0.1, c * 0.45, 0.22, 0), Blade(r * 0.17, c, 0.12, 0.01), Blade(r * 0.6, c, 0.12, r * 0.022), Blade(r * 0.985, c, 0.12, r * 0.06), Blade(r, c * 0.6, 0.06, r * 0.062)], (0, 1), Material.Trim, crease: 45);
            if (!Fine) continue;
            Aerofoil.Draw(Kit, rotor, [Blade(r * 0.925, c * 1.012, 0.128, r * 0.0535), Blade(r * 0.965, c * 1.012, 0.128, r * 0.058)], (0, 1), Material.Paint2, Aerofoil.FromAbove, 45);
            Kit.Tube(rotor, [Out(a + 0.5, 0.2, plate), Out(a + 0.35, 0.32, y - 0.02)], 0.016, Material.Chrome, 6);
        }
    }

    protected void TailRotor(Vec3 hub, double radius, string parent, int blades = 3)
    {
        string rotor = Kit.AddNode(new("Rotor_Tail", parent, hub) { Part = "rotor", Spin = Vec3.Right, Run = 16 });
        Kit.Tube(rotor, [hub with { X = hub.X + 0.3 }, hub with { X = hub.X - 0.06 }], [0.09, 0.06], Material.Mechanical, 10);
        for (int i = 0; i < blades; i++)
        {
            double a = (double)i / blades * Math.PI * 2;
            Vec3 along = new(0, Math.Cos(a), Math.Sin(a)), across = new(0, -Math.Sin(a), Math.Cos(a));
            WingSection Blade(double q, double width, double thick) => new(hub + (along * (q * radius) + across * (-width * 0.4)), across * width + new Vec3(0.1 * width, 0, 0), Vec3.Right, thick, 0);
            Aerofoil.Draw(Kit, rotor, [Blade(0.08, 0.08, 0.3), Blade(0.24, 0.17, 0.12), Blade(1, 0.17, 0.1)], (0, 1), Material.Trim, crease: 45);
        }
    }

    // ---------------------------------------------------------------- finishing

    /// <summary>Small windows with cut corners, laid on both sides of the skin.</summary>
    /// <param name="line">Their height between the lines of the hull.</param>
    protected void Portholes(RoundHull hull, IEnumerable<double> places, double line, double width, double height)
    {
        const double cut = 0.64;
        (double A, double B)[] outline = Fine ? [(-1, -1 + cut), (-1, 1 - cut), (-1 + cut, 1), (1 - cut, 1), (1, 1 - cut), (1, -1 + cut), (1 - cut, -1), (-1 + cut, -1)] : [(-1, -1), (-1, 1), (1, 1), (1, -1)];
        foreach (double z in places)
        {
            double middle = hull.PointAt(z, line).Y;
            double SkinAt(double y) // how far out the skin is at this height
            {
                double low = 0, high = 0.9;
                for (int i = 0; i < 14; i++)
                {
                    double q = (low + high) / 2;
                    if (hull.PointAt(z, q).Y < y) low = q;
                    else high = q;
                }
                return hull.PointAt(z, low).X + 0.007;
            }
            foreach (var (side, _) in Sides)
                if (Kit.Car.AddFacing(outline.Select(p => new Vec3(side * SkinAt(middle + p.B * height / 2), middle + p.B * height / 2, z + p.A * width / 2)), Material.GlassDark, new(side, 0, 0)) is { } pane)
                    Kit.Claim([pane], Body);
        }
    }

    /// <summary>
    /// Sets an aircraft down on its main wheels and its tail wheel. Everything is drawn level, and here it's turned nose up and lowered.
    /// </summary>
    protected void SitDown((Side Hub, double Radius) main, (Side Hub, double Radius) tail)
    {
        static double Lowest(double angle, (Side Hub, double Radius) wheel) => wheel.Hub.Y * Math.Cos(angle) - wheel.Hub.Z * Math.Sin(angle) - wheel.Radius;
        double least = -0.5, most = 0.1;
        for (int i = 0; i < 40; i++) // nose up is a negative turn about X
        {
            double middle = (least + most) / 2;
            if (Lowest(middle, main) > Lowest(middle, tail)) least = middle;
            else most = middle;
        }
        double a = least, c = Math.Cos(a), s = Math.Sin(a), down = -Lowest(a, main);
        Vec3 Turn(Vec3 v) => new(v.X, v.Y * c - v.Z * s, v.Y * s + v.Z * c);
        Vec3 Place(Vec3 v) => Turn(v) with { Y = Turn(v).Y + down };

        var mesh = Kit.Car.Mesh;
        for (int i = 0; i < mesh.Points.Count; i++) mesh.Points[i] = Place(mesh.Points[i]);
        foreach (var f in mesh.Faces)
            if (f.Normals is not null) f.Normals = [.. f.Normals.Select(Turn)];
        foreach (var node in Kit.Car.Nodes.Values)
        {
            if (node.Name != Body) node.Pivot = Place(node.Pivot);
            node.TurnAxes(axis =>
            {
                var turned = Turn(axis);
                return new(Shapes.Tidy(turned.X, 5), Shapes.Tidy(turned.Y, 5), Shapes.Tidy(turned.Z, 5));
            });
        }
        D.Tilt = -a;
    }
}
