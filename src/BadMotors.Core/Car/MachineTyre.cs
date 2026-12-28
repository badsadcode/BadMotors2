namespace BadMotors.Core;

/// <summary>A pneumatic tyre on a dished rim in the machine's own colour.</summary>
/// <param name="Rim">Radius of the rim, as a share of the tyre's.</param>
/// <param name="Lugs">How many ribs it digs in with, on each side.</param>
/// <param name="Plain">No bolts and fewer corners, for vehicles with many wheels.</param>
internal sealed record MachineTyre(double Radius, double Width, double Rim = 0.56, int Lugs = 0, bool Plain = false)
{
    public string Fit(BodyKit kit, string name, string parent, Vec3 hub, int axle = 0, double steer = 0, double[]? cycle = null)
    {
        var car = kit.Car;
        int side = Math.Sign(hub.X), segments = car.ByDetail(Plain ? 8 : 10, 14, Plain ? 18 : 22);
        bool near = car.Detail.Parts > 0, fine = kit.Fine;
        double w = Width / 2, r = Radius * Rim, outer = Lugs > 0 && fine ? Radius * 0.955 : Radius;
        string part = kit.AddNode(new(name, parent, hub) { Part = "wheel", Wheel = new(Maths.Fixed(Radius, 3), Maths.Fixed(Width, 3), side, axle, steer), Cycle = cycle });

        void Turn((double X, double Radius)[] profile, Material material, double smooth, bool flip)
        {
            var faces = car.Mesh.Lathe(hub, [.. profile.Select(p => (p.X * side, p.Radius))], segments, _ => material, smooth);
            if (flip) faces.ForEach(f => f.Flip());
            kit.Claim(faces, part);
        }
        Turn(near ? [(w * 0.86, r), (w, outer * 0.82), (w * 0.84, outer), (-w * 0.84, outer), (-w, outer * 0.82), (-w * 0.86, r)] : [(w, r), (w * 0.9, Radius), (-w * 0.9, Radius), (-w, r)], Material.Rubber, 40, side > 0);
        Turn(near ? [(w * 0.86, r), (w * 0.8, r * 0.92), (w * 0.45, r * 0.8), (w * 0.45, r * 0.42), (w * 0.7, r * 0.36), (w * 0.72, 0)] : [(w, r), (w * 0.7, 0)], Material.Frame, 32, side < 0);
        kit.Tube(part, [hub with { X = hub.X - side * w * 0.84 }, hub with { X = hub.X - side * w * 0.8 }], r * 1.02, Material.Underbody, segments);
        if (!fine) return part;

        for (int i = 0; i < (Plain ? 0 : 8); i++) // bolts
        {
            double a = i / 8.0 * Math.PI * 2;
            kit.Box(part, hub + new Vec3(side * w * 0.48, Math.Cos(a) * r * 0.62, Math.Sin(a) * r * 0.62), 0.03, r * 0.09, r * 0.09, Material.Mechanical);
        }
        for (int i = 0; i < Lugs * 2; i++)
        {
            int half = i % 2 != 0 ? 1 : -1;
            double a = (i + 0.5) / (Lugs * 2) * Math.PI * 2, c = Math.Cos(0.42), s = Math.Sin(0.42) * half;
            Vec3 up = new(0, -Math.Cos(a), Math.Sin(a)), along = new(0, Math.Sin(a), Math.Cos(a));
            var frame = new Frame(new(c, along.Y * s, along.Z * s), up, new(s, -along.Y * c, -along.Z * c));
            kit.Box(part, new(hub.X + half * w * 0.48, hub.Y + up.Y * Radius * 0.965, hub.Z + up.Z * Radius * 0.965), w * 0.96, Radius * 0.07, Radius * 0.12, Material.Rubber, frame: frame);
        }
        return part;
    }
}
