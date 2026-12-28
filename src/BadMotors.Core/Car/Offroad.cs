namespace BadMotors.Core;

/// <summary>What people bolt on a car that means to leave the road, or wants to look like it: a roof rack, a bull bar, side steps.</summary>
internal static class Offroad
{
    public static void Fit(CarBuild car)
    {
        if (car.Design.Rack != "none") Rack(car, car.Design.Rack == "basket");
        if (car.Design.Bull == "bar" && car.Detail.Parts > 0) BullBar(car);
        if (car.Design.Steps == "boards") SideSteps(car);
    }

    private static Material Shiny(CarDesign d) => d.Trim == "Chrome" && !d.Matte ? Material.Chrome : Material.Trim;

    /// <summary>Two rails along the roof with bars across, or a basket with a floor of slats and a rim. The feet follow the roof.</summary>
    private static void Rack(CarBuild car, bool basket)
    {
        var (d, skin, places) = (car.Design, car.Skin, car.Skin.Places);
        string part = car.AddNode(new("RoofRack", "Body", Vec3.Zero) { Part = "roof rack" });
        double front = places.RoofFront - 0.22, back = Math.Max(places.RoofRear + 0.16, front - (basket ? 2.4 : 3.2)), length = front - back, middle = (front + back) / 2;
        double half = Math.Min(skin.RoofX(front), skin.RoofX(back)) - 0.07;
        double y = new[] { 0, 0.25, 0.5, 0.75, 1 }.Max(t => skin.RoofY(Maths.Lerp(front, back, t))) + (basket ? 0.075 : 0.05);
        var rail = Shiny(d);
        const double rim = 0.12;
        foreach (int side in CarBuild.BothSides)
        {
            car.Box(part, new(side * half, y, middle), 0.032, 0.028, length, basket ? Material.Trim : rail);
            if (car.Detail.Parts == 0) continue;
            foreach (double t in length > 1.9 ? new[] { 0.04, 0.5, 0.96 } : [0.06, 0.94])
            {
                double z = Maths.Lerp(front, back, t), low = skin.RoofY(z) - 0.035, high = basket ? y + rim : y;
                car.Box(part, new(side * half, (low + high) / 2, z), 0.036, high - low, basket ? 0.04 : 0.07, Material.Trim);
            }
        }
        if (!basket)
        {
            if (car.Detail.Parts > 0)
                foreach (double t in new[] { 0.24, 0.76 }) car.Box(part, new(0, y + 0.018, Maths.Lerp(front, back, t)), half * 2, 0.02, 0.05, rail);
            return;
        }
        if (car.Detail.Parts == 0)
        {
            car.Box(part, new(0, y, middle), half * 2, 0.03, length, Material.Trim);
            return;
        }
        int slats = car.Detail.Parts > 1 ? Math.Max(4, (int)Maths.Round(length / 0.32)) : 3;
        for (int i = 0; i <= slats; i++) car.Box(part, new(0, y, Maths.Lerp(front, back, (double)i / slats)), half * 2, 0.018, 0.045, Material.Trim);
        foreach (int side in CarBuild.BothSides) car.Box(part, new(side * half, y + rim, middle), 0.026, 0.026, length, Material.Trim);
        foreach (double z in new[] { front, back }) car.Box(part, new(0, y + rim, z), half * 2, 0.026, 0.026, Material.Trim);
    }

    /// <summary>One bent tube in front of the grille with a second across it, feet on the bumper, and two driving lamps.</summary>
    private static void BullBar(CarBuild car)
    {
        var d = car.Design;
        string part = car.AddNode(new("BullBar", "Body", Vec3.Zero) { Part = "bull bar" });
        int segments = car.Detail.Parts > 1 ? 6 : 4;
        const double r = 0.026;
        var material = Shiny(d);
        double w = Math.Max(0.3, Math.Min(0.46, d.Width * d.LampInner / 2 - 0.05)), z = car.Skin.Places.Nose + 0.13;
        double low = Math.Max(d.Clearance + 0.06, d.BumperTop - 0.24), high = Math.Min(d.NoseY - 0.03, d.LampTop + 0.06);
        Vec3 At(double x, double y) => new(x, y, z - 0.03 * Math.Max(0, (y - low) / (high - low)));
        Vec3[] half = [At(w, low), At(w, high - 0.1), At(w - 0.03, high - 0.03), At(w - 0.1, high)];
        car.Tube(part, [.. half, .. half.Select(p => p.OnSide(-1)).Reverse()], r, material, segments);
        car.Tube(part, [At(-w, Maths.Lerp(low, high, 0.5)), At(w, Maths.Lerp(low, high, 0.5))], r * 0.85, material, segments);
        foreach (int side in CarBuild.BothSides) car.Box(part, new(side * w, low + 0.05, z - 0.11), 0.05, 0.07, 0.22, Material.Trim);
        foreach (int side in CarBuild.BothSides)
            car.Lens(part, new(At(side * w * 0.52, Maths.Lerp(low, high, 0.5) + 0.105) + new Vec3(0, 0, 0.045), Vec3.Ahead), 0.07, Material.LightHead, 0.04, Material.Trim);
    }

    /// <summary>A board along the sill between the wheels, on two brackets.</summary>
    private static void SideSteps(CarBuild car)
    {
        var (d, places) = (car.Design, car.Skin.Places);
        double gap = d.WheelRadius + d.ArchGap + 0.07, front = places.FrontAxle - gap, back = places.RearAxle + gap, middle = (front + back) / 2, y = d.Clearance + 0.035, x = d.Width / 2 + 0.035;
        bool fine = car.Detail.Parts > 1;
        foreach (int side in CarBuild.BothSides)
        {
            var at = new Vec3(side * x, y, middle);
            string part = car.AddNode(new($"SideStep_{CarBuild.Letter(side)}", "Body", at) { Part = "side step" });
            car.Box(part, at, 0.17, 0.04, front - back, Material.Trim, chamfer: fine ? 0.012 : 0);
            if (car.Detail.Parts == 0) continue;
            foreach (double t in new[] { 0.12, 0.88 }) car.Box(part, new(side * (x - 0.13), y + 0.02, Maths.Lerp(front, back, t)), 0.2, 0.035, 0.06, Material.Trim);
            if (fine) car.Box(part, new(side * (x + 0.01), y + 0.022, middle), 0.09, 0.006, (front - back) * 0.84, Material.Rubber);
        }
    }
}
