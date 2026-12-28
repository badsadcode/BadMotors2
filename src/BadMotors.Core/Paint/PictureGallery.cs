using System.Collections.Concurrent;

namespace BadMotors.Core;

/// <summary>
/// The pictures at hand that people painted for their cars. A recipe only carries the name of its picture; the picture itself is a file in the folder `art` beside the recipe.
/// </summary>
public static class PictureGallery
{
    private static readonly ConcurrentDictionary<string, byte[]> Files = new();
    /// <summary>The last few pictures unpacked, each followed by halves of itself, because unpacking takes longer than painting.</summary>
    private static readonly List<(string Id, List<Image> Sizes)> Unpacked = [];

    /// <summary>Names are made from the content: 16 hexadecimal digits.</summary>
    public static bool IsId(string id) => id.Length == 16 && id.All(char.IsAsciiHexDigitLower);

    public static bool Has(string? id) => id is not null && Files.ContainsKey(id);

    /// <summary>Takes a picture in, laid out as the paint template of the car wants it, and returns its name.</summary>
    public static string Add(byte[] png)
    {
        uint hash = 0x811c9dc5;
        foreach (byte b in png) hash = unchecked((hash ^ b) * 0x01000193);
        string id = $"{Png.Crc(png):x8}{hash:x8}";
        Files[id] = png;
        return id;
    }

    /// <summary>The picture with this name at about this size, or null if it isn't here.</summary>
    internal static Image? Get(string id, double size)
    {
        if (!Files.TryGetValue(id, out var file)) return null;
        lock (Unpacked)
        {
            int at = Unpacked.FindIndex(p => p.Id == id);
            var entry = at >= 0 ? Unpacked[at] : (id, [Png.Read(file)]);
            if (at >= 0) Unpacked.RemoveAt(at);
            Unpacked.Insert(0, entry);
            if (Unpacked.Count > 2) Unpacked.RemoveAt(2);
            var sizes = entry.Sizes;
            if (sizes[0].Width != sizes[0].Height) return null;
            while (sizes[^1].Width / 2 >= size && sizes[^1].Width > 1) sizes.Add(Half(sizes[^1]));
            return sizes.FindLast(s => s.Width >= size) ?? sizes[0];
        }
    }

    private static string FileOf(string recipeFile, string id) => Path.Combine(Path.GetDirectoryName(Path.GetFullPath(recipeFile))!, "art", id + ".png");

    /// <summary>Puts the picture of a recipe beside the recipe's file.</summary>
    public static void SaveBeside(string recipeFile, CarRecipe recipe)
    {
        if (recipe.Art is not { } id || !Files.TryGetValue(id, out var png)) return;
        string file = FileOf(recipeFile, id);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        if (!File.Exists(file)) File.WriteAllBytes(file, png);
    }

    /// <summary>Fetches the picture of a recipe from beside its file. False if the recipe has one and it isn't there.</summary>
    public static bool LoadBeside(string recipeFile, CarRecipe recipe)
    {
        if (recipe.Art is not { } id || Files.ContainsKey(id)) return true;
        if (!IsId(id) || !File.Exists(FileOf(recipeFile, id))) return false; // an id is part of a path, so it's checked first
        Files[id] = File.ReadAllBytes(FileOf(recipeFile, id));
        return true;
    }

    private static Image Half(Image from)
    {
        var half = new Image(from.Width / 2, from.Height / 2);
        for (int y = 0; y < half.Height; y++)
            for (int x = 0; x < half.Width; x++)
            {
                var sum = new MixedColour();
                foreach (var (i, j) in ((int, int)[])[(0, 0), (1, 0), (0, 1), (1, 1)]) sum.Add(from.Pixels, ((y * 2 + j) * from.Width + x * 2 + i) * 4);
                sum.Store(half.Pixels, (y * half.Width + x) * 4, 4);
            }
        return half;
    }
}

/// <summary>The average of some pixels. What you can't see doesn't count for the colour.</summary>
internal struct MixedColour
{
    private double _r, _g, _b, _alpha;

    public void Add(ReadOnlySpan<byte> pixels, int at)
    {
        double alpha = pixels[at + 3];
        _r += pixels[at] * alpha;
        _g += pixels[at + 1] * alpha;
        _b += pixels[at + 2] * alpha;
        _alpha += alpha;
    }

    /// <param name="count">How many pixels were added.</param>
    public readonly bool Store(Span<byte> pixels, int at, int count, bool round = false)
    {
        if (_alpha == 0) return false;
        double alpha = _alpha / count;
        (pixels[at], pixels[at + 1], pixels[at + 2], pixels[at + 3]) = ((byte)(_r / _alpha), (byte)(_g / _alpha), (byte)(_b / _alpha), (byte)(round ? Maths.Round(alpha) : alpha));
        return true;
    }
}
