namespace BadMotors.Core;

/// <summary>Small things bolted on: mirrors, handles, strips, indicators, number plates, the exhaust, and the extras a recipe can ask for.</summary>
internal static class Trimmings
{
    public static void Fit(CarBuild car)
    {
        if (car.Detail.Parts > 0)
            foreach (int side in CarBuild.BothSides) Mirror(car, side);
        if (car.Detail.Parts < 2) return;

        foreach (var (part, from, to, side) in car.Doors) Handle(car, part, from, to, side);
        if (car.Design.RubStrip)
            foreach (var (part, from, to, side) in car.Doors) RubStrip(car, part, from + 0.04, to - 0.04, side);
        if (car.Design.Bumper == "blade")
            foreach (int side in CarBuild.BothSides)
                car.Plaque($"Headlight_{CarBuild.Letter(side)}", car.Skin.BandAt(3.1, 2.45, side), 0.006, 0.11, 0.045, 0.03, Material.LightIndicator, chamfer: 0.01, taper: 0.85);
        NumberPlates(car);
        for (int k = 0; k < car.Design.Exhaust; k++)
            car.Box("Body", new(-car.Design.Width * 0.27 * (k > 0 ? -1 : 1), car.Skin.FloorY + 0.03, car.Skin.Places.Tail + 0.09), 0.06, 0.06, 0.2, Material.Mechanical, chamfer: 0.018);
    }

    /// <summary>Things that stand on finished lids.</summary>
    public static void FitExtras(CarBuild car)
    {
        if (car.Detail.Parts == 0) return;
        if (car.Design.Scoop != "none") Scoop(car, car.Design.Scoop == "big");
        if (car.Design.Wing == "lip") Lip(car);
        if (car.Design.Wing == "wing") Wing(car);
    }

    private static void Mirror(CarBuild car, int side)
    {
        var d = car.Design;
        if (d.Mirror == "none") return;
        string door = $"Door_F{CarBuild.Letter(side)}", name = car.AddNode(new($"Mirror_{CarBuild.Letter(side)}", door, car.Nodes[door].Pivot) { Part = "mirror" });
        bool pod = d.Mirror == "pod", round = d.Mirror == "round";
        var foot = car.Skin.House[car.Columns.FrontDoor - car.Columns.Screen][1];
        var at = new Vec3(foot.X * side + side * (pod ? 0.1 : 0.115), foot.Y + 0.07, foot.Z - 0.05);
        var material = pod ? Material.Paint : d.TrimMaterial;
        var (w, h, deep) = round ? (0.12, 0.12, 0.03) : pod ? (0.19, 0.125, 0.085) : (0.17, 0.1, 0.055);
        car.Box(name, at, w, h, deep, material, chamfer: round ? 0.037 : 0.03, taper: 0.72);
        car.Box(name, at + new Vec3(0, 0, -deep / 2 - 0.002), w * 0.86, h * 0.82, 0.004, Material.Chrome, chamfer: 0.02);
        car.Box(name, new(at.X - side * 0.075, at.Y - 0.045, at.Z + 0.01), 0.1, 0.026, 0.04, pod ? Material.Trim : material); // arm
    }

    private static void Handle(CarBuild car, string door, int from, int to, int side)
    {
        bool flush = car.Design.Handle == "flush";
        var material = car.Design.Handle switch { "black" => Material.Trim, "body" => Material.Paint, _ => Material.Chrome };
        car.Plaque(door, car.Skin.BandAt(Maths.Lerp(from, to, 0.84), 4.4, side), flush ? 0.002 : 0.014, 0.15, 0.024, flush ? 0.012 : 0.022, material, chamfer: 0.006, taper: 0.9);
    }

    private static void RubStrip(CarBuild car, string part, double from, double to, int side)
    {
        var path = Enumerable.Range(0, 4).Select(k =>
        {
            var q = car.Skin.BandAt(Maths.Lerp(from, to, k / 3.0), 2.75, side);
            return new Station(q.Point, (q.Normal with { Y = 0 }).Unit());
        }).ToArray();
        CarBuild.Claim(car.Mesh.Sweep(path, [(-0.004, -0.018), (0.01, -0.014), (0.01, 0.014), (-0.004, 0.018)], Material.Trim), part);
    }

    private static void NumberPlates(CarBuild car)
    {
        void Plate(string part, double column, double row, double stand) => car.Plaque(part, car.Skin.BandAt(column, row), stand, 0.44, 0.11, 0.012, Material.Plate);
        int last = car.Columns.Last;
        if (car.MouldedBumper) Plate("Bumper_Front", 0, 1.62, car.Design.Bumper == "plastic" ? 0.04 : 0.008);
        else Plate("Bumper_Front", 0, 1.2, car.Design.Round != 0 ? 0.075 : 0.03);
        if (car.Design.Bumper == "body") Plate("Bumper_Rear", last, 1.55, 0.008); else Plate("Trunk", last, 3.4, 0.008);
    }

    /// <summary>An air scoop on the hood: a wedge that sinks into the metal at the back, with a dark mouth.</summary>
    private static void Scoop(CarBuild car, bool big)
    {
        var (origin, frame) = BodySkin.OnLid(car.Skin.Hood, 0, big ? 0.56 : 0.66);
        var (w, l, h) = big ? (0.29, 0.34, 0.085) : (0.2, 0.2, 0.05);
        Vec3 At(double x, double y, double z) => origin + frame.At(x, y, z);
        Vec3[] Section(double low, double high, double y, double z, double topZ) => [At(-w * low, -0.04, z), At(w * low, -0.04, z), At(w * high, y, topZ), At(-w * high, y, topZ)];
        Vec3[] front = Section(1, 0.9, h, l, l - 0.03), middle = Section(0.95, 0.87, h * 0.96, 0, 0.05), back = Section(0.94, 0.86, 0.004, -l, -l);
        CarBuild.Claim(car.Mesh.Solid([front, back, .. Mesh.Walls(front, middle), .. Mesh.Walls(middle, back)], Material.Paint, 30), "Hood");
        car.Box("Hood", At(0, h * 0.48, l - 0.012), w * 1.62, h * 0.62, 0.012, Material.Trim);
    }

    /// <summary>A low lip along the edge of the trunk.</summary>
    private static void Lip(CarBuild car)
    {
        var x = car.Columns;
        Vec3[] half = [.. Enumerable.Range(0, x.Last - x.TailCorner + 1).Select(i => car.Skin.Band[x.Last - i][6])]; // from the middle outwards
        Station[] path = [.. half.Reverse().Select(p => p.OnSide(-1)).Concat(half.Skip(1)).Select(p => new Station(p + new Vec3(0, -0.004, 0.03), -Vec3.Ahead))];
        CarBuild.Claim(car.Mesh.Sweep(path, [(-0.09, 0), (0.012, 0), (0.024, 0.055), (0.008, 0.058)], Material.Paint, 25), "Trunk");
    }

    /// <summary>A wing on two legs.</summary>
    private static void Wing(CarBuild car)
    {
        double w = car.Design.Width * 0.45, y = car.Skin.Band[car.Columns.Last][6].Y + 0.15, z = car.Skin.Places.Tail + 0.13;
        foreach (int side in CarBuild.BothSides) car.Box("Trunk", new(side * w * 0.72, y - 0.08, z + 0.02), 0.04, 0.2, 0.2, Material.Paint);
        car.Box("Trunk", new(0, y + 0.012, z - 0.01), w * 2, 0.04, 0.32, Material.Paint, frame: new(Vec3.Right, new Vec3(0, 1, 0.1).Unit(), new Vec3(0, -0.1, 1).Unit()));
        foreach (int side in CarBuild.BothSides) car.Box("Trunk", new(side * w, y, z), 0.03, 0.1, 0.33, Material.Paint);
    }
}
