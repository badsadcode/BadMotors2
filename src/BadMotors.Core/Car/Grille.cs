namespace BadMotors.Core;

/// <summary>The grille: cells between the lamps, sunk and filled with bars.</summary>
internal static class Grille
{
    private const string Part = "Grille";

    public static void Fit(CarBuild car)
    {
        var d = car.Design;
        car.AddFixed(Part);
        if (d.Grille == "none") return;
        if (d.Grille == "band") { Band(car); return; }

        bool slots = d.Grille == "slots", big = d.Grille == "big" || slots;
        car.Sink(car.Pick(t => t.Patch == Patch.Band && t.I < 2 && (t.J == 3 || (big && t.J == 2))), 0.012, 0.028, d.TrimMaterial, Material.Trim, Part);
        if (d.Grille == "split") Beak(car);
        if (slots) { Posts(car); return; }
        bool dark = d.Grille == "mesh" || d.Bumper == "plastic" || big;
        BarsAcross(car, Part, big ? 2 : 3, 4, (int)Maths.Round(d.GrilleBars * (big ? 1.6 : 1)), 2, dark ? Material.Plastic : Material.Chrome, 0.026);
    }

    /// <summary>One dark band from corner to corner, with the lamps in it.</summary>
    private static void Band(CarBuild car)
    {
        bool ownLamps = car.Design.Lamps is "rect" or "swept" or "popup"; // these sink themselves
        var cells = car.Pick(t => t.Patch == Patch.Band && t.I < (ownLamps ? 2 : 4) && t.J == 3);
        if (car.Detail.Parts > 0) CarBuild.Claim(car.Inset(cells, 0.01, 0.02, car.Design.TrimMaterial, Material.Trim), Part);
        CarBuild.Paint(cells, Material.Trim);
        CarBuild.Claim(cells.Where(f => f.Tag.I < 2), Part);
        BarsAcross(car, Part, 3, 4, (int)car.Design.GrilleBars, 2, Material.Plastic, 0.016);
    }

    /// <summary>A painted beak between two mouths.</summary>
    private static void Beak(CarBuild car)
    {
        Vec3 low = car.Skin.BandAt(0, 2.1).Point, high = car.Skin.BandAt(0, 4.9).Point, middle = Vec3.Mix(low, high, 0.5);
        car.Box(Part, new(0, middle.Y, middle.Z + 0.005), 0.27, high.Y - low.Y, 0.13, Material.Paint, chamfer: 0.02, taper: 0.6, frame: Frame.Along(high - low));
    }

    /// <summary>Upright posts with dark slots between them.</summary>
    private static void Posts(CarBuild car)
    {
        if (car.Detail.Parts == 0) return;
        double bars = car.Design.GrilleBars, width = car.Skin.BandAt(2, 3).Point.X * 2 / bars * 0.48;
        for (int i = 0; i <= bars; i++)
        {
            double c = Maths.Lerp(-1.93, 1.93, i / bars);
            int side = c < 0 ? -1 : 1;
            Vec3 low = car.Skin.BandAt(Math.Abs(c), 2.12, side).Point, high = car.Skin.BandAt(Math.Abs(c), 3.88, side).Point;
            car.Box(Part, Vec3.Mix(low, high, 0.5) + new Vec3(0, 0, -0.016), width, high.Y - low.Y, 0.03, car.Design.TrimMaterial, frame: Frame.Along(high - low));
        }
    }

    /// <summary>Thin bars from side to side, evenly spread between two rows of the band.</summary>
    public static void BarsAcross(CarBuild car, string part, double lowRow, double highRow, int count, double reach, Material material, double depth)
    {
        if (car.Detail.Parts < 2) return;
        for (int k = 0; k < count; k++)
        {
            double row = Maths.Lerp(lowRow, highRow, (k + 1.0) / (count + 1));
            var path = new List<Station>();
            for (double c = -reach; c <= reach + 1e-6; c += 1)
            {
                double column = Math.Sign(c) * Math.Min(Math.Abs(c), reach - 0.03);
                var q = car.Skin.BandAt(Math.Abs(column), row, column < 0 ? -1 : 1);
                path.Add(new(q.Point - new Vec3(0, 0, depth), Vec3.Ahead));
            }
            CarBuild.Claim(car.Mesh.Sweep(path, [(0, -0.005), (0.014, -0.004), (0.014, 0.004), (0, 0.005)], material, 0, caps: false), part);
        }
    }
}
