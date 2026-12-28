namespace BadMotors.Core;

/// <summary>A propeller.</summary>
internal sealed record Airscrew(double Radius, int Blades, double Hub, double Length, double BladeWidth)
{
    public Material Spinner { get; init; } = Material.Paint2;
    /// <summary>Colour of the ends of its blades, if they have one.</summary>
    public Material? Tips { get; init; }
    /// <summary>Radians it turns in a beat, and the angle of its first blade.</summary>
    public double Run { get; init; } = 14;
    public double Start { get; init; }
    /// <summary>Fewer sections, for a vehicle with several of them.</summary>
    public bool Lean { get; init; }

    /// <summary>Draws it with its spinner.</summary>
    public void Draw(BodyKit kit, string name, Vec3 at, string parent = "Body")
    {
        var (r, wide) = (Radius, BladeWidth);
        string part = kit.AddNode(new(name, parent, at) { Part = "propeller", Spin = Vec3.Ahead, Run = Run });
        Vec3 Ahead(double z) => at with { Z = at.Z + z };
        kit.Tube(part, [Ahead(-0.09), Ahead(-0.02), Ahead(Length * 0.3), Ahead(Length * 0.65), Ahead(Length * 0.9)], [Hub, Hub, Hub * 0.85, Hub * 0.5, Hub * 0.06], Spinner, Lean ? 12 : 16);
        for (int i = 0; i < Blades; i++)
        {
            double angle = Start + (double)i / Blades * Math.PI * 2;
            Vec3 along = new(Math.Sin(angle), Math.Cos(angle), 0), across = new(Math.Cos(angle), -Math.Sin(angle), 0);
            // A blade is twisted: steep at the hub and nearly flat at the end.
            WingSection Blade(double q, double chord, double twist, double thick)
            {
                var c = across * (-Math.Cos(twist) * chord) + new Vec3(0, 0, -Math.Sin(twist) * chord);
                return new(at + along * (q * r) + c * -0.5, c, across * -Math.Sin(twist) + new Vec3(0, 0, Math.Cos(twist)), thick);
            }
            var blade = new List<WingSection> { Blade(Hub / r * 0.6, wide * 0.6, 1.1, 0.3), Blade(0.35, wide, 0.72, 0.13) };
            if (!Lean) blade.Add(Blade(0.7, wide, 0.42, 0.1));
            if (!Lean || kit.Detail > 0) blade.Add(Blade(0.94, wide * 0.75, 0.3, 0.08));
            blade.Add(Blade(1, wide * 0.35, 0.28, 0.06));
            Aerofoil.Draw(kit, part, blade, (0, 1), Material.Trim, crease: 50);
            if (Tips is { } tips && kit.Fine) Aerofoil.Draw(kit, part, [Blade(0.9, wide * 0.86, 0.32, 0.12), Blade(0.95, wide * 0.76, 0.3, 0.11)], (0, 1), tips, crease: 50);
        }
    }
}
