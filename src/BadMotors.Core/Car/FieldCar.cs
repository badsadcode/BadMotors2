namespace BadMotors.Core;

/// <summary>What makes a field car of one: hardware you can reach with cold hands. Hinges outside, hooks, small lamps bolted on, a canvas roof over bows.</summary>
internal static class FieldCar
{
    /// <summary>A small upright lamp on each corner of the tail: amber over red.</summary>
    public static void TailLamp(CarBuild car, int side, string part)
    {
        var q = car.Skin.BandAt(car.Columns.Last - 3.75, 3.6, side).Point;
        void Box(double y, double back, double w, double h, double deep, Material material) =>
            CarBuild.Claim(car.WithoutBacks(car.Mesh.Box(new(q.X, q.Y + y, q.Z - back), w, h, deep, material, car.Detail.Parts > 1 && material == Material.Trim ? 0.008 : 0), -Vec3.Ahead), part);
        Box(0, 0.012, 0.105, 0.215, 0.05, Material.Trim);
        Box(-0.036, 0.04, 0.085, 0.12, 0.022, Material.LightTail);
        Box(0.068, 0.04, 0.085, 0.06, 0.022, Material.LightIndicator);
    }

    public static void Fittings(CarBuild car)
    {
        if (car.Detail.Parts == 0) return;
        var (d, skin, x) = (car.Design, car.Skin, car.Columns);
        if (d.Grille == "slots") // two rows of slots, one above the other
            car.Sweep("Grille", [.. new[] { -1.93, -1, 0, 1, 1.93 }.Select(c => new Station(skin.BandAt(Math.Abs(c), 3, c < 0 ? -1 : 1).Point + new Vec3(0, 0, -0.008), Vec3.Ahead))],
                [(-0.012, -0.017), (0.016, -0.015), (0.016, 0.015), (-0.012, 0.017)], Material.Paint, 0);
        if (d.Top == "canvas")
            foreach (double along in new[] { 0.33, 0.66 }) Bow(car, along);
        if (car.Detail.Parts < 2) return;

        foreach (int arch in new[] { x.FrontArch, x.RearArch }) // a flange pressed round every wheel arch
            foreach (int side in CarBuild.BothSides)
            {
                Station[] path = [.. skin.Band[arch..(arch + car.Detail.Arch + 1)].Select(c => new Station(c[1].OnSide(side), new(side, 0, 0)))];
                if (side < 0) Array.Reverse(path);
                CarBuild.Claim(car.WithoutBacks(car.Mesh.Sweep(path, [(-0.006, -0.026), (0.022, -0.012), (-0.004, 0.03)], Material.Paint, 25), new(side, 0, 0)), "Body");
            }
        foreach (var door in car.Doors)
            foreach (double row in new[] { 2.45, 4.35 }) // hinges
            {
                var q = skin.BandAt(door.From + 0.02, row, door.Side);
                CarBuild.Claim(car.WithoutBacks(car.Mesh.Box(q.Point + q.Normal * 0.006, 0.13, 0.045, 0.018, Material.Paint, frame: Frame.Facing(q.Normal)), q.Normal), "Body");
                var pin = q.Point + q.Normal * 0.018;
                car.Tube("Body", [pin + new Vec3(0, -0.034, 0), pin + new Vec3(0, 0.034, 0)], 0.013, Material.Trim, 3);
            }
        if (d.Bumper == "steel" && d.Ram == "none")
            foreach (int side in CarBuild.BothSides) TowHook(car, side);
        foreach (int side in CarBuild.BothSides) // a tank on each side, each with its own cap
        {
            var q = skin.BandAt(x.TailEnd - 0.4, 4.3, side);
            CarBuild.Claim(car.WithoutBacks(car.Mesh.Tube([q.Point + q.Normal * -0.01, q.Point + q.Normal * 0.02, q.Point + q.Normal * 0.026], [0.062, 0.062, 0.05], Material.Paint, 8), q.Normal), "Body");
        }
        foreach (int side in CarBuild.BothSides) // rubber catches
        {
            Vec3[] edge = skin.Hood[^1];
            var q = edge[(int)Maths.Round((edge.Length - 1) * 0.42)];
            car.Box("Hood", new(side * (q.X - 0.13), q.Y + 0.028, q.Z), 0.035, 0.05, 0.11, Material.Rubber);
        }
    }

    /// <summary>One of the bows that show through a canvas roof.</summary>
    private static void Bow(CarBuild car, double along)
    {
        Vec3[] half = [.. car.Skin.Roof.Select(c =>
        {
            double j = along * (c.Length - 1);
            int a = Math.Min(c.Length - 2, (int)Math.Floor(j));
            return c[a] * (1 - (j - a)) + c[a + 1] * (j - a) + new Vec3(0, 0.001, 0);
        })];
        Station[] path = [.. half.Skip(1).Reverse().Select(p => p.OnSide(-1)).Concat(half).Select(p => new Station(p, Vec3.Ahead))];
        CarBuild.Claim(car.WithoutBacks(car.Mesh.Sweep(path, [(-0.04, -0.004), (0.04, -0.004), (0, 0.012)], Material.Canvas, 60), Vec3.Up), "Body");
    }

    private static void TowHook(CarBuild car, int side)
    {
        var q = car.Skin.BandAt(1.6, 1.72, side).Point;
        double x = side * 0.4, y = q.Y, z = q.Z + 0.085;
        car.Tube("Bumper_Front", [new(x, y - 0.05, z), new(x, y - 0.045, z + 0.06), new(x, y + 0.01, z + 0.085), new(x, y + 0.045, z + 0.05)], 0.014, Material.Mechanical, 5);
        car.Box("Bumper_Front", new(x, y, z + 0.006), 0.07, 0.11, 0.014, Material.Mechanical);
    }

    /// <summary>Small army habits: a post down the middle of a flat windscreen, a ring on the roof for whoever keeps a lookout.</summary>
    public static void BodyDetails(CarBuild car)
    {
        if (car.Detail.Parts == 0) return;
        var (d, skin) = (car.Design, car.Skin);
        bool soft = d.SoftGlass != 0;
        if (d.SplitScreen)
        {
            Vec3 foot = skin.Hood[0][^1], top = soft ? Vec3.Mix(foot, skin.Roof[0][0], 0.73) : skin.Roof[0][0];
            car.Tube("Body", [foot + new Vec3(0, 0.01, 0.012), top + new Vec3(0, 0, 0.012)], soft ? 0.015 : 0.024, (d.Top == "canvas" && !d.Field) || soft ? Material.Trim : Material.Paint, 4);
        }
        if (!d.RoofRing) return;
        double z = Maths.Lerp(skin.Places.RoofFront, skin.Places.RoofRear, 0.5), y = skin.RoofY(z);
        int n = car.Detail.Parts > 1 ? 16 : 8;
        car.Tube("Body", [.. Enumerable.Range(0, n + 1).Select(i =>
        {
            double a = (double)i / n * Math.PI * 2;
            return new Vec3(Math.Sin(a) * 0.4, y + 0.012, z + Math.Cos(a) * 0.4);
        })], 0.022, Material.Trim, 4, caps: false);
    }
}
