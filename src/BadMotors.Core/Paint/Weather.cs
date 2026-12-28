namespace BadMotors.Core;

/// <summary>What one texel looks like: a colour from 0 to 255, and how rough, how metallic and how much lacquered it is, from 0 to 1.</summary>
internal record struct Coat(double R, double G, double B, double Rough, double Metal, double Lacquer)
{
    /// <summary>Goes a step towards another colour.</summary>
    public void Mix(double r, double g, double b, double share)
    {
        R += (r - R) * share;
        G += (g - G) * share;
        B += (b - B) * share;
    }
}

/// <summary>
/// Fading, peeling, rust and dirt, worked out for one point of the car at a time. Rust starts where it does on real cars: over the wheels, along the sills and at the edges of panels.
/// </summary>
internal sealed class Weather
{
    private readonly CarDesign _design;
    /// <summary>Wear and dirt from 0 to 1. The first few percent of wear show in nothing but the parts.</summary>
    private readonly double _wear, _dirt;
    private readonly (double Z, double Y, double Radius, int Side)[] _wheels;

    public Weather(Car car)
    {
        _design = car.Design;
        _wear = Math.Max(0, 1 - _design.Condition / 100 - 0.08) / 0.92;
        _dirt = _design.Dirt / 100;
        bool lifted = _design.Lift != 0;
        _wheels = [.. car.Parts.Select(p => p.Node).Where(n => n.Wheel is not null).Select(n =>
            (n.Pivot.Z, lifted ? _design.WheelRadius : n.Pivot.Y, lifted ? _design.WheelRadius : n.Wheel!.Radius, Math.Sign(n.Pivot.X)))];
    }

    public bool Shows => _wear > 0 || _dirt > 0;
    public bool ShowsWear => _wear > 0;

    /// <param name="edge">Metres to the nearest edge of a panel.</param>
    public void Apply(ref Coat coat, PaintMap.Area area, double x, double y, double z, double edge)
    {
        bool hidden = area == PaintMap.Area.Hidden, top = area == PaintMap.Area.Top; // hidden faces share a thin strip: an even tone there, no spots
        double large = 0.5, medium = 0.5, small = 0.5, fine = 0.5;
        if (!hidden)
            (large, medium, small, fine) = (Noise.At(x * 2.3 + 7, y * 2.3, z * 2.3), Noise.At(x * 7 + 3, y * 7, z * 7), Noise.At(x * 23, y * 23 + 5, z * 23), Noise.At(x * 70, y * 70, z * 70));
        double noise = large * 0.4 + medium * 0.33 + small * 0.2 + fine * 0.07;
        double arch = NearArch(area, y, z), low = hidden ? 0 : Share(1 - (y - _design.Clearance - 0.02) / 0.3);

        if (_wear > 0)
        {
            Fade(ref coat, top, large);
            Peel(ref coat, top, noise);
            if (hidden) Rust(ref coat, _wear * 0.4, 0, small, fine);
            else
            {
                double run = Noise.At(x * 16, y * 1.7, z * 16); // long marks, the way water runs down
                double heat = noise + Math.Max(Math.Max(arch * 0.3, low * 0.24), Share(1 - edge / 0.045) * 0.22) + (run - 0.5) * 0.1;
                double limit = 1.03 - _wear * 0.42, rust = Maths.Smooth(limit, limit + 0.035, heat);
                Rust(ref coat, rust, Maths.Smooth(limit - 0.05, limit, heat) * (1 - rust), small, fine);
            }
        }
        double mud = _dirt + _wear * 0.16;
        if (mud > 0)
        {
            double height = hidden ? 0.6 : Share((y - _design.Clearance) / (_design.Height - _design.Clearance));
            double splash = Share(Maths.Smooth(0.42, 0.72, mud * 0.95 + low * 0.24 + arch * 0.26 - height * 0.62 + (noise - 0.5) * 0.9)) * Share(mud * 2.2);
            double dust = mud * (top ? 0.42 : 0.3) * (0.6 + medium * 0.7);
            Soil(ref coat, Math.Max(splash * 0.93, dust), small);
        }
        // Calmer numbers make the file half as large.
        (coat.R, coat.G, coat.B) = (((int)coat.R & 252) + 1, ((int)coat.G & 252) + 1, ((int)coat.B & 252) + 1);
        (coat.Rough, coat.Lacquer, coat.Metal) = (Maths.Round(coat.Rough * 24) / 24, Maths.Round(coat.Lacquer * 12) / 12, Maths.Round(coat.Metal * 16) / 16);
    }

    private static double Share(double x) => Maths.Clamp(x, 0, 1);

    /// <summary>1 at the edge of a wheel arch, 0 from 20 cm on.</summary>
    private double NearArch(PaintMap.Area area, double y, double z)
    {
        double arch = 0;
        if (area is not (PaintMap.Area.Left or PaintMap.Area.Right)) return arch;
        int side = area == PaintMap.Area.Left ? 1 : -1;
        foreach (var w in _wheels)
            if (w.Side == side) arch = Math.Max(arch, Share(1 - (Maths.Hypot(z - w.Z, y - w.Y) - w.Radius - 0.05) / 0.2));
        return arch;
    }

    /// <summary>The sun takes the colour and the shine, most of all from above.</summary>
    private void Fade(ref Coat coat, bool top, double large)
    {
        double fade = Share(_wear * (top ? 1 : 0.55) * (0.35 + large * 0.9)) * 0.62, pale = (coat.R * 0.3 + coat.G * 0.59 + coat.B * 0.11) * 0.72 + 62;
        coat.R += (coat.R * 0.35 + pale * 0.65 - coat.R) * fade;
        coat.G += (coat.G * 0.35 + pale * 0.63 - coat.G) * fade;
        coat.B += (coat.B * 0.35 + pale * 0.6 - coat.B) * fade;
        coat.Rough += (0.78 - coat.Rough) * Share(_wear * 0.5 + fade * 0.7);
        coat.Lacquer *= Share(1 - _wear * 0.8 - fade * 0.8);
    }

    /// <summary>Where the lacquer has come off, there's grey primer.</summary>
    private void Peel(ref Coat coat, bool top, double noise)
    {
        double peel = Maths.Smooth(1.13 - _wear * 0.55, 1.17 - _wear * 0.55, noise * 0.9 + (top ? 0.12 : 0)) * 0.75;
        if (peel == 0) return;
        coat.R += (coat.R * 0.5 + 92 - coat.R) * peel;
        coat.G += (coat.G * 0.5 + 88 - coat.G) * peel;
        coat.B += (coat.B * 0.5 + 82 - coat.B) * peel;
        coat.Rough += (0.85 - coat.Rough) * peel;
        coat.Lacquer *= 1 - peel;
    }

    /// <param name="halo">The brown stain round the rust itself.</param>
    private static void Rust(ref Coat coat, double rust, double halo, double small, double fine)
    {
        if (halo != 0)
        {
            coat.Mix(118, 72, 44, halo * 0.5);
            coat.Rough += (0.8 - coat.Rough) * halo;
            coat.Lacquer *= 1 - halo;
        }
        if (rust == 0) return;
        double tone = Share(small * 0.7 + fine * 0.6 - 0.15);
        coat.Mix(60 + tone * 70, 33 + tone * 34, 20 + tone * 16, rust);
        coat.Rough += (0.95 - coat.Rough) * rust;
        coat.Metal *= 1 - rust;
        coat.Lacquer *= 1 - rust;
    }

    private static void Soil(ref Coat coat, double amount, double small)
    {
        double tone = 0.78 + small * 0.34;
        coat.Mix(112 * tone, 95 * tone, 72 * tone, amount);
        coat.Rough += (0.95 - coat.Rough) * amount;
        coat.Metal *= 1 - amount;
        coat.Lacquer *= Share(1 - amount * 1.5);
    }
}

/// <summary>Soft random numbers in space, from 0 to 1. The same place always gives the same number.</summary>
internal static class Noise
{
    private static double Hash(int x, int y, int z)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393) ^ (uint)(y * 668265263) ^ (uint)(z * 1274126177);
            h = (h ^ (h >> 13)) * 1103515245;
            return (h ^ (h >> 16)) / 4294967296.0;
        }
    }

    public static double At(double x, double y, double z)
    {
        double fx = Math.Floor(x), fy = Math.Floor(y), fz = Math.Floor(z);
        var (i, j, k) = ((int)fx, (int)fy, (int)fz);
        (x, y, z) = (Ease(x - fx), Ease(y - fy), Ease(z - fz));
        double Row(int row, int layer)
        {
            double a = Hash(i, j + row, k + layer);
            return a + (Hash(i + 1, j + row, k + layer) - a) * x;
        }
        double p = Row(0, 0), q = Row(0, 1), near = p + (Row(1, 0) - p) * y, far = q + (Row(1, 1) - q) * y;
        return near + (far - near) * z;
    }

    private static double Ease(double t) => t * (t * (3 - 2 * t));
}
