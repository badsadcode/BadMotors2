namespace BadMotors.Core;

/// <summary>The size of the flat paint template in metres. It's a little larger than the car, so that nothing touches the edge.</summary>
internal readonly record struct PaintSheet(double Length, double Width, double Height)
{
    public static PaintSheet Of(CarDesign d) => new(d.Length + 0.3, d.Width + 0.3, d.Height + 0.1);
}
