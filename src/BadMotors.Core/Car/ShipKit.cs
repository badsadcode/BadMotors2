namespace BadMotors.Core;

/// <summary>A wheelhouse to look into: windows all round, a door on each side, a desk with a wheel, a chair.</summary>
/// <param name="Front">Its front, as Z.</param>
internal sealed record Wheelhouse(double Front, double Length, double HalfWidth, double Floor, double Height)
{
    /// <summary>How far the windows begin above the floor.</summary>
    public double Sill { get; init; } = 0.95;
    /// <summary>How much narrower it is at the top of the windows.</summary>
    public double Taper { get; init; } = 0.05;
    /// <summary>How far the front windows lean out.</summary>
    public double Lean { get; init; }
    public double Bow { get; init; } = 0.12;
    /// <summary>Too high up to look into, so it has dark windows and nothing behind them.</summary>
    public bool IsEmpty { get; init; }
    /// <summary>Where the front is divided. The outermost pieces have no window.</summary>
    public double[] Cuts { get; init; } = [-1, -0.94, -0.34, 0.34, 0.94, 1];
}

/// <summary>
/// Everything a boat carries: rails, portholes, screws, fenders, houses. y = 0 is the water, the bow points to +Z.
/// Each boat is drawn at one size and then stretched along, across, and above the deck. The height counts from the water to the masthead, the draught from the water down.
/// </summary>
internal abstract class ShipKit(BodyKit kit) : MachineKit(kit)
{
    /// <summary>Eight beats at the helm: ahead, to port, back, to starboard. Everything on a boat keeps to them.</summary>
    private static readonly double[] Helm = [0, 0, 1, 1, 0, -1, -1, 0];

    protected static double[] HelmBeats(double share) => Beats(Helm, share);
    protected static double[] Beats(double[] beats, double share) => [.. beats.Select(q => q * share + 0.0)];

    protected static readonly Joint Rudderstock = new(Vec3.Up, -0.6, 0.6);

    protected static Func<double, double> Always(double value) => _ => value;

    /// <summary>What a game needs to float it.</summary>
    /// <param name="fullness">How much of its box the hull fills under water.</param>
    protected Drawn Afloat(Vessel hull, double fullness) => Afloat(fullness, hull.OpenEdges, hull.Shape);

    protected Drawn Afloat(double fullness, int openEdges, Hull? shape = null)
    {
        double draught = D.Draught!.Value;
        return new(new("water", Maths.Round(D.Length * D.Width * draught * fullness * 1025 / 10) * 10) { Draught = Maths.Fixed(draught, 3) }, OpenEdges: openEdges) { Shape = shape };
    }

    /// <summary>`n` numbers from a to b, both ends included: the posts of a rail. <see cref="BodyKit.Spread"/> keeps half a gap at the ends.</summary>
    protected static double[] Posts(double a, double b, int n) => [.. Enumerable.Range(0, n).Select(i => Maths.Lerp(a, b, (double)i / (n - 1)))];

    // ---------------------------------------------------------------- small parts

    /// <summary>A thin sheet through four corners: a window pane, a bent plate.</summary>
    protected void Pane(string part, Vec3[] corners, double thickness, Material material)
    {
        var out_ = Vec3.Cross(corners[1] - corners[0], corners[3] - corners[0]).Unit() * (thickness / 2);
        Kit.Claim(Kit.Car.Mesh.Prism([.. corners.Select(p => p + out_)], [.. corners.Select(p => p - out_)], material), part);
    }

    /// <summary>A guard rail along the points at its feet: posts, a hand rail, and wires between.</summary>
    protected void Guard(IReadOnlyList<Vec3> feet, double height, int wires = 1, double radius = 0.02, Material material = Material.Rim)
    {
        if (!Near) return;
        Vec3 Up(Vec3 p, double share) => p with { Y = p.Y + height * share };
        Kit.Tube(Body, [.. feet.Select(p => Up(p, 1))], radius, material, 5);
        if (Fine) for (int i = 1; i <= wires; i++) Kit.Tube(Body, [.. feet.Select(p => Up(p, (double)i / (wires + 1)))], radius * 0.6, material, 4);
        foreach (var p in feet) Kit.Tube(Body, [p, Up(p, 1)], radius * 0.9, material, 4);
    }

    /// <summary>A round window on a wall that faces `out_`.</summary>
    protected void Porthole(Vec3 at, Vec3 out_, double radius = 0.16)
    {
        if (!Near) return;
        Kit.Tube(Body, [at + out_ * -0.02, at + out_ * 0.03], radius * 1.25, Material.Chrome, 12);
        Kit.Tube(Body, [at + out_ * 0, at + out_ * 0.036], radius, Material.GlassDark, 12);
    }

    /// <summary>A ship's screw on its shaft, and the rudder behind it.</summary>
    /// <param name="id">Goes behind the names of both.</param>
    /// <param name="run">Radians a beat.</param>
    /// <param name="shaft">Its length, 0 for none.</param>
    /// <param name="rudder">Its length, 0 for none.</param>
    protected void Screw(string id, Vec3 at, double radius, double shaft, double rudder, int blades = 4, double run = 7, string parent = Body, Material material = Material.Bronze)
    {
        double r = radius;
        Vec3 Behind(double z) => at with { Z = at.Z + z };
        string screw = Kit.AddNode(new($"Propeller{id}", parent, at) { Part = "propeller", Spin = Vec3.Ahead, Run = run });
        Kit.Tube(screw, [Behind(r * 0.2), Behind(-r * 0.2), Behind(-r * 0.42)], [r * 0.2, r * 0.18, r * 0.05], material, 10);
        if (shaft != 0) Kit.Tube(parent, [Behind(shaft), Behind(r * 0.2)], r * 0.13, Material.Mechanical, 7);
        for (int i = 0; i < blades; i++)
        {
            double a = (double)i / blades * Math.PI * 2;
            Vec3 along = new(Math.Sin(a), Math.Cos(a), 0), chord = (new Vec3(Math.Cos(a), -Math.Sin(a), 0) * 0.75 + new Vec3(0, 0, 0.66)).Unit();
            Vec3 At(double q, double s) => at + along * (q * r) + chord * (s * r);
            Pane(screw, [At(0.12, -0.12), At(0.12, 0.12), At(0.72, 0.3), At(0.72, -0.3)], r * 0.05, material);
            Pane(screw, [At(0.72, -0.3), At(0.72, 0.3), At(1, 0.12), At(1, -0.12)], r * 0.04, material);
        }
        if (rudder == 0) return;
        string blade = Kit.AddNode(new($"Rudder{id}", parent, Behind(-r * 0.75)) { Part = "rudder", Joint = Rudderstock, Cycle = HelmBeats(0.4) });
        Kit.Box(blade, new(at.X, at.Y + r * 0.1, at.Z - r * 0.75 - rudder * 0.32), r * 0.13, r * 2.3, rudder, Material.Antifoul, r * 0.05);
        Kit.Tube(blade, [new(at.X, at.Y + r, at.Z - r * 0.75), new(at.X, at.Y + r * 2, at.Z - r * 0.75)], r * 0.1, Material.Mechanical, 6);
    }

    /// <summary>An old tyre over the side.</summary>
    protected void Bumper(Vec3 at, double r, int side)
    {
        Hoop(Body, at with { X = at.X + side * r * 0.24 }, r, r * 0.55, r * 0.24, Material.Rubber, Kit.Car.ByDetail(6, 9, 12));
        if (!Fine) return;
        foreach (double s in new[] { -0.3, 0.3 }) Kit.Tube(Body, [new(at.X + side * r * 0.2, at.Y + r * 0.8, at.Z + s * r), new(at.X, at.Y + r * 2, at.Z + s * r * 1.6)], 0.018, Material.Trim, 4);
    }

    /// <summary>Two posts for a rope, one behind the other.</summary>
    protected void Bollard(Vec3 at, double size = 1)
    {
        if (!Near) return;
        foreach (double q in new[] { -0.16, 0.16 })
        {
            Vec3 Post(double y) => new(at.X, at.Y + y * size, at.Z + q * size);
            Kit.Tube(Body, [Post(0), Post(0.26), Post(0.27), Post(0.33)], [0.06 * size, 0.06 * size, 0.085 * size, 0.085 * size], Material.Mechanical, 8);
        }
        Kit.Box(Body, at with { Y = at.Y + 0.02 * size }, 0.2 * size, 0.04 * size, 0.56 * size, Material.Mechanical);
    }

    /// <summary>A lifebuoy flat against a wall that faces sideways.</summary>
    protected void Lifebuoy(Vec3 at, int side, double radius = 0.34)
    {
        if (Near) Hoop(Body, at with { X = at.X + side * 0.05 }, radius, radius * 0.6, 0.05, Material.LifeRed, Fine ? 14 : 8);
    }

    /// <summary>A radar bar that goes round on its foot.</summary>
    protected void Radar(Vec3 at, double width, string name = "Radar")
    {
        Kit.Tube(Body, [at, at with { Y = at.Y + 0.28 }], [0.12, 0.09], Material.Plate, 8);
        string bar = Kit.AddNode(new(name, Body, at with { Y = at.Y + 0.3 }) { Part = "radar", Spin = Vec3.Up, Run = 1.6 });
        Kit.Box(bar, at with { Y = at.Y + 0.36 }, width, 0.14, 0.12, Material.Plate, Fine ? 0.03 : 0);
    }

    /// <summary>An anchor at home against the bow.</summary>
    protected void Anchor(Vec3 at, double s, int side)
    {
        if (!Near) return;
        Kit.Box(Body, at, 0.1 * s, 0.9 * s, 0.12 * s, Material.Mechanical);
        foreach (int q in CarBuild.BothSides) Kit.Box(Body, new(at.X + side * 0.04 * s, at.Y - 0.3 * s, at.Z + q * 0.24 * s), 0.12 * s, 0.34 * s, 0.16 * s, Material.Mechanical, 0.03 * s);
        Kit.Box(Body, at with { Y = at.Y - 0.44 * s }, 0.16 * s, 0.14 * s, 0.7 * s, Material.Mechanical);
    }

    /// <summary>A life raft in its white drum.</summary>
    /// <param name="lengthwise">It lies along the deck instead of across.</param>
    protected void Raft(Vec3 at, bool lengthwise = false)
    {
        if (!Near) return;
        Vec3 way = lengthwise ? new(0, 0, 0.55) : new(0.55, 0, 0), middle = at with { Y = at.Y + 0.34 };
        Kit.Tube(Body, [middle - way, middle + way], 0.3, Material.Plate, 12);
        foreach (double q in new[] { -0.6, 0.6 }) Kit.Box(Body, at with { Y = at.Y + 0.06 } + way * q, lengthwise ? 0.5 : 0.08, 0.12, lengthwise ? 0.08 : 0.5, Material.Mechanical);
    }

    /// <summary>A lantern that stands upright.</summary>
    protected void Lantern(string name, Vec3 at, double r = 0.07, Material material = Material.LightHead)
    {
        string lamp = Kit.AddNode(new(name, Body, at) { Light = "head" });
        Vec3 Up(double y) => at with { Y = at.Y + y };
        Kit.Tube(lamp, [Up(-r), Up(-r * 0.6)], r * 1.15, Material.Trim, 8);
        Kit.Tube(lamp, [Up(-r * 0.6), Up(r)], r, material, 8);
    }

    // ---------------------------------------------------------------- houses

    /// <summary>A house with cut corners, seen from above.</summary>
    protected void House((double Back, double Front) z, double half, (double Low, double High) y, (double Front, double Back) corners, Material material)
    {
        double w = half, f = corners.Front, a = corners.Back;
        Kit.FlatPlate(Body, [(w - f, z.Front), (w, z.Front - f * 1.3), (w, z.Back + a), (w - a, z.Back), (-w + a, z.Back), (-w, z.Back + a), (-w, z.Front - f * 1.3), (-w + f, z.Front)], y.Low, y.High, material);
    }

    /// <summary>A window with its frame on a wall that faces sideways.</summary>
    protected void Sash(int side, double x, (double Back, double Front) z, (double Low, double High) y)
    {
        Vec3[] Corners(double more, double off) =>
        [
            new(side * (x + off), y.Low - more, z.Back - more), new(side * (x + off), y.Low - more, z.Front + more),
            new(side * (x + off), y.High + more, z.Front + more), new(side * (x + off), y.High + more, z.Back - more),
        ];
        if (Near) Pane(Body, Corners(0.035, 0.004), 0.016, Material.Trim);
        Pane(Body, Corners(0, 0.014), 0.014, Material.GlassDark);
    }

    /// <summary>The same on a wall that faces ahead or back.</summary>
    protected void EndSash(int way, double z, (double Left, double Right) x, (double Low, double High) y)
    {
        Vec3[] Corners(double more, double off) =>
        [
            new(x.Left - more, y.Low - more, way * (z + off)), new(x.Right + more, y.Low - more, way * (z + off)),
            new(x.Right + more, y.High + more, way * (z + off)), new(x.Left - more, y.High + more, way * (z + off)),
        ];
        if (Near) Pane(Body, Corners(0.035, 0.004), 0.016, Material.Trim);
        Pane(Body, Corners(0, 0.014), 0.014, Material.GlassDark);
    }

    /// <summary>A closed door in a wall that faces sideways.</summary>
    protected void WallDoor(int side, double x, double z, double y, double height = 1.85, double width = 0.72)
    {
        if (!Near) return;
        Kit.Box(Body, new(side * x, y + height / 2, z), 0.05, height, width, Material.Trim);
        Kit.Box(Body, new(side * (x + 0.02), y + height / 2, z), 0.05, height - 0.08, width - 0.08, Material.Paint2, 0.01);
        if (!Fine) return;
        Porthole(new(side * (x + 0.045), y + height * 0.78, z), new(side, 0, 0), 0.13);
        Kit.Box(Body, new(side * (x + 0.06), y + height * 0.5, z - width * 0.32), 0.04, 0.04, 0.14, Material.Chrome);
    }

    /// <summary>A funnel with eight corners and a black top, out of three rings one on the other.</summary>
    /// <param name="corners">Its outline, from -1 to 1.</param>
    protected void Funnel((double X, double Z) at, (double X, double Z) size, (double X, double Z)[] corners, params (double Low, double High, Material Material)[] rings)
    {
        (double, double)[] outline = [.. corners.Select(p => (at.X + p.X * size.X, at.Z + p.Z * size.Z))];
        foreach (var (low, high, material) in rings) Kit.FlatPlate(Body, outline, low, high, material);
    }

    /// <returns>Edges where its skin gapes, always 0.</returns>
    protected int DrawWheelhouse(Wheelhouse h)
    {
        double w = h.HalfWidth, floor = h.Floor, sill = floor + h.Sill, head = floor + h.Height - 0.3, door = Math.Min(0.72, h.Length * 0.32);
        double[] lean = [0, 0, -h.Lean, -h.Lean, -h.Lean * 0.8, -h.Lean * 0.4];
        var walls = new BayBody(Kit, new()
        {
            Front = h.Front,
            Profile = [(w, floor), (w, sill), (w - h.Taper, head), (w - h.Taper - 0.04, floor + h.Height - 0.1), (w * 0.6, floor + h.Height - 0.03), (0, floor + h.Height)],
            Windows = (1, 2),
            Bays = [new(0.12), new(h.Length - door - 0.36, BayKind.Window), new(0.08), new(door, BayKind.Door), new(0.16)],
            Nose = new() { Cuts = h.Cuts, Windows = [.. Enumerable.Range(1, h.Cuts.Length - 3).Select(i => new[] { i })], Bow = h.Bow, Rake = r => lean[r] },
            Tail = new() { Cuts = [-1, -0.6, 0.6, 1], Windows = [[1]] },
            Paint = (_, _) => Material.Paint2,
            Lined = !h.IsEmpty,
            Doors = BayDoors.Hinged,
            Frame = 0.05,
            Inside = Material.Lining,
        });
        if (Near) Kit.Box(Body, new(0, head + 0.17, h.Front - h.Length / 2 + h.Lean * 0.4), w * 2 + 0.24, 0.05, h.Length + 0.3 + h.Lean, Material.Paint2); // eaves
        if (Opens && !h.IsEmpty) Furnish(h);
        return walls.OpenEdges;
    }

    private void Furnish(Wheelhouse h)
    {
        double y = h.Floor;
        Kit.Box(Body, new(0, y + 0.5, h.Front - 0.42), h.HalfWidth * 1.7, 0.9, 0.5, Material.WoodPale, 0.03);
        foreach (double x in new[] { -0.4, 0, 0.4 }) Kit.Box(Body, new(x * h.HalfWidth * 1.3, y + 1.0, h.Front - 0.4), 0.34, 0.16, 0.2, Material.Trim, 0.02);
        Vec3 hub = new(0, y + 0.92, h.Front - 0.76);
        string wheel = Kit.AddNode(new("SteeringWheel", Body, hub) { Part = "steering" });
        SteeringWheel(wheel, hub, 0.27, 1.45);
        Kit.Tube(wheel, [hub, hub with { Z = h.Front - 0.66 }], 0.03, Material.Mechanical, 6);
        if (h.Length > 1.7) Chair("Seat_Skipper", 0, y + 0.1, h.Front - 1.35);
    }
}
