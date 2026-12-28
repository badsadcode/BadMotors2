using System.Buffers.Binary;
using System.IO.Compression;

namespace BadMotors.Core;

/// <summary>Writes PNG files, and reads those of any paint program. The same pixels always give the same bytes.</summary>
public static class Png
{
    private static readonly byte[] Signature = [0x89, (byte)'P', (byte)'N', (byte)'G', 13, 10, 26, 10];
    private static readonly uint[] CrcTable = [.. Enumerable.Range(0, 256).Select(n => { uint c = (uint)n; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1; return c; })];

    /// <summary>Checksum of some bytes, as PNG uses it.</summary>
    public static uint Crc(ReadOnlySpan<byte> bytes)
    {
        uint crc = uint.MaxValue;
        foreach (byte b in bytes) crc = CrcTable[(crc ^ b) & 255] ^ (crc >> 8);
        return ~crc;
    }

    // ---------------------------------------------------------------- writing

    /// <param name="pixels">Top row first, 3 or 4 bytes for each pixel.</param>
    public static byte[] Write(int width, int height, ReadOnlySpan<byte> pixels, int channels)
    {
        using var file = new MemoryStream();
        file.Write(Signature);
        var head = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(head, width);
        BinaryPrimitives.WriteInt32BigEndian(head.AsSpan(4), height);
        (head[8], head[9]) = (8, (byte)(channels == 4 ? 6 : 2));
        WriteChunk(file, "IHDR"u8, head);

        using var packed = new MemoryStream();
        using (var zip = new ZLibStream(packed, CompressionLevel.Optimal, true)) zip.Write(Filtered(height, pixels, width * channels, channels));
        WriteChunk(file, "IDAT"u8, packed.ToArray());
        WriteChunk(file, "IEND"u8, []);
        return file.ToArray();
    }

    /// <summary>Stores each row as it is, or as the difference to the pixel on its left or above it: whichever leaves the smallest numbers.</summary>
    private static byte[] Filtered(int height, ReadOnlySpan<byte> pixels, int stride, int channels)
    {
        var rows = new byte[height * (stride + 1)];
        var attempts = new[] { new byte[stride], new byte[stride], new byte[stride] };
        for (int y = 0; y < height; y++)
        {
            var row = pixels.Slice(y * stride, stride);
            var above = y > 0 ? pixels.Slice((y - 1) * stride, stride) : new byte[stride];
            int best = 0;
            long least = long.MaxValue;
            for (int filter = 0; filter < 3; filter++)
            {
                long sum = 0;
                byte[] attempt = attempts[filter];
                for (int x = 0; x < stride; x++)
                {
                    byte value = (byte)(row[x] - (filter == 0 ? 0 : filter == 2 ? above[x] : x >= channels ? row[x - channels] : 0));
                    attempt[x] = value;
                    sum += value < 128 ? value : 256 - value;
                }
                if (sum < least) (least, best) = (sum, filter);
            }
            rows[y * (stride + 1)] = (byte)best;
            attempts[best].CopyTo(rows, y * (stride + 1) + 1);
        }
        return rows;
    }

    private static void WriteChunk(Stream file, ReadOnlySpan<byte> type, byte[] data)
    {
        var chunk = new byte[data.Length + 12];
        BinaryPrimitives.WriteInt32BigEndian(chunk, data.Length);
        type.CopyTo(chunk.AsSpan(4));
        data.CopyTo(chunk, 8);
        BinaryPrimitives.WriteUInt32BigEndian(chunk.AsSpan(data.Length + 8), Crc(chunk.AsSpan(4, data.Length + 4)));
        file.Write(chunk);
    }

    // ---------------------------------------------------------------- reading

    /// <summary>What the header says. `Colour` is 0 grey, 2 RGB, 3 a palette, 4 grey with transparency, 6 RGB with transparency.</summary>
    private readonly record struct Header(int Width, int Height, int Bits, int Colour)
    {
        public int Channels => Colour switch { 0 or 3 => 1, 4 => 2, 2 => 3, 6 => 4, _ => 0 };
        public int Stride => (int)(((long)Width * Channels * Bits + 7) / 8);
        public int PixelBytes => Math.Max(1, Channels * Bits / 8);
    }

    public static Image Read(byte[] file)
    {
        if (file.Length < 45 || !file.AsSpan(0, 8).SequenceEqual(Signature)) throw new FormatException("That is not a PNG picture.");
        var head = new Header(BinaryPrimitives.ReadInt32BigEndian(file.AsSpan(16)), BinaryPrimitives.ReadInt32BigEndian(file.AsSpan(20)), file[24], file[25]);
        if (head.Width <= 0 || head.Height <= 0 || head.Channels == 0 || head.Bits is not (1 or 2 or 4 or 8 or 16)) throw Damaged();
        if (file[28] != 0) throw new FormatException("This PNG is interlaced. Save it without interlacing, please.");
        if ((long)head.Width * head.Height > 70_000_000) throw new FormatException($"This picture is too large: {head.Width} × {head.Height}.");

        using var packed = new MemoryStream();
        byte[] palette = [], clear = [];
        for (long at = 8; at + 12 <= file.Length;)
        {
            uint length = BinaryPrimitives.ReadUInt32BigEndian(file.AsSpan((int)at));
            if (at + 12 + length > file.Length) throw Damaged();
            var type = file.AsSpan((int)at + 4, 4);
            var data = file.AsSpan((int)at + 8, (int)length);
            if (type.SequenceEqual("IDAT"u8)) packed.Write(data);
            else if (type.SequenceEqual("PLTE"u8)) palette = data.ToArray();
            else if (type.SequenceEqual("tRNS"u8)) clear = data.ToArray();
            else if (type.SequenceEqual("IEND"u8)) break;
            at += 12 + length;
        }
        packed.Position = 0;
        var rows = new byte[(long)(head.Stride + 1) * head.Height];
        try
        {
            using var zip = new ZLibStream(packed, CompressionMode.Decompress);
            zip.ReadExactly(rows);
        }
        catch (Exception e) when (e is InvalidDataException or EndOfStreamException) { throw Damaged(); }

        var image = new Image(head.Width, head.Height);
        var above = new byte[head.Stride];
        for (int y = 0; y < head.Height; y++)
        {
            var row = rows.AsSpan(y * (head.Stride + 1) + 1, head.Stride);
            Unfilter(rows[y * (head.Stride + 1)], row, above, head.PixelBytes);
            Unpack(head, row, palette, clear, image.Pixels.AsSpan(y * head.Width * 4));
            row.CopyTo(above);
        }
        return image;
    }

    private static FormatException Damaged() => new("This PNG is damaged.");

    private static void Unfilter(byte filter, Span<byte> row, byte[] above, int pixel)
    {
        if (filter > 4) throw Damaged();
        for (int x = 0; filter != 0 && x < row.Length; x++)
        {
            int left = x >= pixel ? row[x - pixel] : 0, up = above[x], corner = x >= pixel ? above[x - pixel] : 0;
            row[x] += (byte)(filter switch { 1 => left, 2 => up, 3 => (left + up) / 2, _ => Closest(left, up, corner) });
        }
    }

    /// <summary>The neighbour that is closest to left + up - corner.</summary>
    private static int Closest(int left, int up, int corner)
    {
        int guess = left + up - corner, a = Math.Abs(guess - left), b = Math.Abs(guess - up), c = Math.Abs(guess - corner);
        return a <= b && a <= c ? left : b <= c ? up : corner;
    }

    private static void Unpack(Header head, ReadOnlySpan<byte> row, byte[] palette, byte[] clear, Span<byte> pixels)
    {
        for (int x = 0; x < head.Width; x++)
        {
            var pixel = pixels.Slice(x * 4, 4);
            int first = Sample(head, row, x * head.Channels);
            if (head.Colour == 3)
            {
                if (first * 3 + 2 >= palette.Length) throw Damaged();
                palette.AsSpan(first * 3, 3).CopyTo(pixel);
                pixel[3] = first < clear.Length ? clear[first] : (byte)255;
                continue;
            }
            bool grey = head.Channels < 3;
            int second = grey ? first : Sample(head, row, x * head.Channels + 1), third = grey ? first : Sample(head, row, x * head.Channels + 2);
            (pixel[0], pixel[1], pixel[2]) = (EightBits(first, head.Bits), EightBits(second, head.Bits), EightBits(third, head.Bits));
            pixel[3] = head.Colour >= 4 ? EightBits(Sample(head, row, x * head.Channels + head.Channels - 1), head.Bits) : IsClear(first, second, third) ? (byte)0 : (byte)255;
        }

        // One colour of a picture without transparency may stand for "nothing".
        bool IsClear(int r, int g, int b) => clear.Length >= (head.Colour == 0 ? 2 : 6) && r == Short(0) && (head.Colour == 0 || (g == Short(2) && b == Short(4)));
        int Short(int at) => clear[at] << 8 | clear[at + 1];
    }

    private static int Sample(Header head, ReadOnlySpan<byte> row, int i) => head.Bits switch
    {
        8 => row[i],
        16 => row[i * 2] << 8 | row[i * 2 + 1],
        _ => row[i * head.Bits / 8] >> (8 - head.Bits - i * head.Bits % 8) & ((1 << head.Bits) - 1),
    };

    private static byte EightBits(int sample, int bits) => (byte)(bits == 16 ? sample >> 8 : bits == 8 ? sample : sample * 255 / ((1 << bits) - 1));
}
