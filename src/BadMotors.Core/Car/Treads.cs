namespace BadMotors.Core;

/// <summary>Rubber that stands up from a tyre.</summary>
internal static class Treads
{
    private static Vec3 At(Vec3 hub, double x, double angle, double radius) => hub + new Vec3(x, Math.Cos(angle) * radius, Math.Sin(angle) * radius);

    /// <summary>Tractor bars: two rows of slanted lugs that meet in the middle, like an open V.</summary>
    public static void Lugs(CarBuild car, string part, Vec3 hub, double radius, double width)
    {
        const double skew = 0.26, half = 0.105;
        int count = car.Detail.Parts > 1 ? 13 : 8;
        double w = width / 2, foot = radius - radius * 0.085 - 0.006;
        Vec3[] Section(double x, double angle, double wide, double top, double low) =>
            [At(hub, x, angle - wide, low), At(hub, x, angle + wide, low), At(hub, x, angle + wide * 0.72, top), At(hub, x, angle - wide * 0.72, top)];
        foreach (int row in CarBuild.BothSides)
            for (int i = 0; i < count; i++)
            {
                double angle = (i + (row > 0 ? 0 : 0.5)) / count * Math.PI * 2;
                Vec3[] inner = Section(-row * w * 0.1, angle, half, radius, foot), outer = Section(row * w * 1.035, angle + skew, half * 1.15, radius - 0.012, radius * 0.8);
                CarBuild.Claim(car.Mesh.Solid([inner, outer, .. Mesh.Walls(inner, outer).Skip(1)], Material.Rubber), part); // its foot is never seen
            }
    }

    /// <summary>Mud tyres: thick blocks from the middle out over the shoulder, left and right in turn.</summary>
    public static void Blocks(CarBuild car, string part, Vec3 hub, double radius, double width)
    {
        int count = car.Detail.Parts > 1 ? car.Design.Field ? 8 : 12 : 6;
        double w = width / 2, foot = radius * 0.915, half = Math.PI / count * 0.56;
        foreach (int row in CarBuild.BothSides)
            for (int i = 0; i < count; i++)
            {
                double angle = (i + (row > 0 ? 0 : 0.5)) / count * Math.PI * 2;
                Vec3[] Section(double x, double share, double top, double ahead) =>
                [
                    At(hub, x, angle + ahead - half * share, foot), At(hub, x, angle + ahead + half * share, foot),
                    At(hub, x, angle + ahead + half * share * 0.84, top), At(hub, x, angle + ahead - half * share * 0.84, top),
                ];
                Vec3[] a = Section(-row * w * 0.14, 0.8, radius, 0), b = Section(row * w * 0.84, 1.05, radius - 0.004, 0.05);
                Vec3[] shoulder = [.. new[] { -1, 1 }.Select(q => At(hub, row * w * 1.035, angle + 0.06 + q * half * 0.95, radius * 0.8))];
                CarBuild.Claim(car.Mesh.Solid(
                [
                    a, [a[2], a[3], b[3], b[2]], [a[0], a[3], b[3], b[0]], [a[1], a[2], b[2], b[1]],
                    [b[2], b[3], shoulder[0], shoulder[1]], [b[0], b[3], shoulder[0]], [b[1], b[2], shoulder[1]],
                ], Material.Rubber), part);
            }
    }
}
