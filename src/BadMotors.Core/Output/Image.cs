using System.Numerics;

namespace BadMotors.Core;

/// <summary>RGBA8, top row first.</summary>
public sealed class Image(int width, int height)
{
    public int Width { get; } = width;
    public int Height { get; } = height;
    public byte[] Pixels { get; } = new byte[width * height * 4];

    public void Set(int x, int y, Vector3 color)
    {
        int i = (y * Width + x) * 4;
        for (int c = 0; c < 3; c++) Pixels[i + c] = (byte)Math.Clamp(color[c] * 255 + 0.5f, 0, 255);
        Pixels[i + 3] = 255;
    }

    /// <summary>Copies rows of another picture that is just as wide.</summary>
    public void Paste(Image from, int y) => from.Pixels.CopyTo(Pixels, y * Width * 4);

    /// <summary>Another picture of any size, put at a corner. What doesn't fit is cut off.</summary>
    public void Paste(Image from, int x, int y)
    {
        for (int row = 0; row < from.Height && row + y < Height; row++)
            Array.Copy(from.Pixels, row * from.Width * 4, Pixels, ((row + y) * Width + x) * 4, Math.Min(from.Width, Width - x) * 4);
    }

    /// <summary>A file without transparency.</summary>
    public byte[] ToPng()
    {
        var rgb = new byte[Width * Height * 3];
        for (int i = 0; i < Width * Height; i++) Array.Copy(Pixels, i * 4, rgb, i * 3, 3);
        return Png.Write(Width, Height, rgb, 3);
    }

    /// <summary>A file that keeps the transparency.</summary>
    public byte[] ToTransparentPng() => Png.Write(Width, Height, Pixels, 4);
}
