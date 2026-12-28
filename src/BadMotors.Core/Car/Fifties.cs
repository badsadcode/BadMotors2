namespace BadMotors.Core;

/// <summary>
/// What the 1950s bolted on: tail fins with rocket lamps, a chrome spear down the flank, covers over the back wheels, bullets on the bumper.
/// All of it is measured from the finished skin, so it follows the sliders and goes on any car.
/// </summary>
internal static class Fifties
{
    /// <summary>A value along the car: straight lines between (z, value) pairs that run towards the tail. Beyond the end the last one holds.</summary>
    private static Func<double, double> Along(IEnumerable<(double Z, double Value)> pairs)
    {
        var q = pairs.ToArray();
        return z =>
        {
            int i = 1;
            while (i < q.Length - 1 && q[i].Z > z) i++;
            return Maths.Lerp(q[i - 1].Value, q[i].Value, Maths.Clamp((z - q[i - 1].Z) / Math.Min(-1e-4, q[i].Z - q[i - 1].Z), 0, 1));
        };
    }

    /// <summary>Fins grow out of the shoulder behind the cabin and end in a slanted blade with lamps in it.</summary>
    public static void Fins(CarBuild car)
    {
        var (d, skin, x) = (car.Design, car.Skin, car.Columns);
        bool fine = car.Detail.Parts > 1;
        Vec3[][] columns = skin.Band[x.RearPillar..(x.TailEnd + 1)];
        int n = car.ByDetail(3, 6, 10);
        var side = Along(columns.Select(c => (c[5].Z, c[5].X)));
        var edge = Along(columns.Select(c => (c[6].Z, c[6].Y)));
        double start = columns[0][6].Z + 0.05, length = start - (skin.Places.Tail + 0.015), low = skin.BandAt(x.TailEnd, 3).Point.Y;

        // The fin at a share of its length: foot, height, and how far its top leans back.
        (double X, double Y, double Z, double Height, double Back) At(double t)
        {
            double z = start - length * t;
            return (side(z) + 0.004, edge(z), z, d.Fin * (0.04 + 0.96 * Math.Pow(t, 1.35)), Math.Pow(t, 3) * d.Fin * 0.42);
        }

        foreach (int m in CarBuild.BothSides)
        {
            var rings = new List<Vec3[]>();
            var top = new List<Station>();
            for (int i = 0; i <= n; i++)
            {
                double t = (double)i / n;
                var q = At(t);
                double w = Maths.Lerp(0.03, 0.062, t), foot = q.Y - 0.035 - Math.Pow(t, 8) * Math.Max(0, q.Y - 0.035 - low - 0.02) * 0.55, lean = q.Height * 0.16;
                Vec3 P(double dx, double y, double back = 0) => new((q.X + dx) * m, y, q.Z - q.Back * back);
                rings.Add([P(0, foot), P(0.004 + lean * 0.3, q.Y + q.Height * 0.4, 0.4), P(lean, q.Y + q.Height, 1), P(lean - 0.018, q.Y + q.Height + 0.002, 1), P(lean * 0.3 - w * 0.62, q.Y + q.Height * 0.36, 0.36), P(-w, foot)]);
                top.Add(new(P(lean - 0.009, q.Y + q.Height, 1), Vec3.Up));
            }
            CarBuild.Claim(Vintage.Loft(car, rings, _ => Material.Paint, 40), "Body");
            if (car.Detail.Parts == 0) continue;
            car.Sweep("Body", top, [(0, -0.013), (0.012, -0.005), (0.012, 0.005), (0, 0.013)], d.TrimMaterial, 40);

            // rockets, one above the other
            var end = At(1);
            string part = car.AddNode(new($"Taillight_{CarBuild.Letter(m)}", "Body", Vec3.Zero) { Light = "tail" });
            int segments = fine ? 10 : 6;
            foreach (var (u, r) in d.Fin > 0.16 ? new[] { (0.3, 0.036), (0.62, 0.03) } : [(0.34, 0.03)])
            {
                Vec3 C(double o) => new((end.X - 0.012 + end.Height * 0.16 * u) * m, end.Y + end.Height * u - 0.01, end.Z - end.Back * u - o);
                car.Tube(part, [C(-0.04), C(0.022)], [r * 1.22, r * 1.12], d.TrimMaterial, segments);
                car.Tube(part, [C(0.018), C(0.06), C(0.1)], [r, r * 0.72, r * 0.12], Material.LightTail, segments);
            }
        }
    }

    /// <summary>Straight back from the lamp; with a second colour below it there's a drop at the back door.</summary>
    public static void Spear(CarBuild car)
    {
        if (car.Detail.Parts == 0) return;
        var (d, skin, x) = (car.Design, car.Skin, car.Columns);
        void Strip(double from, double to, double row, int side, string part)
        {
            if (to - from < 0.2) return;
            int n = Math.Max(2, (int)Math.Ceiling((to - from) / (car.Detail.Parts > 1 ? 1 : 2)));
            Station[] path = [.. Enumerable.Range(0, n + 1).Select(i =>
            {
                var q = skin.BandAt(Maths.Lerp(from, to, (double)i / n), row, side);
                return new Station(q.Point, (q.Normal with { Y = 0 }).Unit());
            })];
            car.Sweep(part, path, SpearProfile, d.TrimMaterial, 30);
        }

        bool two = d.Duo == "flash";
        foreach (int side in CarBuild.BothSides)
        {
            var doors = car.Doors.Where(q => q.Side == side).ToArray();
            foreach (double row in two ? new[] { 4.0, 2 } : [3.55])
            {
                double from = row == 2 ? x.MiddlePillar - 1 : x.NoseEnd + 0.15, to = x.TailEnd - 0.05, at = from;
                foreach (var door in doors)
                {
                    double hinge = Math.Max(door.From, x.FrontDoor);
                    Strip(at, hinge - 0.03, row, side, "Body");
                    Strip(Math.Max(from, hinge + 0.03), door.To - 0.03, row, side, door.Part);
                    at = Math.Max(from, door.To + 0.03);
                }
                Strip(at, to, row, side, "Body");
            }
            if (!two) continue;
            Station[] drop = [.. new[] { 2.0, 3, 4 }.Select(row =>
            {
                var q = skin.BandAt(x.MiddlePillar - 1, row, side);
                return new Station(q.Point, new Vec3(q.Normal.X, 0, 0).Unit());
            })];
            car.Sweep(doors[0].Part, drop, [(-0.004, -0.021), (0.015, -0.009), (0.015, 0.009), (-0.004, 0.021)], d.TrimMaterial, 30);
        }
    }

    private static readonly (double, double)[] SpearProfile = [(-0.004, -0.021), (0.015, -0.021 * 0.45), (0.015, 0.021 * 0.45), (-0.004, 0.021)];

    /// <summary>A panel that hides the upper half of the back wheel.</summary>
    public static void Skirts(CarBuild car)
    {
        var (d, x) = (car.Design, car.Columns);
        double cut = Math.Max(d.Clearance + 0.07, d.WheelRadius * 0.72);
        var columns = car.Skin.Band[x.RearArch..x.TailEnd].Where(c => c[0].Y > cut + 0.01).ToArray();
        bool round = d.Round != 0;
        foreach (int side in CarBuild.BothSides)
        {
            Vec3[][] rings = [.. columns.Select(c =>
            {
                var (sx, y, z) = c[0];
                double outer = round ? c[1].X + 0.002 : Math.Min(sx + 0.012, c[1].X), inner = outer - 0.02;
                return new[] { new Vec3(outer * side, y + 0.012, z), new((outer - (round ? -0.03 : 0.004)) * side, cut, z), new(inner * side, cut, z), new(inner * side, y + 0.012, z) };
            })];
            if (rings.Length > 2) CarBuild.Claim(Vintage.Loft(car, rings, _ => Material.Paint, 40), car.AddNode(new($"Skirt_{CarBuild.Letter(side)}", "Body", Vec3.Zero) { Part = "skirt" }));
        }
    }

    /// <summary>Two chrome cones on the front bumper.</summary>
    public static void Bullets(CarBuild car, string part)
    {
        if (car.Detail.Parts == 0) return;
        foreach (int side in CarBuild.BothSides)
        {
            var q = car.Skin.BandAt(2.2, 1.95, side);
            Vec3 At(double o) => q.Point + new Vec3(0, 0.01, o);
            car.Tube(part, [At(-0.03), At(0.055), At(0.105), At(0.135)], [0.072, 0.066, 0.04, 0.006], Material.Chrome, car.Detail.Parts > 1 ? 12 : 6);
        }
    }
}
