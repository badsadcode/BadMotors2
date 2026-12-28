namespace BadMotors.Core;

/// <summary>A rectangle in pixels, from the top left corner.</summary>
internal readonly record struct Box(int X, int Y, int Width, int Height);

/// <summary>How the five views of a car lie on the picture that people paint on. All views have the same scale.</summary>
internal sealed record Blueprint(double Scale, int Width, int Height, Box[] Views)
{
    /// <summary>The views in the order of <see cref="PaintMap.Area"/>.</summary>
    public static readonly PaintMap.Area[] Areas = [PaintMap.Area.Left, PaintMap.Area.Right, PaintMap.Area.Top, PaintMap.Area.Front, PaintMap.Area.Rear];

    /// <summary>Where each view lies on the texture, as shares of it from the top left corner. The same places as in <see cref="Template.Uv"/>.</summary>
    public static readonly (double X, double Y, double Width, double Height)[] OnTexture =
        [(0, 0.69, 1, 0.29), (0, 0.38, 1, 0.29), (0, 0.01, 0.72, 0.34), (0.74, 0.01, 0.25, 0.16), (0.74, 0.19, 0.25, 0.16)];

    /// <summary>The flanks stand above each other with the top below them, and nose and tail on their right.</summary>
    public static Blueprint Of(CarDesign design)
    {
        var (l, w, h) = PaintSheet.Of(design);
        double gap = 0.04 * l + 0.05 * w, wide = l + w + gap * 3, high = h * 2 + w + gap * 4, scale = Math.Min((double)OwnPicture.Size / l, Math.Min(4096 / wide, 4096 / high));
        int Pixels(double metres) => (int)Maths.Round(metres * scale);
        Box At(double x, double y, double width, double height) => new(Pixels(x), Pixels(y), Pixels(width), Pixels(height));
        return new(scale, Pixels(wide), Pixels(high), [At(gap, gap, l, h), At(gap, gap * 2 + h, l, h), At(gap, gap * 3 + h * 2, l, w), At(gap * 2 + l, gap, w, h), At(gap * 2 + l, gap * 2 + h, w, h)]);
    }

    /// <summary>The view a place on the texture belongs to, or -1.</summary>
    public static int ViewAt(double u, double v)
    {
        const double slack = 1e-4;
        return Array.FindIndex(OnTexture, r => u >= r.X - slack && u <= r.X + r.Width + slack && v >= r.Y - slack && v <= r.Y + r.Height + slack);
    }
}
