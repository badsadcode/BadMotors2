namespace BadMotors.Core;

/// <summary>A deck crane on its post. At rest its jib points to the bow, with a container under it that belongs on top of its stack.</summary>
internal sealed class DeckCrane(BodyKit kit, ContainerStacks boxes) : ShipKit(kit)
{
    /// <summary>How far the jib rises, in radians, and how much of that is left when it reaches out clear of the ship.</summary>
    private const double Rise = 0.42, Out = 0.35;
    // Sixteen beats: up, round to the quay, reach out, down with the box, and the same way home.
    private static readonly double[] Slew = [0, 0, 0.5, 1, 1, 1, 1, 1, 1, 1, 1, 0.5, 0, 0, 0, 0];
    private static readonly double[] Luff = [0, 1, 1, 1, Out, Out, Out, Out, Out, 1, 1, 1, 1, 0, 0, 0];
    private static readonly double[] Lower = [0, 0, 0, 0, 0, 0.5, 1, 0.5, 0, 0, 0, 0, 0, 0, 0, 0];

    /// <param name="z">Where its post stands.</param>
    /// <param name="hinge">How high the jib turns.</param>
    /// <param name="reach">From the post to the hook.</param>
    /// <param name="boxTop">The top of the container it holds.</param>
    /// <param name="late">How many beats it's behind.</param>
    public void Draw(char id, double z, double foot, double hinge, double reach, double boxTop, int late, Material paint)
    {
        double[] Late(double[] beats) => [.. beats.Select((_, i) => beats[(i - late + 16) % 16])];
        string crane = Kit.AddNode(new($"Crane_{id}", Body, new(0, hinge - 2.4, z)) { Part = "crane", Joint = new(Vec3.Up, -Math.PI, Math.PI), Cycle = [.. Late(Slew).Select(q => Maths.Fixed(q * (Math.PI / 2), 4))] });
        Kit.Tube(Body, [new(0, foot, z), new(0, hinge - 2.4, z)], [1.45, 1.25], Material.Paint2, 14);
        Kit.Tube(crane, [new(0, hinge - 2.45, z), new(0, hinge - 2.05, z)], 1.5, Material.Mechanical, 14);
        Kit.Box(crane, new(0, hinge - 0.05, z - 0.35), 2.5, 4.1, 2.7, Material.Paint2, 0.18);
        if (Near)
        {
            Kit.Box(crane, new(1.62, hinge + 0.55, z + 0.75), 0.95, 2.1, 1.7, Material.Paint2, 0.1);
            Kit.Box(crane, new(1.62, hinge + 0.75, z + 1.42), 0.8, 1.3, 0.46, Material.GlassDark);
            Kit.Box(crane, new(1.92, hinge + 0.85, z + 0.95), 0.4, 0.9, 1.0, Material.GlassDark);
            Kit.Box(crane, new(-1.27, hinge + 0.3, z - 0.4), 0.06, 1.7, 1.5, Material.Trim);
        }
        if (Opens) Kit.AddPlace(new(crane, new(1.62, hinge + 0.05, z + 0.6), "operator") { NoDoor = true, Exit = new(2.1, foot, z) });

        Side root = new(z + 1.15, hinge);
        double length = z + reach - root.Z;
        (double, double) range = (-1.15, 0.05);
        string jib = Kit.AddNode(new($"Jib_{id}", crane, root.At(0)) { Part = "boom", Joint = new(Vec3.Right, range.Item1, range.Item2), Cycle = [.. Late(Luff).Select(q => Maths.Fixed(-q * Rise, 3) + 0.0)] });
        (double Along, double Above, double Below, double Wide)[] sections = [(0, 0.3, 0.35, 0.9), (0.14, 0.75, 0.55, 0.62), (0.6, 0.6, 0.4, 0.5), (1.01, 0.28, 0.25, 0.4)];
        Kit.Beam(jib, [.. sections.Select(p => new BeamStation(root.Z + p.Along * length, root.Y + p.Above, root.Y - p.Below, p.Wide))], Material.BoxYellow);
        Kit.Pin(jib, root, 1.1, 0.24);
        if (Near) Kit.Tube(jib, [new(-0.45, hinge, z + reach), new(0.45, hinge, z + reach)], 0.42, Material.Mechanical, 12);
        if (Fine) foreach (double f in BodyKit.Spread(0.2, 0.98, 6)) Kit.Box(jib, new(0, hinge + Maths.Lerp(0.74, 0.3, f), root.Z + f * length), 0.5, 0.1, 0.14, Material.Trim);
        Kit.Ram($"Jib_{id}", crane, new(z + 1.1, hinge - 1.75), jib, new(root.Z + 0.27 * length, hinge - 0.45), root, range, 0, 0.24);
        DrawHoist(id, jib, new(0, hinge, z + reach), length, boxTop, Late(Lower), paint);

        string lamp = $"Light_Crane_{id}";
        Lantern(lamp, new(0, hinge + 2.12, z - 0.4), 0.12, Material.LightTail);
        Kit.Car.Nodes[lamp].MoveTo(crane);
    }

    /// <summary>The rope with its hook and the container on it.</summary>
    private void DrawHoist(char id, string jib, Vec3 tip, double length, double boxTop, double[] beats, Material paint)
    {
        double z = tip.Z, y = boxTop + 1.15, lift = length * Math.Sin(Rise * Out), drop = boxTop - ShipBox.Height - 2.6 + lift;
        string hoist = Kit.AddNode(new($"Hoist_{id}", jib, tip) { Part = "hoist", Hangs = true });
        string rope = Kit.AddNode(new($"Rope_{id}", hoist, tip) { Part = "rope", Reaches = $"Hook_{id}" });
        string hook = Kit.AddNode(new($"Hook_{id}", hoist, new(0, y, z)) { Part = "hook", Joint = new(Vec3.Up, Maths.Fixed(-drop - 2, 3), 0.8, true), Cycle = [.. beats.Select(q => Maths.Fixed(-q * drop, 3) + 0.0)] });
        string load = Kit.AddNode(new($"Load_{id}", hook, new(0, boxTop, z)) { Part = "container" });
        foreach (double x in new[] { -0.25, 0.25 }) Kit.Tube(rope, [tip with { X = x }, new(x, y, z)], 0.05, Material.Trim, 4);
        Kit.Box(hook, new(0, y, z), 0.9, 0.5, 0.6, Material.BoxYellow, Near ? 0.1 : 0);
        Kit.Box(hook, new(0, boxTop + 0.13, z), 2.3, 0.22, ShipBox.Length - 0.1, Material.BoxYellow);
        if (Near)
            foreach (int side in CarBuild.BothSides)
                foreach (int q in CarBuild.BothSides) Kit.Tube(hook, [new(0, y, z), new(side * 0.9, boxTop + 0.2, z + q * 2.4)], 0.045, Material.Trim, 4);
        boxes.DrawBox(load, new(0, boxTop - ShipBox.Height, z), paint);
    }
}
