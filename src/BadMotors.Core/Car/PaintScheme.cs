using System.Globalization;

namespace BadMotors.Core;

/// <summary>Second colours, stripes and canvas roofs: faces that change their material. Nothing changes shape here.</summary>
internal static class PaintScheme
{
    private const string Cream = "#eceae2", Black = "#17181a";
    private static readonly Dictionary<string, string> Leathers = new() { ["tan"] = "#8a5230", ["red"] = "#7a1c1c", ["cream"] = "#cdbf9f", ["blue"] = "#27405f" };

    /// <summary>Repaints the car and returns the colours that differ from the usual ones.</summary>
    public static Dictionary<Material, string> Apply(CarBuild car)
    {
        var (d, x) = (car.Design, car.Columns);
        bool bright = int.Parse(d.Paint.AsSpan(3, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) > 150; // judged by the green in it
        var colours = new Dictionary<Material, string> { [Material.Paint] = d.Paint, [Material.Paint2] = Cream };
        if (Leathers.TryGetValue(d.Leather, out var leather)) colours[Material.Leather] = leather;

        void Repaint(Func<Face, bool> where, Material material) => CarBuild.Paint(car.Mesh.Faces.Where(f => f.Material == Material.Paint && where(f)), material);
        if (d.Top == "canvas") Repaint(f => f.Tag.Patch is Patch.Roof or Patch.Side or Patch.Rear, Material.Canvas);
        if (d.Stripes == "twin")
        {
            colours[Material.Paint2] = bright ? Black : Cream;
            Repaint(f => IsStripe(f.Tag, x.Last), Material.Paint2);
        }
        if (d.Duo == "none") return colours;

        double pillar = car.Skin.ShoulderZ(x.MiddlePillar);
        bool OnFlank(FaceTag t) => t.Patch == Patch.Band && t.I < x.TailEnd;
        Func<Face, bool> second = d.Duo switch
        {
            "belt" => f => f.Tag.Patch is Patch.Roof or Patch.Side or Patch.Rear or Patch.Screen || (f.Tag.Patch == Patch.Band && f.Tag.J == 5),
            "cove" => f => OnFlank(f.Tag) && f.Tag.I >= x.Screen && f.Tag.J is > 0 and <= 4,
            "doors" => f => f.Tag.Patch is Patch.Roof or Patch.Side || (f.Tag.Patch == Patch.Band && f.Part?.StartsWith("Door_F") == true),
            "wood" => f => OnFlank(f.Tag) && f.Tag.I >= x.FrontArch && f.Tag.J is 2 or 3,
            "cap" => f => f.Tag.Patch is Patch.Roof or Patch.Side or Patch.Rear && f.Corners.Sum(v => car.Mesh.Points[v].Z) / f.Corners.Length < pillar,
            "wings" => f => f.Tag.Patch == Patch.Band && f.Tag.J == 0,
            _ => throw new FormatException($"\"{d.Duo}\" isn't a second colour this version knows."),
        };
        if (d.Duo != "wood") colours[Material.Paint2] = d.Duo == "wings" ? "#08090a" : "#e9e3d2";
        Repaint(second, d.Duo == "wood" ? Material.Wood : Material.Paint2);
        return colours;
    }

    /// <summary>Two stripes over the whole car, one column beside the middle.</summary>
    private static bool IsStripe(FaceTag t, int last) => t.Patch switch
    {
        Patch.Hood or Patch.Roof or Patch.Deck or Patch.Screen or Patch.Rear => t.I == 1,
        Patch.Band => t.J == 5 && (t.I == 1 || t.I == last - 2),
        _ => false,
    };
}
