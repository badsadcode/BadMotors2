namespace BadMotors.Core;

/// <summary>What's under the lids: the tubs of engine bay and trunk, the engine and the battery.</summary>
internal static class EngineBay
{
    public static void Fit(CarBuild car)
    {
        if (!car.Detail.Opens) return;
        var (d, skin, x) = (car.Design, car.Skin, car.Columns);
        // A truck's upright nose: the tub stays behind its sunken grille.
        double front = d.IsTruck ? skin.Band[..3].SelectMany(c => c[2..6]).Min(p => p.Z) - 0.06 : double.PositiveInfinity;
        Panels.Tub(car, car.HoodJamb!, skin.FloorY + 0.08, car.CabinFront + 0.06, front);
        if (!d.ShortDeck && !d.IsPickup && car.TrunkJamb is { } jamb)
            Panels.Tub(car, jamb, skin.FloorY + 0.12, double.NegativeInfinity, Math.Min(skin.Deck[0][0].Z, skin.Band[x.RearPillar].Min(p => p.Z)) - 0.03);
        if (car.Include.Engine) Engine(car);
    }

    private static void Engine(CarBuild car)
    {
        var (d, skin, places, x) = (car.Design, car.Skin, car.Skin.Places, car.Columns);
        bool rear = d.RearEngine, round = d.Round != 0, narrow = d.Fender is not null;
        double y = skin.FloorY + 0.12, top = (rear ? Math.Min(d.BeltRearY, d.TailY) - 0.05 : Math.Min(d.NoseY, d.CowlY)) - 0.09, height = Math.Max(0.16, (top - y) * 0.72);
        double z = rear
            ? Maths.Clamp(skin.Deck[0][0].Z - 0.36, places.Tail + 0.36 + (round ? 0.14 : 0), 9)
            : Maths.Clamp(places.FrontAxle + 0.02, skin.Band[x.FrontArch][0].Z - 0.6, places.Nose - 0.35);
        car.AddNode(new("Engine", "Body", new(0, y, z)) { Part = "engine" });
        car.Box("Engine", new(0, y + height / 2, z), 0.42, height, 0.46, Material.Mechanical, chamfer: 0.05);
        car.Box("Engine", new(0, y + height + 0.03, z), 0.26, 0.07, 0.4, Material.Trim, chamfer: 0.02);
        if (!d.PanelVan && !rear) // radiator
            car.Box("Engine", new(0, y + height * 0.5, Math.Min(places.Nose - 0.22, z + 0.36)), narrow ? Math.Min(0.62, skin.Band[x.NoseEnd][3].X * 1.7) : 0.62, height * 0.95, 0.05, Material.Trim);

        double room = Math.Min(skin.FloorHalfWidth, 0.6) - 0.12, batteryZ = z + (rear && round ? 0.1 : -0.12);
        double batteryX = narrow ? Math.Min(room, skin.Band[x.FrontArch][3].X - 0.16) - (round ? 0.1 : 0) : room - (round ? 0.18 : 0);
        car.AddNode(new("Battery", "Body", new(batteryX, y + height * 0.75, batteryZ)) { Part = "battery" });
        car.Box("Battery", new(batteryX, y + height * 0.7, batteryZ), 0.17, 0.19, 0.25, Material.Trim, chamfer: 0.01);
    }
}
