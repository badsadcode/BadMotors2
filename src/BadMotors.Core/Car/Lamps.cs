namespace BadMotors.Core;

/// <summary>Head and tail lamps: cells of the nose and tail, sunk where they are, with round lenses on top where the design asks for them. Lamps that stand outside the body are made elsewhere.</summary>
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
            if (car.Design.IsTruck) continue; // its tail lamps hang under the body on the frame
            string tail = car.AddNode(new($"Taillight_{CarBuild.Letter(side)}", "Body", Vec3.Zero) { Light = "tail" });
            FitTail(car, side, tail);
        }
    }

    // ---------------------------------------------------------------- in front

    private static void FitHead(CarBuild car, int side, string part)
    {
        var (d, skin, x) = (car.Design, car.Skin, car.Columns);
        bool inBand = d.Grille == "band"; // a dark band from corner to corner, with the lamps in it
        int outer = d.LampWrap != 0 && !inBand ? x.NoseCorner : 4;
        bool near = car.Detail.Parts > 0; // far away a flat lamp will do
        bool round = near && d.Lamps is "round" or "twin", popUp = near && d.Lamps == "popup", onPods = d.Lamps is "pods" or "hooded";
        var cells = car.Pick(t => t.Patch == Patch.Band && t.Side == side && t.I >= 2 && t.I < outer && t.J == LampRow);

        if (d.Lamps is "quads" or "claws")
        {
            CarBuild.Claim(cells, "Body");
            Faces.Lamp(car, side, part);
        }
        else if (inBand && d.Lamps is "round" or "twin" or "slim") CarBuild.Claim(cells, part); // the grille has painted them already
        else if (onPods)
        {
            CarBuild.Claim(cells, "Body");
            var (lens, radius) = d.Lamps == "hooded" ? Vintage.HoodedLamp(car, side, part) : d.Fender is not null ? Prewar.HeadLamp(car, side, part) : Vintage.PodLamp(car, side, part);
            car.Lens(part, lens, radius, Material.LightHead, 0.006, bowl: car.Detail.Parts > 1);
        }
        else if (d.LampRing is not null && round) CarBuild.Claim(cells, "Body");
        else
        {
            bool single = d.Lamps == "round", flush = popUp || (round && single);
            var fill = popUp ? Material.Paint
                : round ? single && !(d.Kind == "offroader" && d.Grille != "slots") ? Material.Paint : Material.Trim
                : d.Lamps == "slim" ? Material.Trim : Material.LightHead;
            car.Sink(cells, flush ? 0.004 : 0.009, popUp ? 0.002 : 0.014, popUp ? Material.Trim : single ? fill : d.TrimMaterial, fill, part);
        }

        double height = d.LampTop - d.LampBottom, width = (skin.BandAt(4, 3.5).Point - skin.BandAt(2, 3.5).Point).Length;
        if (popUp) // lids in the paint, small lamps in the bumper
        {
            car.Plaque(part, skin.BandAt(2.75, 2.35, side), 0.002, 0.17, 0.042, 0.02, Material.LightHead, chamfer: 0.008);
            car.Plaque(part, skin.BandAt(3.75, 2.35, side), 0.002, 0.12, 0.042, 0.02, Material.LightIndicator, chamfer: 0.008);
        }
        if (round && d.Lamps == "round") car.Lens(part, skin.BandAt(3, 3.5, side), Math.Min(Math.Min(height * 0.56, width * 0.48), 0.1), Material.LightHead, 0.02, d.LampRing ?? Material.Chrome);
        if (round && d.Lamps == "twin")
            foreach (double c in new[] { 2.5, 3.5 }) car.Lens(part, skin.BandAt(c, 3.5, side), Math.Min(height * 0.44, width * 0.235), Material.LightHead, 0.004);
        if (d.Lamps == "swept" && near)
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
        car.Sweep(part, path, [(-0.004, -0.013), (0.007, -0.011), (0.007, 0.011), (-0.004, 0.013)], Material.LightHead);
        foreach (double c in new[] { 2.6, 3.3 }) car.Lens(part, car.Skin.BandAt(c, 3.3, side), Math.Min(height * 0.2, 0.026), Material.LightHead, -0.004, Material.Trim);
    }

    // ---------------------------------------------------------------- at the back

    private static void FitTail(CarBuild car, int side, string part)
    {
        var (d, x) = (car.Design, car.Columns);
        switch (d.Tails)
        {
            case "stalk": Prewar.TailLamp(car, side, part); return;
            case "bolted": FieldCar.TailLamp(car, side, part); return;
            case "button": car.Lens(part, car.Skin.BandAt(x.TailCorner + 0.4, 3.5, side), 0.045, Material.LightTail, 0.022); return;
        }

        bool tall = d.Tails == "tall"; // up the corner of a car whose tail is a door
        int from = tall || d.LampWrap != 0 ? x.TailCorner : x.Last - 4, to = tall ? x.Last - 3 : x.Last - 2;
        var cells = car.Pick(t => t.Patch == Patch.Band && t.Side == side && t.I >= from && t.I < to && (t.J == LampRow || (tall && t.J == LampRow + 1)));
        CarBuild.Paint(cells, Material.LightTail);

        // Some cells got another job once cars had reversing lamps.
        bool before1970 = CarEra.IsBefore1970(d.Era), before1980 = CarEra.IsBefore1980(d.Era);
        if (tall)
        {
            if (!before1980) CarBuild.Paint(cells.Where(f => f.Tag.J == LampRow && f.Tag.I >= x.Last - 4), Material.LightReverse);
            if (!before1970) CarBuild.Paint(cells.Where(f => f.Tag.J == LampRow + 1 && f.Tag.I < x.Last - 4), Material.LightIndicator);
        }
        else if (!before1970 && d.Era != "modern")
            CarBuild.Paint(cells.Where(f => f.Tag.I == x.Last - 3), d.Era == "70s" ? Material.LightIndicator : Material.LightReverse);
        car.Sink(cells, 0.009, 0.008, before1980 ? Material.Chrome : Material.Trim, null, part);
    }
}
