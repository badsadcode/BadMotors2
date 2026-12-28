namespace BadMotors.Core;

/// <summary>Head and tail lamps: cells of the nose and tail, sunk where they are, with round lenses on top where the design asks for them.</summary>
internal static class Lamps
{
    /// <summary>Row of the band between the bottom and the top of the lamps.</summary>
    private const int LampRow = 3;

    public static void Fit(CarBuild car)
    {
        foreach (int side in CarBuild.BothSides)
        {
            string head = car.AddNode(new($"Headlight_{CarBuild.Letter(side)}", "Body", Vec3.Zero) { Light = "head" });
            FitHead(car, side, head);
            string tail = car.AddNode(new($"Taillight_{CarBuild.Letter(side)}", "Body", Vec3.Zero) { Light = "tail" });
            FitTail(car, side, tail);
        }
    }

    private static void FitHead(CarBuild car, int side, string part)
    {
        var (d, skin, x) = (car.Design, car.Skin, car.Columns);
        bool inBand = d.Grille == "band"; // a dark band from corner to corner, with the lamps in it
        int outer = d.LampWrap != 0 && !inBand ? x.NoseCorner : 4;
        int parts = car.Detail.Parts;
        bool round = parts > 0 && d.Lamps is "round" or "twin", popUp = d.Lamps == "popup" && parts > 0; // far away a flat lamp will do
        var cells = car.Pick(t => t.Patch == Patch.Band && t.Side == side && t.I >= 2 && t.I < outer && t.J == LampRow);

        var fill = popUp ? Material.Paint
            : round ? d.Lamps == "round" ? Material.Paint : Material.Trim
            : d.Lamps == "slim" ? Material.Trim : Material.LightHead;
        if (inBand && d.Lamps is "round" or "twin" or "slim") CarBuild.Claim(cells, part); // the grille has painted them already
        else
        {
            bool flush = popUp || (round && d.Lamps == "round");
            car.Sink(cells, flush ? 0.004 : 0.009, popUp ? 0.002 : 0.014, popUp ? Material.Trim : d.Lamps == "round" ? fill : d.TrimMaterial, fill, part);
        }

        double height = d.LampTop - d.LampBottom, width = (skin.BandAt(4, 3.5).Point - skin.BandAt(2, 3.5).Point).Length;
        if (popUp) // lids in the paint, small lamps in the bumper
        {
            car.Plaque(part, skin.BandAt(2.75, 2.35, side), 0.002, 0.17, 0.042, 0.02, Material.LightHead, chamfer: 0.008);
            car.Plaque(part, skin.BandAt(3.75, 2.35, side), 0.002, 0.12, 0.042, 0.02, Material.LightIndicator, chamfer: 0.008);
        }
        if (round && d.Lamps == "round") car.Lens(part, skin.BandAt(3, 3.5, side), Math.Min(Math.Min(height * 0.56, width * 0.48), 0.1), Material.LightHead, 0.02);
        if (round && d.Lamps == "twin")
            foreach (double c in new[] { 2.5, 3.5 }) car.Lens(part, skin.BandAt(c, 3.5, side), Math.Min(height * 0.44, width * 0.235), Material.LightHead, 0.004);
        if (d.Lamps == "swept" && parts > 0)
            foreach (double c in new[] { 2.7, 3.55 }) car.Lens(part, skin.BandAt(c, 3.5, side), Math.Min(height * 0.33, width * 0.17), Material.LightHead, 0.001, Material.Trim);
        if (d.Lamps == "slim") Slim(car, side, part, outer, height);
        if (d.LampWrap == 0 && d.Bumper == "plastic")
            car.Sink(car.Pick(t => t.Patch == Patch.Band && t.Side == side && t.I >= 4 && t.I <= x.NoseEnd - 1 && t.J == LampRow), 0.007, 0.008, Material.Trim, Material.LightIndicator, part);
    }

    /// <summary>A thin strip of light above two small lenses.</summary>
    private static void Slim(CarBuild car, int side, string part, int outer, double height)
    {
        var path = Enumerable.Range(0, 2 * (outer - 2) + 1).Select(k =>
        {
            var q = car.Skin.BandAt(Maths.Clamp(2.12 + k * 0.5 * ((outer - 2.24) / (outer - 2)), 2, outer), 3.72, side);
            return new Station(q.Point - q.Normal * 0.012, (q.Normal with { Y = 0 }).Unit());
        }).ToArray();
        CarBuild.Claim(car.Mesh.Sweep(path, [(-0.004, -0.013), (0.007, -0.011), (0.007, 0.011), (-0.004, 0.013)], Material.LightHead), part);
        foreach (double c in new[] { 2.6, 3.3 }) car.Lens(part, car.Skin.BandAt(c, 3.3, side), Math.Min(height * 0.2, 0.026), Material.LightHead, -0.004, Material.Trim);
    }

    private static void FitTail(CarBuild car, int side, string part)
    {
        var (d, x) = (car.Design, car.Columns);
        int from = d.LampWrap != 0 ? x.TailCorner : x.Last - 4, to = x.Last - 2;
        var cells = car.Pick(t => t.Patch == Patch.Band && t.Side == side && t.I >= from && t.I < to && t.J == LampRow);
        CarBuild.Paint(cells, Material.LightTail);
        // The innermost cell got another job once cars had reversing lamps.
        if (!CarEra.IsBefore1970(d.Era) && d.Era != "modern")
            CarBuild.Paint(cells.Where(f => f.Tag.I == x.Last - 3), d.Era == "70s" ? Material.LightIndicator : Material.LightReverse);
        car.Sink(cells, 0.009, 0.008, CarEra.IsBefore1970(d.Era) || d.Era == "70s" ? Material.Chrome : Material.Trim, null, part);
    }
}
