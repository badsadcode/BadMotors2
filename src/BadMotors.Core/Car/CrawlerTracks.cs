namespace BadMotors.Core;

/// <summary>
/// Two crawler tracks and what's between them. Sprockets, idlers and rollers turn; the chain is one part on each side.
/// </summary>
/// <param name="Radius">Radius of the track where it goes round its wheels.</param>
/// <param name="Wheelbase">Distance between the idler in front and the sprocket behind.</param>
/// <param name="Half">Half the width of the machine.</param>
/// <param name="Shoe">Width of a track.</param>
/// <param name="Clear">Height of the belly.</param>
/// <param name="RoadWheels">The number of big wheels on each side of a tank. 0 for a machine: that has a frame with little rollers.</param>
internal sealed record CrawlerTracks(double Radius, double Wheelbase, double Half, double Shoe, double Clear, int RoadWheels = 0)
{
    private const string Body = "Body";
    /// <summary>Thickness of the chain.</summary>
    private const double Thick = 0.045;

    /// <summary>Radius of the inside of the chain, distance of a track from the middle, and length of the chain.</summary>
    private double Inner => Radius - Thick;
    private double Across => Half - Shoe / 2;
    private double Length => 2 * Wheelbase + 2 * Math.PI * Inner;
    /// <summary>Distance between the middles of the tracks.</summary>
    public double Gauge => Maths.Fixed(Across * 2, 3);

    /// <summary>The line of the chain, starting below the front wheel: a point of it, and the way out from there.</summary>
    private (Side Point, Side Out) Along(double s)
    {
        double r = Inner, arc = Math.PI * r, wb = Wheelbase;
        s = (s % Length + Length) % Length;
        if (s < wb) return (new(wb / 2 - s, Thick), new(0, -1));
        s -= wb;
        if (s < arc)
        {
            double a = s / r;
            return (new(-wb / 2 - Math.Sin(a) * r, Radius - Math.Cos(a) * r), new(-Math.Sin(a), -Math.Cos(a)));
        }
        s -= arc;
        if (s < wb) return (new(-wb / 2 + s, Radius + r), new(0, 1));
        double b = (s - wb) / r;
        return (new(wb / 2 + Math.Sin(b) * r, Radius + Math.Cos(b) * r), new(Math.Sin(b), Math.Cos(b)));
    }

    public CrawlerTracks Fit(BodyKit kit)
    {
        foreach (int side in CarBuild.BothSides)
            for (int i = 0; i < RoadWheels; i++) RoadWheel(kit, side, i);
        foreach (int side in CarBuild.BothSides)
        {
            Chain(kit, side);
            if (RoadWheels > 0) kit.Box(Body, new(side * (Across / 2 + 0.1), Maths.Lerp(Clear, 2 * Radius, 0.5), 0), Across, 0.2, Wheelbase * 0.8, Material.Underbody);
            EndWheel(kit, "Idler", side, Wheelbase / 2, Material.Mechanical, false);
            EndWheel(kit, "Sprocket", side, -Wheelbase / 2, Material.Mechanical, true);
            if (RoadWheels == 0) SideFrame(kit, side);
        }
        double middle = Math.Max(0.5, Across - Shoe * 0.4);
        kit.Box(Body, new(0, Maths.Lerp(Clear, 2 * Radius, 0.5), 0), middle * 1.3, 2 * Radius - Clear, Wheelbase * 0.42, Material.Paint2, 0.1);
        return this;
    }

    private void RoadWheel(BodyKit kit, int side, int i)
    {
        double x = side * Across, z = Maths.Lerp(Wheelbase / 2 - Radius * 0.3, -Wheelbase / 2 + Radius * 0.3, (double)i / (RoadWheels - 1));
        double r = Math.Min(Radius - Thick - 0.05, (Wheelbase - Radius * 0.6) / (RoadWheels - 1) / 2 - 0.02), y = Thick + 0.06 + r;
        string part = kit.AddNode(new($"Roller_{CarBuild.Letter(side)}{i + 1}", Body, new(x, y, z)) { Part = "roller", Spin = Vec3.Right });
        kit.Tube(part, [new(x - Shoe * 0.36, y, z), new(x + Shoe * 0.36, y, z)], r, Material.Rubber, 16);
        if (kit.Detail == 0) return;
        kit.Tube(part, [new(x + side * Shoe * 0.35, y, z), new(x + side * Shoe * 0.38, y, z)], r * 0.8, Material.Frame, 14);
        kit.Tube(part, [new(x + side * Shoe * 0.37, y, z), new(x + side * Shoe * 0.42, y, z)], r * 0.3, Material.Mechanical, 8);
    }

    private void Chain(BodyKit kit, int side)
    {
        double x = side * Across, wb = Wheelbase;
        bool near = kit.Detail > 0, fine = kit.Fine;
        int links = near ? (int)Maths.Round(Length / 0.2) : 0;
        string part = kit.AddNode(new($"Track_{CarBuild.Letter(side)}", Body, new(x, Radius, 0))
        {
            Part = "track", Track = new(Maths.Fixed(Length, 3), links, Maths.Fixed(Radius, 3), Maths.Fixed(Shoe, 3)),
        });
        for (int i = 0; i < links; i++)
        {
            var (p, o) = Along((double)i / links * Length);
            double a = Length / links * 0.48;
            Side At(double s, double h) => new(p.Z + o.Y * s + o.Z * h, p.Y - o.Z * s + o.Y * h);
            double top = fine ? 0.004 : Thick;
            kit.Plate(part, [At(-a, -0.025), At(a, -0.025), At(a, top), At(-a, top)], x - Shoe / 2, x + Shoe / 2, Material.Mechanical);
            if (fine) kit.Plate(part, [At(-a, 0.002), At(-a * 0.45, 0.002), At(-a * 0.62, Thick), At(-a * 0.85, Thick)], x - Shoe / 2 + 0.01, x + Shoe / 2 - 0.01, Material.Trim); // the bar that digs in
        }

        // The chain under the shoes, or the whole track from afar: two hoops along the same line.
        int n = near ? 7 : 4;
        (Side Point, Side Out)[] line =
        [
            Along(wb * 0.5),
            .. Enumerable.Range(0, n + 1).Select(i => Along(wb + Math.PI * Inner * i / n)),
            .. Enumerable.Range(0, n + 1).Select(i => Along(2 * wb + Math.PI * Inner * (1 + (double)i / n))),
        ];
        double w = near ? Shoe * 0.2 : Shoe / 2, outer = near ? -0.022 : Thick, inner = near ? -0.1 : -0.07;
        var material = near ? Material.Trim : Material.Mechanical;
        var faces = new List<Face>();
        for (int i = 0; i < line.Length; i++)
        {
            var (a, b) = (line[i], line[(i + 1) % line.Length]);
            Vec3 At((Side Point, Side Out) q, double h, int s) => new(x + s * w, q.Point.Y + q.Out.Y * h, q.Point.Z + q.Out.Z * h);
            void Put(Vec3 outwards, params Vec3[] corners) { if (kit.Car.AddFacing(corners, material, outwards) is { } f) faces.Add(f); }
            var away = new Vec3(0, a.Out.Y + b.Out.Y, a.Out.Z + b.Out.Z);
            Put(away, At(a, outer, -1), At(b, outer, -1), At(b, outer, 1), At(a, outer, 1));
            Put(-away, At(a, inner, -1), At(b, inner, -1), At(b, inner, 1), At(a, inner, 1));
            foreach (int s in CarBuild.BothSides) Put(new(s, 0, 0), At(a, outer, s), At(b, outer, s), At(b, inner, s), At(a, inner, s));
        }
        kit.Claim(faces, part);
    }

    private void EndWheel(BodyKit kit, string name, int side, double z, Material material, bool drives)
    {
        double x = side * Across, r = Inner - 0.1;
        string part = kit.AddNode(new($"{name}_{CarBuild.Letter(side)}", Body, new(x, Radius, z)) { Part = "roller", Spin = Vec3.Right });
        kit.Tube(part, [new(x - Shoe * 0.13, Radius, z), new(x + Shoe * 0.13, Radius, z)], r, material, drives ? 12 : 16);
        if (kit.Detail > 0) kit.Tube(part, [new(x - Shoe * 0.3, Radius, z), new(x + Shoe * 0.3, Radius, z)], r * (drives ? 0.62 : 0.4), drives ? Material.Paint2 : Material.Mechanical, 12);
        if (!kit.Fine || !drives) return;
        for (int i = 0; i < 6; i++)
        {
            double a = i / 6.0 * Math.PI * 2;
            kit.Box(part, new(x + side * Shoe * 0.31, Radius + Math.Cos(a) * r * 0.45, z + Math.Sin(a) * r * 0.45), 0.03, 0.04, 0.04, Material.Mechanical);
        }
    }

    /// <summary>The beam between the wheels of a machine, with rollers below and above, and two arms to the body.</summary>
    private void SideFrame(BodyKit kit, int side)
    {
        double x = side * Across, wb = Wheelbase, r = Radius, low = Math.Max(0.2, r * 0.55), back = -wb / 2 + r * 0.95, front = wb / 2 - r * 0.75;
        // Not paint: a sign would land on it.
        kit.Beam(Body, [new(back, r + 0.1, low, Shoe * 0.26), new(0, r + 0.2, low, Shoe * 0.26), new(front, r + 0.1, low, Shoe * 0.26)], Material.Trim, x);
        if (kit.Detail > 0)
        {
            foreach (double z in BodyKit.Spread(back + 0.02, front + 0.1, (int)Math.Max(4, Maths.Round((front - back) / 0.36))))
                kit.Tube(Body, [new(x - Shoe * 0.22, 0.17, z), new(x + Shoe * 0.22, 0.17, z)], 0.075, Material.Mechanical, 8);
            foreach (double z in new[] { -wb * 0.17, wb * 0.2 })
                kit.Tube(Body, [new(x - Shoe * 0.16, 2 * Inner - 0.1, z), new(x + Shoe * 0.16, 2 * Inner - 0.1, z)], 0.06, Material.Mechanical, 8);
        }
        foreach (int s in CarBuild.BothSides) kit.Beam(Body, [new(s * 0.35, 2 * r + 0.02, Clear + 0.1, 0.01), new(s * 0.36, 2 * r + 0.02, Clear + 0.1, 0.01)], Material.Paint2);
        foreach (int s in CarBuild.BothSides) kit.Box(Body, new(side * (Across / 2 + 0.1), Maths.Lerp(Clear, 2 * r, 0.5), s * wb * 0.17), Across, 0.26, 0.42, Material.Paint2);
    }
}
