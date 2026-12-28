namespace BadMotors.Core;

/// <summary>
/// Turns a painted <see cref="PaintingSheet"/> into a picture that fits the texture of the car. Rust and dirt go over it.
/// </summary>
public static class OwnPicture
{
    /// <summary>Width and height of the finished picture in pixels.</summary>
    public const int Size = 2048;

    /// <param name="WasOpaque">The file came without transparency, so the empty parts were guessed from their colour.</param>
    public readonly record struct Result(byte[] Png, bool WasOpaque);

    /// <param name="file">A PNG, in the shape of the sheet for this very design.</param>
    public static Result Read(byte[] file, CarDesign design)
    {
        var picture = Png.Read(file);
        var blueprint = Blueprint.Of(design);
        double shape = picture.Width / (double)picture.Height, expected = blueprint.Width / (double)blueprint.Height;
        if (Math.Abs(shape / expected - 1) > 0.01)
            throw new FormatException($"This picture is {picture.Width} × {picture.Height}, but the template for this vehicle is {blueprint.Width} × {blueprint.Height}. If its shape has changed since, save a new template.");
        var empty = EmptyColour(picture);
        TakeOutLines(picture, empty);
        var result = new Image(Size, Size);
        bool any = false;
        for (int view = 0; view < blueprint.Views.Length; view++)
            any |= Lay(picture, blueprint.Views[view], picture.Width / (double)blueprint.Width, picture.Height / (double)blueprint.Height, Blueprint.OnTexture[view], result);
        if (!any) throw new FormatException("There is no paint on this picture yet.");
        return new(result.ToTransparentPng(), empty is not null);
    }

    private static bool IsClose(byte[] pixels, int at, (byte R, byte G, byte B) c) => Math.Abs(pixels[at] - c.R) < 5 && Math.Abs(pixels[at + 1] - c.G) < 5 && Math.Abs(pixels[at + 2] - c.B) < 5;
    private static bool IsOurs(byte[] pixels, int at) => IsClose(pixels, at, PaintingSheet.Line) || IsClose(pixels, at, PaintingSheet.Fill);

    /// <summary>
    /// Programs without transparency fill the empty parts with one colour. The corner is always empty, so it tells which.
    /// Unless there's no other colour: then somebody poured one over everything, and meant it.
    /// </summary>
    private static (byte R, byte G, byte B)? EmptyColour(Image picture)
    {
        byte[] p = picture.Pixels;
        for (int i = 3; i < p.Length; i += 4)
            if (p[i] < 250) return null;
        var corner = (p[0], p[1], p[2]);
        for (int i = 0; i < p.Length; i += 4)
            if (!IsClose(p, i, corner) && !IsOurs(p, i)) return corner;
        return null;
    }

    /// <summary>Takes out the lines of the sheet, if they were left in, and closes the gaps with the paint beside them.</summary>
    private static void TakeOutLines(Image picture, (byte, byte, byte)? empty)
    {
        byte[] p = picture.Pixels;
        int w = picture.Width, count = w * picture.Height;
        var gone = new bool[count];
        var gap = new List<int>();
        for (int i = 0; i < count; i++)
        {
            int o = i * 4;
            if (p[o + 3] == 0) continue;
            if (IsOurs(p, o))
            {
                gone[i] = true;
                gap.Add(i);
                p[o + 3] = 0;
            }
            else if (empty is { } colour && IsClose(p, o, colour)) p[o + 3] = 0;
        }
        for (int pass = 0; pass < 4 && gap.Count > 0; pass++)
        {
            var filled = new List<(int At, byte[] Colour)>();
            var left = new List<int>();
            foreach (int i in gap)
            {
                var mix = new MixedColour();
                int beside = 0, x = i % w;
                foreach (int j in (ReadOnlySpan<int>)[x > 0 ? i - 1 : -1, x < w - 1 ? i + 1 : -1, i - w, i + w])
                {
                    if (j < 0 || j >= count || gone[j]) continue;
                    mix.Add(p, j * 4);
                    beside++;
                }
                if (beside == 0) { left.Add(i); continue; }
                var colour = new byte[4];
                mix.Store(colour, 0, beside);
                filled.Add((i, colour));
            }
            foreach (var (at, colour) in filled)
            {
                gone[at] = false;
                colour.CopyTo(p, at * 4);
            }
            gap = left;
        }
    }

    /// <summary>Copies one view to its place on the texture. Every texel takes the average of what it covers. True if there was any paint.</summary>
    private static bool Lay(Image picture, Box from, double scaleX, double scaleY, (double X, double Y, double Width, double Height) place, Image result)
    {
        var (left, top, width, height) = (place.X * Size, place.Y * Size, place.Width * Size, place.Height * Size);
        double stepX = from.Width / width * scaleX, stepY = from.Height / height * scaleY;
        bool any = false;
        for (int y = (int)Math.Floor(top); y < top + height; y++)
            for (int x = (int)Math.Floor(left); x < left + width; x++)
            {
                double x0 = from.X * scaleX + (x - left) * stepX, y0 = from.Y * scaleY + (y - top) * stepY;
                int xa = (int)Math.Max(0, Maths.Round(x0)), xb = (int)Math.Min(picture.Width, Math.Max(xa + 1, Maths.Round(x0 + stepX)));
                int ya = (int)Math.Max(0, Maths.Round(y0)), yb = (int)Math.Min(picture.Height, Math.Max(ya + 1, Maths.Round(y0 + stepY)));
                var mix = new MixedColour();
                for (int j = ya; j < yb; j++)
                    for (int i = xa; i < xb; i++) mix.Add(picture.Pixels, (j * picture.Width + i) * 4);
                any |= mix.Store(result.Pixels, (y * Size + x) * 4, (xb - xa) * (yb - ya), round: true);
            }
        return any;
    }
}
