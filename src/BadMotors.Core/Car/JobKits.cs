namespace BadMotors.Core;

/// <summary>What a job bolts on, and its colours.</summary>
internal sealed class JobKits
{
    private static readonly Dictionary<string, string>
        TaxiColours = new() { ["20s"] = "#1b1d1f", ["30s"] = "#1d2322", ["40s"] = "#1d2322", ["50s"] = "#c9a227", ["60s"] = "#22292b", ["70s"] = "#d9a514", ["80s"] = "#e0ce9d", ["90s"] = "#e8b80f", ["2000s"] = "#e8b80f", ["modern"] = "#f0c419" },
        PoliceColours = new() { ["20s"] = "#1a1c1f", ["30s"] = "#15191c", ["40s"] = "#15191c", ["50s"] = "#15191c", ["60s"] = "#1c2730", ["70s"] = "#23405c", ["80s"] = "#17191b", ["90s"] = "#1d2c50", ["2000s"] = "#17191b", ["modern"] = "#1b2a45" };

    private readonly CarBuild _car;
    private readonly CarDesign _d;
    private readonly BodyPlaces _z;
    /// <summary>The paint in the recipe wins over the colour of the job.</summary>
    private readonly string? _ownPaint;
    private readonly Dictionary<Material, string> _colours;
    /// <summary>Where a sign or a light bar stands on the roof, and how wide the roof is there.</summary>
    private readonly double _roofZ, _roofY, _roofHalf;

    private JobKits(CarBuild car, string? ownPaint, Dictionary<Material, string> colours)
    {
        (_car, _d, _z, _ownPaint, _colours) = (car, car.Design, car.Skin.Places, ownPaint, colours);
        _roofZ = Maths.Lerp(_z.RoofFront, _z.RoofRear, 0.38);
        (_roofY, _roofHalf) = (car.Skin.RoofY(_roofZ), car.Skin.RoofX(_roofZ));
    }

    public static void Fit(CarBuild car, string? ownPaint, Dictionary<Material, string> colours)
    {
        var kits = new JobKits(car, ownPaint, colours);
        switch (car.Design.Purpose)
        {
            case "taxi": kits.Taxi(); break;
            case "police": kits.Police(); break;
            case "rescue": kits.Rescue(); break;
            case "expedition": kits.Expedition(); break;
            case "rally": kits.Rally(); break;
        }
    }

    /// <summary>Things on the roof that aren't part of a job, and a guard in front of the grille.</summary>
    public static void FitToppers(CarBuild car)
    {
        var d = car.Design;
        var kits = new JobKits(car, null, []);
        bool free = d.Purpose is "civilian" or "wasteland" && d.Top == "hard"; // jobs that leave the roof free
        if (d.Topper == "beacons" && free) kits.Beacons();
        if (d.Topper == "deflector" && free && d.IsTruck && d.Load is not ("dump" or "crane")) kits.Deflector(); // a tipper's guard and a crane's boom are already up there
        if (d.Front == "guard" && car.Detail.Parts > 0 && d.Purpose is not ("police" or "expedition")) kits.PushBar(0.62);
        if (d.Topper == "speaker" && free) kits.Speaker();
    }

    private string Kit(string name) => _car.AddNode(new(name, "Body", Vec3.Zero) { Part = "kit" });

    private void SecondColour(Func<Face, bool> where) => PaintScheme.Repaint(_car, where, Material.Paint2);

    private void Taxi()
    {
        _colours[Material.Paint] = _ownPaint ?? TaxiColours[_d.Era];
        string kit = Kit("Kit_TaxiSign");
        _car.Box(kit, new(0, _roofY + 0.075, _roofZ), 0.42, 0.13, 0.15, Material.Paint2, chamfer: 0.03);
        _car.Box(kit, new(0, _roofY + 0.008, _roofZ), 0.46, 0.03, 0.18, Material.Trim);
    }

    private void Police()
    {
        _colours[Material.Paint] = _ownPaint ?? PoliceColours[_d.Era];
        string kit = Kit("Kit_Lightbar");
        bool old = _d.Era is not ("80s" or "90s" or "2000s" or "modern"), big = _d.Kind == "fullsize" && old;
        double y = _roofY, z = _roofZ, half = _roofHalf;
        if (big) // white top, dark flanks
        {
            _colours[Material.Paint] = _ownPaint ?? "#1b2925";
            _colours[Material.LightBeacon] = "#c4161a";
            SecondColour(f => f.Tag.Patch is Patch.Roof or Patch.Side);
        }
        else SecondColour(f => (f.Part?.StartsWith("Door_F") == true || f.Part?.StartsWith("Door_R") == true) && (f.Tag.Patch == Patch.Band || f.Tag.Chart == Chart.Other));

        if (big) // one tall beacon and four small lamps on a cross bar
        {
            _car.Box(kit, new(0, y + 0.075, z), half * 1.7, 0.025, 0.05, Material.Trim);
            foreach (int side in CarBuild.BothSides) _car.Box(kit, new(side * half * 0.68, y + 0.035, z), 0.03, 0.08, 0.05, Material.Trim);
            _car.Box(kit, new(0, y + 0.12, z), 0.21, 0.08, 0.21, Material.Chrome, chamfer: 0.03);
            _car.Box(kit, new(0, y + 0.235, z), 0.18, 0.16, 0.18, Material.LightBeacon, chamfer: 0.045);
            foreach (double x in new[] { -0.75, -0.42, 0.42, 0.75 }) _car.Lens(kit, new(new(x * half, y + 0.14, z + 0.035), Vec3.Ahead), 0.055, Material.LightTail, 0.03);
        }
        else if (old)
        {
            _car.Box(kit, new(0, y + 0.02, z), 0.24, 0.05, 0.24, Material.Trim, chamfer: 0.02);
            _car.Box(kit, new(0, y + 0.105, z), 0.15, 0.13, 0.15, Material.LightBeacon, chamfer: 0.035);
        }
        else
        {
            _car.Box(kit, new(0, y + 0.04, z), half * 1.72, 0.035, 0.2, Material.Trim);
            _car.Box(kit, new(half * 0.47, y + 0.1, z), half * 0.72, 0.085, 0.2, Material.LightTail, chamfer: 0.025);
            _car.Box(kit, new(-half * 0.47, y + 0.1, z), half * 0.72, 0.085, 0.2, Material.LightBeacon, chamfer: 0.025);
            _car.Box(kit, new(0, y + 0.1, z), half * 0.2, 0.07, 0.18, Material.Chrome, chamfer: 0.015);
        }
        if (_car.Detail.Parts > 0) PushBar(0.5, rails: !big);
    }

    private void Rescue()
    {
        var x = _car.Columns;
        _colours[Material.Paint] = _ownPaint ?? "#b3171a";
        SecondColour(f => f.Tag.Patch == Patch.Band && f.Tag.J == 2 && f.Tag.I >= x.FrontArch && f.Tag.I < x.TailEnd);
        string kit = Kit("Kit_Lightbar");
        foreach (int side in CarBuild.BothSides) _car.Box(kit, new(side * _roofHalf * 0.55, _roofY + 0.07, _roofZ), 0.24, 0.1, 0.16, Material.LightBeacon, chamfer: 0.03);
        _car.Box(kit, new(0, _roofY + 0.02, _roofZ), _roofHalf * 1.5, 0.03, 0.16, Material.Trim);
    }

    /// <summary>A roof rack with luggage and lamps.</summary>
    private void Expedition()
    {
        string kit = Kit("Kit_RoofRack");
        double front = _z.RoofFront - 0.12, back = _d.IsPickup ? _z.RoofRear + 0.06 : Math.Max(_z.RoofRear + 0.12, _z.RoofFront - 2.2);
        double y = _d.Height + 0.07, half = _roofHalf - 0.06, length = front - back, middle = (front + back) / 2;
        foreach (int side in CarBuild.BothSides)
        {
            _car.Box(kit, new(side * half, y, middle), 0.035, 0.035, length, Material.Trim);
            _car.Box(kit, new(side * half, y + 0.11, middle), 0.025, 0.025, length, Material.Trim);
            foreach (double t in new[] { 0.12, 0.88 }) _car.Box(kit, new(side * half, y - 0.045 + 0.03, Maths.Lerp(front, back, t)), 0.03, 0.26, 0.04, Material.Trim);
        }
        int slats = Math.Max(3, (int)Maths.Round(length / 0.28));
        for (int i = 0; i <= slats; i++) _car.Box(kit, new(0, y, Maths.Lerp(front, back, (double)i / slats)), half * 2, 0.02, 0.035, Material.Trim);
        foreach (double z in new[] { front, back }) _car.Box(kit, new(0, y + 0.11, z), half * 2, 0.025, 0.025, Material.Trim);

        string cargo = Kit("Kit_Cargo");
        _car.Box(cargo, new(half * 0.42, y + 0.11, Maths.Lerp(front, back, 0.62)), half * 0.95, 0.2, length * 0.42, Material.Plastic, chamfer: 0.03);
        _car.Box(cargo, new(-half * 0.5, y + 0.14, Maths.Lerp(front, back, 0.72)), 0.17, 0.26, 0.36, Material.Paint, chamfer: 0.025);
        foreach (double x in new[] { -0.6, -0.2, 0.2, 0.6 }) _car.Lens(kit, new(new(x * half, y + 0.115, front + 0.035), Vec3.Ahead), 0.062, Material.LightHead, 0.03, Material.Trim);
        if (_car.Detail.Parts > 0) PushBar(0.62);
    }

    /// <summary>Four driving lamps, a roof scoop and mud flaps.</summary>
    private void Rally()
    {
        var skin = _car.Skin;
        int last = _car.Columns.Last;
        string kit = Kit("Kit_Rally");
        SecondColour(f => (f.Part?.StartsWith("Hood") == true && f.Tag.Patch == Patch.Hood && f.Tag.I == 0)
            || (f.Tag.Patch == Patch.Roof && f.Tag.I == 0)
            || (f.Part == "Trunk" && f.Tag.Patch != Patch.None && f.Tag.I == (f.Tag.Patch == Patch.Band ? last - 1 : 0)));
        foreach (double x in new[] { -0.42, -0.15, 0.15, 0.42 })
        {
            var q = skin.BandAt(Math.Abs(x) / 0.42 * 1.7, 2.9, Math.Sign(x));
            _car.Lens(kit, new(q.Point + new Vec3(0, 0, 0.1), Vec3.Ahead), 0.088, Material.LightHead, 0.03, Material.Trim);
        }
        _car.Box(kit, new(0, skin.BandAt(0, 2.7).Point.Y - 0.09, _z.Nose + 0.04), 1.1, 0.03, 0.05, Material.Trim);
        if (!_d.PanelVan) _car.Box(kit, new(0, skin.RoofY(_z.RoofFront - 0.25) + 0.03, _z.RoofFront - 0.3), 0.36, 0.09, 0.3, Material.Paint, chamfer: 0.03, taper: 0.85);
        foreach (double axle in new[] { _z.FrontAxle, _z.RearAxle })
            foreach (int side in CarBuild.BothSides)
                _car.Box(kit, new(side * (_d.Width / 2 - 0.13), _d.Clearance - 0.03, axle - _d.WheelRadius - _d.ArchGap - 0.04), 0.22, 0.26, 0.012, Material.Rubber);
    }

    /// <summary>Two uprights in front of the nose, with rails across.</summary>
    /// <param name="width">How wide it is compared with the car.</param>
    private void PushBar(double width, bool rails = true)
    {
        string kit = Kit("Kit_PushBar");
        double z = _z.Nose + 0.13, low = _d.Clearance + 0.08, high = _d.LampTop, half = _d.Width * width / 2;
        foreach (int side in CarBuild.BothSides)
        {
            _car.Box(kit, new(side * half * 0.62, (low + high) / 2, z), 0.05, high - low, 0.06, Material.Trim, chamfer: 0.01);
            _car.Box(kit, new(side * half * 0.62, low + 0.1, z - 0.13), 0.05, 0.08, 0.22, Material.Trim);
        }
        if (!rails) return;
        foreach (double t in new[] { 0.25, 0.62, 0.97 })
            _car.Box(kit, new(0, Maths.Lerp(low, high, t), z + 0.01), half * 2 * (t > 0.9 ? 0.8 : 1), 0.05, 0.05, Material.Trim, chamfer: 0.012);
    }

    /// <summary>Two amber lamps for anything slow, wide or digging.</summary>
    private void Beacons()
    {
        string kit = Kit("Kit_Beacons");
        foreach (int side in CarBuild.BothSides)
        {
            Vec3 At(double up) => new(side * _roofHalf * 0.68, _roofY + up, _roofZ);
            _car.Tube(kit, [At(-0.03), At(0.05)], 0.075, Material.Trim, 8);
            _car.Tube(kit, [At(0.05), At(0.16), At(0.185)], [0.06, 0.058, 0.03], Material.LightIndicator, 8);
        }
    }

    /// <summary>A loudspeaker you can hear in the next county.</summary>
    private void Speaker()
    {
        string kit = Kit("Kit_Speaker");
        double y = _roofY + 0.33, z = _roofZ;
        _car.Box(kit, new(0, _roofY + 0.03, z), 0.5, 0.05, 0.4, Material.Trim);
        foreach (int side in CarBuild.BothSides) _car.Box(kit, new(side * 0.17, _roofY + 0.17, z), 0.04, 0.26, 0.05, Material.Trim);
        _car.Tube(kit, [.. new[] { -0.42, -0.2, 0.05, 0.26, 0.4 }.Select(o => new Vec3(0, y, z + o))], [0.1, 0.1, 0.13, 0.22, 0.36], Material.Rim, _car.Detail.Parts > 1 ? 14 : 8);
        _car.Box(kit, new(0, y, z + 0.4), 0.4, 0.4, 0.01, Material.Trim, chamfer: 0.12);
    }

    /// <summary>A scoop on the cab roof that lifts the wind over a tall load.</summary>
    private void Deflector()
    {
        const int steps = 4;
        string kit = Kit("Kit_Deflector");
        double front = _z.RoofFront - 0.25, back = _z.RoofRear + 0.08, half = _car.Skin.RoofX((front + back) / 2) * 0.86, height = Maths.Clamp((front - back) * 0.5, 0.25, 0.7);
        Vec3[] Line(int side, double up, double down) => [.. Enumerable.Range(0, steps + 1).Select(i =>
        {
            double u = (double)i / steps, z = Maths.Lerp(front, back, u);
            return new Vec3(side * half * Maths.Lerp(0.82, 1, u), _car.Skin.RoofY(z) + 0.015 + height * Math.Pow(Math.Sin(u * Math.PI / 2), 1.4) * up - down, z);
        })];
        Vec3[] left = Line(1, 1, 0), right = Line(-1, 1, 0), leftFoot = Line(1, 0, 0.03), rightFoot = Line(-1, 0, 0.03);
        var faces = new List<Vec3[]> { new[] { leftFoot[^1], left[^1], right[^1], rightFoot[^1] }, new[] { leftFoot[0], left[0], right[0], rightFoot[0] } };
        for (int i = 0; i < steps; i++)
            faces.AddRange([
                [left[i], left[i + 1], right[i + 1], right[i]], [leftFoot[i], leftFoot[i + 1], left[i + 1], left[i]],
                [rightFoot[i], rightFoot[i + 1], right[i + 1], right[i]], [leftFoot[i], leftFoot[i + 1], rightFoot[i + 1], rightFoot[i]]]);
        CarBuild.Claim(_car.Mesh.Solid(faces, Material.Paint, 35), kit);
    }
}
