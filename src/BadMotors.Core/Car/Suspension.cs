namespace BadMotors.Core;

/// <summary>Where a wheel stands: `X` is the distance of its middle from the middle of the car.</summary>
internal readonly record struct WheelPlace(double X, double Y, double Z, double Radius, double Width);

/// <summary>
/// Wheels that no longer fit under the car, and what holds them. A lift raises everything but the wheels; the finished car is moved up by it in <see cref="Packer"/>,
/// so here the wheels go down instead.
/// </summary>
internal static class Suspension
{
    private static bool IsChanged(CarDesign d) => !d.IsTruck && (d.Lift != 0 || d.Oversize != 1);

    /// <summary>Moves a wheel out from under the body if it has to.</summary>
    public static WheelPlace Place(CarBuild car, WheelPlace own)
    {
        var (d, skin, x) = (car.Design, car.Skin, car.Columns);
        if (!IsChanged(d)) return own;
        double radius = d.WheelRadius * d.Oversize, width = d.TyreWidth * Math.Pow(d.Oversize, 1.15), y = radius - d.Lift, arch = d.WheelRadius + d.ArchGap;
        var near = skin.Band[x.NoseEnd..(x.TailEnd + 1)].Where(c => Math.Abs(c[1].Z - own.Z) < radius + 0.1);
        double reach = Math.Sqrt(Math.Max(0, radius * radius - Math.Pow(d.Clearance + d.Sill - y, 2)));
        bool fits = y + radius < d.WheelRadius + arch - 0.01 && (y + radius < d.Clearance || reach < arch - 0.02); // still under its arch?
        double inner = fits
            ? Math.Max(own.X - own.Width / 2 - (width - own.Width), skin.FloorHalfWidth + 0.02)
            : near.SelectMany(c => c.Where(p => p.Y < y + radius + 0.05).Select(p => p.X)).Append(0.4).Max() + 0.02;
        return new(inner + width / 2, y, own.Z, radius, width);
    }

    /// <summary>A live axle with links and coils, so a lifted car stands on something.</summary>
    public static void Axles(CarBuild car, IEnumerable<(char Axle, WheelPlace Wheel)> wheels)
    {
        var (d, skin) = (car.Design, car.Skin);
        if (!IsChanged(d)) return;
        int segments = car.Detail.Parts > 1 ? 7 : 4;
        foreach (var (axle, wheel) in wheels)
        {
            var (x, y, z, _, width) = wheel;
            string part = car.AddNode(new($"Axle_{axle}", "Body", new(0, y, z)) { Part = "axle" });
            double end = x - width / 2, inner = Math.Min(skin.FloorHalfWidth - 0.06, end - 0.12), top = skin.FloorY + 0.02;
            car.Tube(part, [new(-end, y, z), new(end, y, z)], 0.05, Material.Mechanical, segments);
            if (car.Detail.Parts == 0) continue;
            car.Box(part, new(d.Oversize > 1 ? 0.12 : 0, y, z), 0.26, 0.27, 0.3, Material.Mechanical, chamfer: 0.08);
            if (top - y < 0.12) continue;
            int way = axle == 'F' ? -1 : 1;
            foreach (int side in CarBuild.BothSides)
            {
                car.Tube(part, [new(side * inner, y - 0.04, z), new(side * inner * 0.72, top, z + way * 0.62)], 0.026, Material.Mechanical, segments);
                if (car.Detail.Parts < 2) continue;
                const int rings = 14;
                car.Tube(part, [.. Enumerable.Range(0, rings + 1).Select(i => new Vec3(side * inner * 0.86, Maths.Lerp(y + 0.05, top, (double)i / rings), z))],
                    [.. Enumerable.Range(0, rings + 1).Select(i => i % 2 == 1 ? 0.062 : 0.04)], Material.Scrap, 8); // coil
                car.Tube(part, [new(side * inner * 1.02, y, z - way * 0.1), new(side * inner * 0.86, top, z - way * 0.2)], 0.022, Material.Chrome, 5); // damper
            }
        }
    }
}
