namespace BadMotors.Core;

/// <summary>The size of the flat paint template in metres. It's a little larger than the car, so that nothing touches the edge.</summary>
internal readonly record struct PaintSheet(double Length, double Width, double Height)
{
    /// <summary>What lies in the middle of the template, as Z, and what lies at its foot. A trailer moves the middle back.</summary>
    public double Middle { get; init; }
    public double Low { get; init; }

    public static PaintSheet Of(CarDesign d) => d.Sheet ?? Around(d.Length, d.Width, d.Height);

    private static PaintSheet Around(double length, double width, double height) => new(length + 0.3, width + 0.3, height + 0.1);

    /// <summary>Makes the template cover everything that's painted, wherever it sticks out of the vehicle.</summary>
    public static void Fit(Workshop car)
    {
        Vec3[] painted = [.. car.Mesh.Faces.Where(f => f.Material is Material.Paint or Material.Paint2).SelectMany(f => f.Corners).Select(v => car.Mesh.Points[v])];
        double front = painted.Max(p => p.Z), back = painted.Min(p => p.Z), low = Math.Min(0, painted.Min(p => p.Y));
        car.Design.Sheet = Around(front - back, 2 * Math.Max(Math.Abs(painted.Min(p => p.X)), Math.Abs(painted.Max(p => p.X))), painted.Max(p => p.Y) - low) with { Middle = (back + front) / 2, Low = low };
    }
}
