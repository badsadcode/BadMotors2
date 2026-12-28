namespace BadMotors.Core;

/// <summary>What's under the lids: the tubs of engine bay and trunk, the engine and the battery.</summary>
internal static class EngineBay
{
    public static void Fit(CarBuild car)
    {
        if (!car.Detail.Opens) return;
        var (d, skin, x) = (car.Design, car.Skin, car.Columns);
        double floor = skin.FloorY, cabinFront = skin.Band[x.Screen].Max(p => p.Z), cabinBack = Math.Min(skin.Deck[0][0].Z, skin.Band[x.RearPillar].Min(p => p.Z));
        Panels.Tub(car, car.HoodJamb!, floor + 0.08, cabinFront + 0.06, double.PositiveInfinity);
        Panels.Tub(car, car.TrunkJamb!, floor + 0.12, double.NegativeInfinity, cabinBack - 0.03);
        if (!car.Include.Engine) return;

        double y = floor + 0.12, top = Math.Min(d.NoseY, d.CowlY) - 0.09, height = Math.Max(0.16, (top - y) * 0.72);
        double z = Maths.Clamp(skin.Places.FrontAxle + 0.02, skin.Band[x.FrontArch][0].Z - 0.6, skin.Places.Nose - 0.35);
        car.AddNode(new("Engine", "Body", new(0, y, z)) { Part = "engine" });
        car.Box("Engine", new(0, y + height / 2, z), 0.42, height, 0.46, Material.Mechanical, chamfer: 0.05);
        car.Box("Engine", new(0, y + height + 0.03, z), 0.26, 0.07, 0.4, Material.Trim, chamfer: 0.02);
        car.Box("Engine", new(0, y + height * 0.5, Math.Min(skin.Places.Nose - 0.22, z + 0.36)), 0.62, height * 0.95, 0.05, Material.Trim); // radiator

        double batteryX = Math.Min(skin.FloorHalfWidth, 0.6) - 0.12 - (d.Round != 0 ? 0.18 : 0);
        car.AddNode(new("Battery", "Body", new(batteryX, y + height * 0.75, z - 0.12)) { Part = "battery" });
        car.Box("Battery", new(batteryX, y + height * 0.7, z - 0.12), 0.17, 0.19, 0.25, Material.Trim, chamfer: 0.01);
    }
}
