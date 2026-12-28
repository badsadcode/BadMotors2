namespace BadMotors.Core;

/// <summary>The paint of one material as pictures. `Rgb` is the colour; `Surface` holds lacquer in red, roughness in green and metal in blue. Three bytes per texel, top row first.</summary>
public sealed record PaintTexture(int Width, int Height, byte[] Rgb, byte[] Surface);

/// <summary>
/// Paints a car: signs and stripes, your own picture, and what the years have done to it. A clean car without markings needs no texture, only its colours.
/// </summary>
public sealed class CarPaint
{
    /// <summary>Textures of the painted materials, for those that this car has.</summary>
    public IReadOnlyDictionary<Material, PaintTexture> Textures { get; }

    private readonly Car _car;
    private readonly PaintMap _map;
    private readonly List<Marking> _markings;
    private readonly Weather _weather;
    private readonly Image? _picture;
    private readonly Dictionary<int, (double R, double G, double B)> _oddPanels = [];
    /// <summary>For every part whether it belongs to a trailer behind the car. The car's signs aren't for those.</summary>
    private readonly bool[] _towed;
    /// <summary>Size of a texel in metres.</summary>
    private readonly double _texel;

    private CarPaint(Car car, PaintMap map, List<Marking> markings, Image? picture)
    {
        (_car, _map, _markings, _picture, _weather) = (car, map, markings, picture, new(car));
        _towed = [.. car.Parts.Select(p => Shapes.IsTow(car, p))];
        var sheet = PaintSheet.Of(car.Design);
        _texel = Math.Max(sheet.Length / map.Width, sheet.Height / (0.29 * map.Height));
        for (int i = 0; i < car.Parts.Count; i++)
            foreach (var (part, colour) in car.OddPanels)
                if (car.Parts[i].Node.Name == part) _oddPanels[i] = Rgb(colour);
        Textures = PaintMap.Painted.Index().Where(m => map.Layers[m.Index] is not null).ToDictionary(m => m.Item, m => PaintLayerOf(m.Item, map.Layers[m.Index]!));
    }

    /// <summary>The paint of a car, or null if there's nothing to see but its colours.</summary>
    /// <param name="scale">Below 1 for a quick look with fewer texels.</param>
    public static CarPaint? Of(Car car, double scale = 1)
    {
        var d = car.Design;
        bool aged = d.Condition < 100 || d.Dirt > 0, hasPicture = PictureGallery.Has(car.Recipe.Art);
        if (!aged && !hasPicture && Livery.SchemeOf(car) == "plain") return null;
        double size = scale / (1 << (car.Recipe.Lod ?? 0));
        var picture = hasPicture ? PictureGallery.Get(car.Recipe.Art!, OwnPicture.Size * size) : null; // your own picture deserves sharper paint
        var map = new PaintMap(car, (int)Maths.Round((picture is not null || Math.Max(d.Length, car.Data is null ? PaintSheet.Of(d).Length - 0.3 : 0) > 8.5 ? 2048 : 1024) * size), (int)Maths.Round((picture is not null ? OwnPicture.Size : 1024) * size));
        var markings = Livery.Of(car, new(car, map));
        return markings.Count == 0 && !aged && picture is null ? null : new(car, map, markings, picture);
    }

    /// <summary>#rrggbb as three numbers from 0 to 255.</summary>
    private static (double R, double G, double B) Rgb(string colour)
    {
        int all = Convert.ToInt32(colour[1..], 16);
        return (all >> 16, all >> 8 & 255, all & 255);
    }

    private PaintTexture PaintLayerOf(Material material, PaintLayer layer)
    {
        int count = _map.Width * _map.Height;
        var texture = new PaintTexture(_map.Width, _map.Height, new byte[count * 3], new byte[count * 3]);
        var look = _car.CleanLookOf(material);
        var (r, g, b) = Rgb(look.Colour);
        var usual = new Coat(r, g, b, look.Rough, look.Metal, look.ClearCoat is null ? 0 : 1);
        float[]? edges = _weather.ShowsWear ? _map.EdgeDistances(layer, _texel) : null;
        var done = new bool[count];
        for (int i = 0; i < count; i++)
        {
            var coat = usual;
            if (!layer.IsEmpty(i))
            {
                PaintTexel(ref coat, layer, i, edges?[i] ?? 1);
                done[i] = true;
            }
            Store(texture, i, coat);
        }
        Bleed(texture, done);
        return texture;
    }

    private void PaintTexel(ref Coat coat, PaintLayer layer, int i, double edge)
    {
        double x = layer.Points[i * 3], y = layer.Points[i * 3 + 1], z = layer.Points[i * 3 + 2];
        var area = _map.AreaOf(i);
        if (_oddPanels.TryGetValue(layer.Part[i], out var odd)) (coat.R, coat.G, coat.B) = odd;
        if (layer.Depth[i] > _map.Nearest[i] - 0.09 && !_towed[layer.Part[i]]) AddMarkings(ref coat, area, x, y, z); // not on what lies behind something else
        if (_picture is not null && area != PaintMap.Area.Hidden) AddPicture(ref coat, i);
        if (_weather.Shows) _weather.Apply(ref coat, area, x, y, z, edge);
    }

    private void AddMarkings(ref Coat coat, PaintMap.Area area, double x, double y, double z)
    {
        var (chart, a, b) = area switch
        {
            PaintMap.Area.Left or PaintMap.Area.Right => (Chart.Side, z, y),
            PaintMap.Area.Top => (Chart.Top, z, x),
            PaintMap.Area.Front => (Chart.Front, x, y),
            PaintMap.Area.Rear => (Chart.Rear, x, y),
            _ => (Chart.None, x, y),
        };
        foreach (var m in _markings)
        {
            if (m.Chart != chart || !(a > m.Box.A0 - 0.02 && a < m.Box.A1 + 0.02 && b > m.Box.B0 - 0.02 && b < m.Box.B1 + 0.02)) continue;
            double share = Maths.Clamp(0.5 - m.At(a, b, area == PaintMap.Area.Left ? 1 : -1) / _texel, 0, 1); // half of it on the edge itself
            if (share <= 0) continue;
            bool bright = coat.R * 0.3 + coat.G * 0.59 + coat.B * 0.11 > 125;
            var (r, g, blue) = m.Ink != "auto" ? Rgb(m.Ink) : bright ? (24, 26, 29) : (234, 231, 220);
            coat.Mix(r, g, blue, share);
            coat.Metal *= 1 - share * 0.6;
        }
    }

    private void AddPicture(ref Coat coat, int i)
    {
        int size = _picture!.Width;
        int o = ((int)Math.Floor((i / _map.Width + 0.5) / _map.Height * size) * size + (int)Math.Floor((i % _map.Width + 0.5) / _map.Width * size)) * 4;
        double share = _picture.Pixels[o + 3] / 255.0;
        if (share == 0) return;
        coat.Mix(_picture.Pixels[o], _picture.Pixels[o + 1], _picture.Pixels[o + 2], share);
        coat.Metal *= 1 - share * 0.6;
    }

    private static void Store(PaintTexture texture, int texel, in Coat coat)
    {
        static byte Byte(double x) => (byte)Maths.Clamp(x, 0, 255);
        int o = texel * 3;
        (texture.Rgb[o], texture.Rgb[o + 1], texture.Rgb[o + 2]) = (Byte(coat.R), Byte(coat.G), Byte(coat.B));
        (texture.Surface[o], texture.Surface[o + 1], texture.Surface[o + 2]) = (Byte(coat.Lacquer * 255), Byte(coat.Rough * 255), Byte(coat.Metal * 255));
    }

    /// <summary>Lets the paint run four texels past its edges. Seen from far away, a texture is mixed from its neighbours, and those shouldn't be something else.</summary>
    private static void Bleed(PaintTexture texture, bool[] done)
    {
        int w = texture.Width;
        for (int pass = 0; pass < 4; pass++)
        {
            var add = new List<(int To, int From)>();
            for (int y = 1; y < texture.Height - 1; y++)
                for (int x = 1; x < w - 1; x++)
                {
                    int i = y * w + x;
                    if (done[i]) continue;
                    int from = done[i - 1] ? i - 1 : done[i + 1] ? i + 1 : done[i - w] ? i - w : done[i + w] ? i + w : -1;
                    if (from >= 0) add.Add((i, from));
                }
            foreach (var (to, from) in add)
            {
                done[to] = true;
                foreach (byte[] picture in new[] { texture.Rgb, texture.Surface }) Array.Copy(picture, from * 3, picture, to * 3, 3);
            }
        }
    }
}
