namespace BadMotors.Core;

/// <summary>Bumpers: either the lowest part of the nose and tail, cut free as a moulded part, or bars that run along in front of them.</summary>
internal static class Bumpers
{
    /// <summary>Cross sections, as (distance from the body, height).</summary>
    private static readonly (double, double)[]
        Blade = [(-0.01, -0.05), (0.03, -0.052), (0.052, -0.03), (0.057, 0), (0.052, 0.028), (0.034, 0.045), (-0.01, 0.042)],
        Beam = [(0.0, -0.07), (0.075, -0.07), (0.09, -0.055), (0.09, 0.055), (0.075, 0.07), (0.0, 0.07)],
        FieldBeam = [(0.0, -0.06), (0.08, -0.06), (0.08, 0.06), (0.0, 0.06)],
        RubberEnd = [(-0.01, -0.058), (0.036, -0.06), (0.064, -0.034), (0.064, 0.036), (0.036, 0.054), (-0.01, 0.05)],
        Bar = [(-0.01, -0.024), (0.034, -0.024), (0.048, -0.01), (0.048, 0.01), (0.034, 0.024), (-0.01, 0.024)],
        RubberOnBlade = [(0.045, -0.013), (0.064, -0.011), (0.064, 0.011), (0.045, 0.013)],
        StripOnPlastic = [(0.018, -0.014), (0.03, -0.01), (0.03, 0.01), (0.018, 0.014)],
        FarAway = [(-0.01, -0.05), (0.055, -0.04), (0.055, 0.035), (-0.01, 0.045)];

    public static void Fit(CarBuild car)
    {
        var d = car.Design;
        if (d.Cladding) CarBuild.Paint(car.Pick(t => t.Patch == Patch.Band && t.J == 0), Material.Plastic);
        foreach (var (part, way) in new[] { ("Bumper_Front", 1), ("Bumper_Rear", -1) })
        {
            if (d.IsTruck && way < 0) continue; // it hangs on the frame, see Truck
            car.AddFixed(part);
            if (d.Winch && way > 0) // the frame shows here
            {
                CarBuild.Paint(car.Pick(t => t.Patch == Patch.Band && t.I < car.Columns.NoseEnd && t.J < 2), Material.Underbody);
                if (d.Ram == "none") { Vintage.Winch(car, part); continue; }
            }
            if (d.Fender is not null && !car.MouldedBumper)
            {
                if (d.Ram == "none" || way < 0) Prewar.Bumper(car, part, way);
                continue;
            }
            switch (d.Bumper)
            {
                case "none": break;
                case "bars":
                    foreach (double row in car.Detail.Parts > 0 ? new[] { 1.4, 1.95 } : [1.7]) Along(car, part, way, row, Bar, Material.Chrome, 0.3);
                    break;
                case "body" or "plastic": Moulded(car, part, way); break;
                case "steel": Along(car, part, way, 1.72, d.Field ? FieldBeam : Beam, Material.Trim, 0); break;
                default: Blades(car, part, way); break;
            }
        }
        if (d.Bullets && d.Bumper == "blade") Fifties.Bullets(car, "Bumper_Front");
    }

    /// <summary>A curved blade, chromed or painted, with what the time put on it.</summary>
    private static void Blades(CarBuild car, string part, int way)
    {
        var d = car.Design;
        Along(car, part, way, 1.72, Blade, d.BumperPaint ? Material.Paint : Material.Chrome, 0.55);
        if (d.BumperPaint)
        {
            if (car.Detail.Parts > 0)
                foreach (int side in CarBuild.BothSides) Along(car, part, way, 1.72, RubberEnd, Material.Trim, 0.6, side);
            return;
        }
        if (car.Detail.Parts < 2) return;
        if (!CarEra.IsBefore1970(d.Era)) { Along(car, part, way, 1.72, RubberOnBlade, Material.Rubber, 0.45); return; }
        foreach (int side in CarBuild.BothSides) // two upright guards
        {
            var q = car.Skin.BandAt(way > 0 ? 1.6 : car.Columns.Last - 1.6, 1.72, side);
            car.Box(part, q.Point + q.Normal * 0.045, 0.035, 0.15, 0.06, Material.Chrome, 0.012, 0.8, new(new(q.Normal.Z, 0, -q.Normal.X), Vec3.Up, q.Normal));
        }
    }

    private static void Moulded(CarBuild car, string part, int way)
    {
        var (d, x) = (car.Design, car.Columns);
        bool painted = d.Bumper == "body", corners = d.Mouth == "corners";
        if (way > 0 && d.Mouth != "none" && d.Grille is not ("horseshoe" or "nostrils")) // a low air intake, unless the grille comes down that far
        {
            car.Sink(car.Pick(t => t.Patch == Patch.Band && t.I < (painted && !corners ? 3 : 2) && t.J == 1), 0.03, 0.03, painted ? Material.Paint : Material.Plastic, Material.Trim, part);
            if (painted) Grille.BarsAcross(car, part, 1.15, 1.85, 2, corners ? 2 : 2.8, Material.Plastic, 0.028);
        }
        var region = car.Pick(t => t.Patch == Patch.Band && t.J <= 1 && (way > 0 ? t.I <= x.NoseEnd : t.I >= x.TailEnd - 1));
        if (!painted) CarBuild.Paint(region.Where(f => f.Material == Material.Paint), Material.Plastic);
        CarBuild.Claim(region, part);
        if (car.Detail.Parts > 0) car.CutPanel(region, part);
        if (way > 0 && corners) Faces.Intakes(car, part);
        if (painted) return;
        StandProud(car, part, way);
        if (car.Detail.Parts > 1) Along(car, part, way, 1.55, StripOnPlastic, Material.Trim, 0.6);
    }

    /// <summary>A plastic bumper is a little thicker than the body, but not near the wheel.</summary>
    private static void StandProud(CarBuild car, string part, int way)
    {
        double axle = Math.Abs(way > 0 ? car.Skin.Places.FrontAxle : car.Skin.Places.RearAxle);
        var moves = new Dictionary<int, Vec3>();
        foreach (var f in car.Mesh.Faces.Where(f => f.Part == part && f.Normals is not null))
            for (int i = 0; i < f.Corners.Length; i++)
            {
                var p = car.Mesh.Points[f.Corners[i]];
                double share = Maths.Clamp((Math.Abs(p.Z) - axle - car.Design.WheelRadius) / 0.12, 0, 1);
                moves.TryAdd(f.Corners[i], (f.Normals![i] with { Y = 0 }).Unit() * (0.022 * share));
            }
        foreach (var (v, move) in moves) car.Mesh.Points[v] += move;
    }

    /// <summary>Runs a profile round one end of the car at the height of a row in the middle. `reach` is how far it goes on along the side, in columns. With `only` it's just the corner on that side.</summary>
    private static void Along(CarBuild car, string part, int way, double row, (double, double)[] profile, Material material, double reach, int only = 0)
    {
        var skin = car.Skin;
        int start = way > 0 ? 0 : car.Columns.Last, end = way > 0 ? car.Columns.NoseEnd : car.Columns.TailEnd;
        var columns = new List<double>();
        for (int c = start; c != end + way; c += way) columns.Add(c);
        if (reach != 0) columns.Add(end + way * reach); else columns.RemoveAt(columns.Count - 1);

        double height = skin.BandAt(start, row).Point.Y;
        Station At(double column, int side)
        {
            double low = 0, high = 4; // look for the row that lies at this height
            for (int k = 0; k < 18; k++)
            {
                double half = (low + high) / 2;
                if (skin.BandAt(column, half).Point.Y < height) low = half; else high = half;
            }
            var q = skin.BandAt(column, low, side);
            return new(q.Point with { Y = height }, (q.Normal with { Y = 0 }).Unit());
        }
        Station[] path = only == 0
            ? [.. columns.Skip(1).Reverse().Select(c => At(c, -1)), .. columns.Select(c => At(c, 1))]
            : [.. columns.SkipWhile(c => way > 0 ? c < 4 : c > start - 4).Select(c => At(c, only))];
        CarBuild.Claim(car.Mesh.Sweep(path, car.Detail.Parts > 0 ? profile : FarAway, material, 38), part);
    }
}
