namespace BadMotors.Core;

/// <summary>
/// What machines have in common. y = 0 is the ground, the nose points to +Z, and z = 0 is the middle of the tracks or halfway between the axles. A house turns about the origin.
/// Whatever moves is a part with a <see cref="Joint"/>, hung on the part that carries it: Body, Swing, Boom, Arm, Bucket. <see cref="Motion"/> explains the rest.
/// </summary>
internal abstract class MachineKit
{
    protected const string Body = "Body";

    protected readonly BodyKit Kit;
    protected readonly CarDesign D;
    /// <summary>Half the width, and radius of a wheel or of a track's sprocket.</summary>
    protected readonly double Half, Radius;
    protected bool Fine => Kit.Fine;
    protected bool Near => Kit.Detail > 0;
    protected bool Opens => Kit.Car.Detail.Opens;

    protected MachineKit(BodyKit kit)
    {
        (Kit, D) = (kit, kit.Car.Design);
        (Half, Radius) = (D.Width / 2, D.WheelRadius);
    }

    /// <summary>L is the left side, R the right one.</summary>
    protected static readonly (int Side, char Letter)[] Sides = [(1, 'L'), (-1, 'R')];

    protected static double RoundTo(double x, double step) => Maths.Round(x / step) * step;

    /// <summary>A point at a distance along a direction and another one across it.</summary>
    protected static Side Go(Side from, Side along, double distance, Side across = default, double offset = 0) =>
        new(from.Z + along.Z * distance + across.Z * offset, from.Y + along.Y * distance + across.Y * offset);

    // ---------------------------------------------------------------- parts

    /// <summary>A part that turns about an axle across the machine.</summary>
    protected string Turning(string name, string parent, Side hub, (double Min, double Max) range, double[]? day, string? part = null) =>
        Kit.AddNode(new(name, parent, hub.At(0)) { Part = part ?? name.ToLowerInvariant(), Joint = new(Vec3.Right, range.Min, range.Max), Cycle = day });

    /// <summary>A curled sheet between two cheeks, open where the outline is, with teeth on its last point.</summary>
    /// <param name="middle">A point inside.</param>
    /// <param name="ahead">The way the teeth look.</param>
    protected void Scoop(string part, Side[] outline, Side middle, double halfWidth, Side ahead, int teeth)
    {
        int last = outline.Length - 1;
        Side[] inner = [.. outline.Select((p, i) => i == 0 || i == last ? new Side(p.Z, p.Y + (i > 0 ? 0.03 : -0.03)) : Side.Mix(p, middle, 0.06))];
        var lip = outline[last];
        int way = Math.Sign(ahead.Z);
        Kit.Beam(part, [.. outline.Select((p, i) => new BeamStation(p, inner[i], halfWidth - 0.03))], Material.Paint2);
        foreach (int side in CarBuild.BothSides) Kit.Plate(part, outline, side * (halfWidth - 0.035), side * halfWidth, Material.Paint2);
        if (Near)
            foreach (double x in BodyKit.Spread(-halfWidth + 0.04, halfWidth - 0.04, teeth))
                Kit.Beam(part,
                [
                    new(lip.Z - way * 0.1, lip.Y + 0.06, lip.Y - 0.018, 0.055),
                    new(lip.Z + ahead.Z * 0.12, lip.Y + 0.05, lip.Y - 0.018, 0.05),
                    new(lip.Z + ahead.Z * 0.27, lip.Y + 0.012, lip.Y - 0.008, 0.03),
                ], Material.Mechanical, x);
        if (!Fine) return;
        foreach (int q in new[] { 2, outline.Length - 3 }) // strips that take the wear
            Kit.Beam(part, [.. new[] { q - 1, q, q + 1 }.Select(i => new BeamStation(Side.Mix(outline[i], middle, -0.045), outline[i], halfWidth + 0.012))], Material.Mechanical);
    }

    /// <summary>A flat ring round an axle, `halfWidth` to each side of its centre.</summary>
    protected void Hoop(string part, Vec3 centre, double outer, double inner, double halfWidth, Material material, int segments)
    {
        double w = halfWidth;
        var faces = Kit.Car.Mesh.Lathe(centre, [(w, inner), (w, outer), (-w, outer), (-w, inner), (w, inner)], segments, _ => material, 40);
        faces.ForEach(f => f.Flip());
        Kit.Claim(faces, part);
    }

    /// <summary>Rim, spokes and hub, for flywheels and the wheels of a steamroller.</summary>
    protected void Spoked(string part, Vec3 at, double outer, double inner, double halfWidth, int spokes, Material rim, Material middle, int segments, double hub)
    {
        Hoop(part, at, outer, inner, halfWidth, rim, Kit.Car.ByDetail(10, 16, segments));
        Kit.Tube(part, [at with { X = at.X - halfWidth * 1.15 }, at with { X = at.X + halfWidth * 1.15 }], hub, middle, 10);
        int n = Near ? spokes : 5;
        for (int i = 0; i < n; i++)
        {
            double a = (double)i / n * Math.PI * 2, c = Math.Cos(a), s = Math.Sin(a);
            Kit.Box(part, new(at.X, at.Y + c * (inner + hub * 0.6) * 0.5, at.Z + s * (inner + hub * 0.6) * 0.5), halfWidth * 0.5, inner - hub * 0.6 + 0.02, 0.07, middle,
                frame: new(Vec3.Right, new(0, c, s), new(0, -s, c)));
        }
    }

    /// <summary>The same steering wheel for every machine.</summary>
    /// <param name="tilt">Radians off flat.</param>
    protected void SteeringWheel(string part, Vec3 at, double radius, double tilt) => SteeringWheel(Kit, part, at, radius, tilt);

    public static void SteeringWheel(BodyKit kit, string part, Vec3 at, double radius, double tilt)
    {
        int n = kit.Fine ? 12 : 7;
        Vec3 Rim(double a) => new(at.X + Math.Cos(a) * radius, at.Y + Math.Sin(a) * radius * Math.Sin(tilt), at.Z - Math.Sin(a) * radius * Math.Cos(tilt));
        kit.Tube(part, [.. Enumerable.Range(0, n + 1).Select(i => Rim((double)i / n * Math.PI * 2))], 0.014, Material.Trim, 5);
        foreach (double a in new[] { 0.5, 2.6, 4.7 }) kit.Tube(part, [at, Rim(a)], 0.01, Material.Trim, 4);
    }

    /// <summary>A lamp on a part of the machine that isn't the body.</summary>
    protected void Lamp(string name, string root, Vec3 at, double radius, int way, Material material = Material.LightHead, Material ring = Material.Trim) =>
        RoundLamp.Draw(root == Body ? Kit : Kit.Onto(root), name, at, radius, way, material, ring);

    /// <summary>Red to the left, green to the right.</summary>
    protected void NavLight(int side, Vec3 at, string part)
    {
        Vec3 Out(double x) => at with { X = at.X + side * x };
        Kit.Tube(Kit.AddNode(new($"Light_Nav_{CarBuild.Letter(side)}", part, at) { Light = "nav" }), [Out(-0.03), Out(0.03), Out(0.05)], [0.035, 0.03, 0.012], side > 0 ? Material.LightTail : Material.LightGreen, 8);
    }

    protected void Chair(string name, double x, double y, double z)
    {
        string seat = Kit.AddNode(new(name, Body, new(x, y, z)) { Part = "seat" });
        Kit.Box(seat, new(x, y + 0.12, z), 0.32, 0.24, 0.34, Material.Plastic);
        Kit.Box(seat, new(x, y + 0.29, z), 0.44, 0.11, 0.46, Material.Seat, 0.04);
        Kit.Box(seat, new(x, y + 0.62, z - 0.23), 0.42, 0.6, 0.09, Material.Seat, 0.04);
    }

    /// <summary>A lid on a dark hole, hinged at its back edge.</summary>
    protected void Hatch(string name, string parent, Vec3 at, double radius)
    {
        var (x, y, z) = (at.X, at.Y, at.Z);
        Kit.Tube(parent, [new(x, y - 0.02, z), new(x, y + 0.03, z)], radius * 1.12, Material.Paint, 12);
        Kit.Tube(parent, [new(x, y + 0.02, z), new(x, y + 0.034, z)], radius * 0.96, Material.Underbody, 12);
        string lid = Kit.AddNode(new(name, parent, new(x, y + 0.04, z - radius)) { Part = "hatch", Hinge = new(Vec3.Right, -1.75) });
        Kit.Tube(lid, [new(x, y + 0.036, z), new(x, y + 0.075, z)], [radius * 1.02, radius * 0.94], Material.Paint, 12);
        if (Fine) Kit.Box(lid, new(x, y + 0.09, z + radius * 0.4), 0.12, 0.02, 0.025, Material.Trim);
    }

    /// <summary>A plain bright block for a tail lamp.</summary>
    protected void TailBlock(char letter, string parent, Vec3 pivot, Vec3 centre) =>
        Kit.Box(Kit.AddNode(new($"Taillight_{letter}", parent, pivot) { Light = "tail" }), centre, 0.16, 0.08, 0.05, Material.LightTail);
}
