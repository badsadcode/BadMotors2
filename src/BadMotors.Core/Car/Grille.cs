namespace BadMotors.Core;

/// <summary>The grille: cells between the lamps, sunk and filled with bars. Those with an outline of their own are in <see cref="Faces"/>.</summary>
internal static class Grille
{
    private const string Part = "Grille";

    public static void Fit(CarBuild car)
    {
        var d = car.Design;
        car.AddFixed(Part);
        if (d.Grille == "band") { Band(car); return; }
        if (Faces.Grille(car) || d.Grille == "none") return;

        bool slots = d.Grille == "slots", big = d.Grille == "big" || slots, tall = d.Front == "tall";
        car.Sink(car.Pick(t => t.Patch == Patch.Band && t.I < 2 && (t.J == 3 || (big && t.J == 2) || (tall && t.J == 4))), 0.012, 0.028, d.Grille == "slats" ? Material.Paint : d.TrimMaterial, Material.Trim, Part);
        if (d.Grille == "split")
        {
            Beak(car);
            if (d.Shell == "stripped") return; // somebody has the bars on their own car now
        }
        if (slots) { Posts(car, tall); return; }
        if (d.Grille == "slats") { Vintage.Slats(car); return; }
        bool dark = !d.BrightGrille && (d.Grille == "mesh" || d.Bumper == "plastic" || big);
        double bars = Maths.Round(d.GrilleBars * (big ? 1.6 : 1));
        BarsAcross(car, Part, big ? 2 : 3, tall ? 5 : 4, (int)(tall ? Maths.Round(bars * 1.7) : bars), 2, dark ? Material.Plastic : Material.Chrome, 0.026);
    }

    /// <summary>One dark band from corner to corner, with the lamps in it.</summary>
    private static void Band(CarBuild car)
    {
        bool ownLamps = car.Design.Lamps is not ("round" or "twin" or "slim"); // these make their own place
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
    private static void Posts(CarBuild car, bool tall)
    {
        if (car.Detail.Parts == 0) return;
        var d = car.Design;
        bool old = d.RoundWings;
        var material = d.Fender is not null ? d.Fender == "full" ? d.TrimMaterial : Material.Mechanical
            : old ? Material.Trim
            : d.Kind is "offroader" or "pickup" ? Material.Paint : d.TrimMaterial;
        double bars = d.GrilleBars, width = car.Skin.BandAt(2, 3).Point.X * 2 / bars * (old ? 0.26 : 0.48);
        for (int i = 0; i <= bars; i++)
        {
            double c = Maths.Lerp(-1.93, 1.93, i / bars);
            int side = c < 0 ? -1 : 1;
            Vec3 low = car.Skin.BandAt(Math.Abs(c), 2.12, side).Point, high = car.Skin.BandAt(Math.Abs(c), tall ? 4.88 : 3.88, side).Point;
            var bar = car.Mesh.Box(Vec3.Mix(low, high, 0.5) + new Vec3(0, 0, -0.016), width, high.Y - low.Y, 0.03, material, frame: Frame.Along(high - low));
            if (old) // so many thin bars: nobody sees their backs
            {
                var hidden = bar.Where(f => car.Mesh.FlatNormal(f) is { } n && (n.Z < -0.7 || n.Y < -0.7)).ToHashSet();
                car.Mesh.Faces.RemoveAll(hidden.Contains);
            }
            CarBuild.Claim(bar, Part);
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
            car.Sweep(part, path, [(0, -0.005), (0.014, -0.004), (0.014, 0.004), (0, 0.005)], material, 0, caps: false);
        }
    }
}
