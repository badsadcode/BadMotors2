using System.Globalization;

namespace BadMotors.Core;

/// <summary>Colours, second colours, stripes and canvas roofs: faces that change their material. Nothing changes shape here.</summary>
internal static class PaintScheme
{
    private const string Cream = "#eceae2", Black = "#17181a";
    private static readonly Dictionary<string, string> Leathers = new() { ["tan"] = "#8a5230", ["red"] = "#7a1c1c", ["cream"] = "#cdbf9f", ["blue"] = "#27405f" };

    /// <summary>Repaints the car and returns the colours that differ from the usual ones.</summary>
    public static Dictionary<Material, string> Apply(CarBuild car)
    {
        var (d, x) = (car.Design, car.Columns);
        bool bright = IsBright(d.Paint);
        var colours = new Dictionary<Material, string> { [Material.Paint] = d.Paint, [Material.Paint2] = Cream, [Material.LightBeacon] = MaterialLook.Of(Material.LightBeacon).Colour };
        if (d.Purpose == "rally" && bright) colours[Material.Paint2] = "#b3201c";
        if (d.Load is "press" or "rockets") colours[Material.Frame] = d.Paint;
        if (d.Load == "slide") colours[Material.Frame] = SlideBed.PaintOfCarried(d);
        if (d.Rim == "wire") colours[Material.Frame] = d.WheelPaint ?? "#d9d4c4";
        if (Leathers.TryGetValue(d.Leather, out var leather)) colours[Material.Leather] = leather;
        if (d.Canvas is not null) colours[Material.Canvas] = d.Canvas;
        if (d.IsTruck && d.Paint2 is not null) colours[Material.Paint2] = d.Paint2;

        if (d.Top == "canvas") Repaint(car, f => f.Tag.Patch is Patch.Roof or Patch.Side or Patch.Rear, Material.Canvas);
        if (d.Stripes == "twin")
        {
            colours[Material.Paint2] = bright ? Black : Cream;
            Repaint(car, f => IsStripe(f.Tag, x.Last), Material.Paint2);
        }
        if (d.Duo == "none" || d.Purpose is "police" or "taxi" or "rescue" or "rally" || (d.Duo == "wings" && d.Purpose == "military")) return colours; // jobs have colours of their own

        var second = SecondColour(car);
        if (d.Duo != "wood") colours[Material.Paint2] = d.Paint2 ?? (d.Duo == "wings" ? "#08090a" : "#e9e3d2");
        Repaint(car, second, d.Duo == "wood" ? Material.Wood : Material.Paint2);
        return colours;
    }

    /// <summary>Judged by the green in it.</summary>
    private static bool IsBright(string colour) => int.Parse(colour.AsSpan(3, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) > 150;

    /// <summary>Gives another material to painted faces that pass a test.</summary>
    public static void Repaint(CarBuild car, Func<Face, bool> where, Material material) => CarBuild.Paint(car.Mesh.Faces.Where(f => f.Material == Material.Paint && where(f)), material);

    /// <summary>Which faces take the second colour.</summary>
    private static Func<Face, bool> SecondColour(CarBuild car)
    {
        var (d, x) = (car.Design, car.Columns);
        double pillar = car.Skin.ShoulderZ(x.MiddlePillar);
        bool roundHatch = d.Round != 0 && d.ShortDeck;
        bool OnFlank(FaceTag t) => t.Patch == Patch.Band && t.I < x.TailEnd;
        bool IsWing(Face f, params string[] parts) => parts.Any(p => f.Part?.StartsWith(p) == true);
        Func<Face, FaceTag, bool> test = d.Duo switch
        {
            "flash" => (_, t) => OnFlank(t) && t.I >= x.MiddlePillar - 1 && t.J is 2 or 3,
            "belt" => (_, t) => t.Patch is Patch.Roof or Patch.Side or Patch.Rear or Patch.Screen || (t.Patch == Patch.Deck && roundHatch) || (t.Patch == Patch.Band && t.J == 5),
            "cove" => (_, t) => OnFlank(t) && t.I >= x.Screen && t.J is > 0 and <= 4,
            "doors" => (f, t) => t.Patch is Patch.Roof or Patch.Side || (t.Patch == Patch.Band && IsWing(f, "Door_F")),
            "wood" => (_, t) => OnFlank(t) && t.I >= x.FrontArch && t.J is 2 or 3,
            "cap" => (f, t) => t.Patch is Patch.Roof or Patch.Side or Patch.Rear && f.Corners.Sum(v => car.Mesh.Points[v].Z) / f.Corners.Length < pillar,
            "wings" when d.RoundWings => (f, t) => IsWing(f, "Fender", "Step", "Headlight", "Bumper") && t.Patch != Patch.Band,
            "wings" => (f, t) => IsWing(f, "Fender", "Step") || (t.Patch == Patch.Band && t.J == 0),
            _ => throw new FormatException($"\"{d.Duo}\" isn't a second colour this version knows."),
        };
        // An edge made by a cut has the colour of the patch it was cut from, but no place in it.
        return f => test(f, f.Tag.Near == Patch.None ? f.Tag : new(f.Tag.Near, -1, -1));
    }

    /// <summary>Two stripes over the whole car, one column beside the middle.</summary>
    private static bool IsStripe(FaceTag t, int last) => t.Patch switch
    {
        Patch.Hood or Patch.Roof or Patch.Deck or Patch.Screen or Patch.Rear => t.I == 1,
        Patch.Band => t.J == 5 && (t.I == 1 || t.I == last - 2),
        _ => false,
    };
}
