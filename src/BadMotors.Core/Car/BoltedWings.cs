namespace BadMotors.Core;

/// <summary>Flat wings bolted on over wheels that stand outside the body, as on off-roaders.</summary>
internal static class BoltedWings
{
    public static void Fit(CarBuild car)
    {
        var (d, places, x) = (car.Design, car.Skin.Places, car.Columns);
        double r = d.WheelRadius, g = d.ArchGap, top = r * 2 + g + 0.03;
        (double, double)[] front = [(r + g + 0.13, r * 1.25), (r * 0.95, top - 0.04), (r * 0.62, top), (-r * 0.55, top), (-r * 0.95, top - 0.07), (-r - g - 0.11, r * 0.95)];
        (double, double)[] rear = [(r + g + 0.09, r * 1.0), (r * 0.95, top - 0.07), (r * 0.55, top), (-r * 0.6, top), (-r * 0.98, top - 0.07), (-r - g - 0.06, r * 1.05)];
        foreach (int side in CarBuild.BothSides) Wing(car, 'F', side, places.FrontAxle, x.FrontArch, front);
        if (d.IsTruck) return;
        foreach (int side in CarBuild.BothSides) Wing(car, 'R', side, places.RearAxle, x.RearArch, rear);
    }

    private static void Wing(CarBuild car, char axle, int side, double hubZ, int arch, (double Z, double Y)[] run)
    {
        const double thick = 0.028;
        var (d, skin, x, mesh) = (car.Design, car.Skin, car.Columns, car.Mesh);
        double face = skin.Band[arch + car.Detail.Arch / 2][0].X, outer = face - d.WheelInset + 0.02;
        double Beside(double z)
        {
            double least = double.PositiveInfinity;
            foreach (var c in skin.Band[x.NoseEnd..(x.TailEnd + 1)]) if (Math.Abs(c[2].Z - z) < 0.35) least = Math.Min(least, c[2].X);
            return Math.Min(least, face) - 0.05;
        }
        (double Z, double Y)[] line = [.. run.Select(p => (hubZ + p.Z, p.Y))];
        int[][] rings = [.. line.Select((p, i) =>
        {
            var (a, b) = (line[Math.Max(0, i - 1)], line[Math.Min(line.Length - 1, i + 1)]);
            double length = Maths.Hypot(b.Z - a.Z, b.Y - a.Y), way = b.Z < a.Z ? -1 : 1;
            double nz = -(b.Y - a.Y) / length * way, ny = (b.Z - a.Z) / length * way, from = Beside(p.Z);
            return new Vec3[]
            {
                new(from, p.Y, p.Z), new(outer - 0.02, p.Y, p.Z), new(outer, p.Y - ny * 0.02, p.Z - nz * 0.02),
                new(outer, p.Y - ny * (thick + 0.035), p.Z - nz * (thick + 0.035)), new(outer - 0.02, p.Y - ny * thick, p.Z - nz * thick), new(from, p.Y - ny * thick, p.Z - nz * thick),
            }.Select(q => mesh.Loose(q.OnSide(side))).ToArray();
        })];

        List<Face> above = [], below = [];
        var hub = new Vec3(face * side * 0.8, d.WheelRadius, hubZ);
        for (int i = 0; i + 1 < rings.Length; i++)
            for (int k = 0; k < 5; k++)
            {
                bool painted = k < 3;
                if (mesh.Add([rings[i][k], rings[i][k + 1], rings[i + 1][k + 1], rings[i + 1][k]], painted ? Material.Paint : Material.Underbody, new(Side: side)) is not { } f) continue;
                var middle = f.Corners.Aggregate(Vec3.Zero, (sum, v) => sum + mesh.Points[v] * (1.0 / f.Corners.Length));
                var outwards = k is 1 or 2 ? new Vec3(side, 0.3, 0) : middle - hub;
                if (Vec3.Dot(mesh.AreaNormal(f), k == 4 ? -outwards : outwards) * (k == 3 ? -1 : 1) < 0) f.Flip();
                (painted ? above : below).Add(f);
            }
        if (car.AddFacing([.. rings[0]], Material.Paint, Vec3.Ahead) is { } first) above.Add(first);
        if (car.AddFacing([.. rings[^1]], Material.Paint, -Vec3.Ahead) is { } last) above.Add(last);
        mesh.Shade(above, 38);
        mesh.Shade(below, 38);
        CarBuild.Claim([.. above, .. below], car.AddNode(new($"Fender_{axle}{CarBuild.Letter(side)}", "Body", Vec3.Zero) { Part = "fender" }));
    }
}
