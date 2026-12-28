namespace BadMotors.Core;

/// <summary>Builds everything that isn't a car. There's no skin to cut here: each type has a drawing of its own.</summary>
internal static class VehicleBuilder
{
    public static Car Build(CarRecipe recipe, CarDesign d)
    {
        var yard = new Workshop(d, DetailLevel.For(d, recipe.Lod ?? 0), new Mesh());
        var drawn = Draw(new BodyKit(yard) { Roundness = CarType.Get(d.Type).OnRails ? (0.7, 0.45) : (0.6, 0.6) });
        bool isReshaped = Proportion.Of(d.Shape).Any(p => d.Number(p.Key) is not (null or 1));
        if (isReshaped) drawn = Reshaper.Apply(yard, drawn);
        var colours = new Dictionary<Material, string> { [Material.Paint] = d.Paint };
        if (d.Paint2 is not null) colours[Material.Paint2] = d.Paint2;
        if (CarType.Get(d.Type).IsMachine || isReshaped) PaintSheet.Fit(yard);
        if (CarType.Get(d.Type).IsMachine)
        {
            colours[Material.Frame] = d.Frame == "paint2" ? d.Paint2! : d.Paint;
        }
        return Packer.Pack(yard, recipe, colours, drawn);
    }

    public static Drawn Draw(BodyKit kit) => kit.Car.Design.Shape switch
    {
        "semitrailer" => SemiTrailer.Alone(kit),
        "utility" => SmallTrailers.Utility(kit),
        "caravan" => SmallTrailers.Caravan(kit),
        "boat" => BoatTrailer.Draw(kit),
        "hauler" => SmallTrailers.Hauler(kit),
        "tram" => new Trams(kit).Tram(),
        "oldtram" => new Trams(kit).OldTram(),
        "railbus" => new Trams(kit).RailBus(),
        "coach" => new Trams(kit).Coach(),
        "electric" => new Locomotives(kit).Electric(),
        "diesel" => new Locomotives(kit).Diesel(),
        "steam" => new SteamEngine(kit).Draw(),
        "boxcar" => new Wagons(kit).BoxCar(),
        "gondola" => new Wagons(kit).Gondola(),
        "hopper" => new Wagons(kit).Hopper(),
        "tankcar" => new Wagons(kit).TankCar(),
        "flatcar" => new Wagons(kit).FlatCar(),
        "handcar" => new Wagons(kit).HandCar(),
        "minecart" => new Wagons(kit).MineCart(),
        "city" => new CityBus(kit).Draw(),
        "touring" => new TouringCoach(kit).Draw(),
        "school" => new SchoolBus(kit).Draw(),
        "land" => new AmericanMotorhome(kit).Draw(),
        "wheelbarrow" => Carts.Wheelbarrow(kit),
        "handcart" => Carts.HandCart(kit),
        "horsecart" => Carts.HorseCart(kit),
        "haywagon" => Carts.HayWagon(kit),
        "farmtrailer" => Carts.FarmTrailer(kit),
        "trolley" => ShoppingTrolley.Draw(kit),
        "excavator" => new Excavator(kit).Draw(),
        "dozer" => new Bulldozer(kit).Draw(),
        "loader" => new WheelLoader(kit).Draw(),
        "steamroller" => new Steamroller(kit).Draw(),
        "crane" => new CrawlerCrane(kit).Draw(),
        "forklift" => new Forklift(kit).Draw(),
        "tractor" => new Tractor(kit).Draw(),
        "backhoe" => new BackhoeLoader(kit).Draw(),
        "tank" => new BattleTank(kit).Draw(),
        "carrier" => new EightWheeledCarrier(kit).Draw(),
        "motorbike" => new Motorbike(kit).Draw(),
        "scout" => new ScoutCar(kit).Draw(),
        "mrap" => new MineProofTruck(kit).Draw(),
        "apc" => new TroopCarrier(kit).Draw(),
        "howitzer" => new SelfPropelledGun(kit).Draw(),
        "halftrack" => new HalfTrack(kit).Draw(),
        "motorboat" => new Motorboat(kit).Draw(),
        "cutter" => new FishingCutter(kit).Draw(),
        "tug" => new HarbourTug(kit).Draw(),
        "ferry" => new CarFerry(kit).Draw(),
        "trawler" => new SternTrawler(kit).Draw(),
        "submarine" => new Submarine(kit).Draw(),
        "containership" => new ContainerShip(kit).Draw(),
        "pirate" => new PirateShip(kit).Draw(),
        "longship" => new VikingLongship(kit).Draw(),
        "cog" => new BalticCog(kit).Draw(),
        "yacht" => new SailingYacht(kit).Draw(),
        "pusher" => new RiverPusher(kit).Draw(),
        "barge" => RiverBarge.Draw(kit),
        "hovercraft" => new SmallHovercraft(kit).Draw(),
        "lander" => new LandingHovercraft(kit).Draw(),
        "hovercar" => new HoverCar(kit).Draw(),
        "rover" => new MoonRover(kit).Draw(),
        "walker" => new Walker(kit).Draw(),
        "dropship" => new Dropship(kit).Draw(),
        "hovertank" => new HoverTank(kit).Draw(),
        "speeder" => new Speeder(kit).Draw(),
        "buggy" => new MoonBuggy(kit).Draw(),
        "orehauler" => new OreHauler(kit).Draw(),
        "strider" => new CargoStrider(kit).Draw(),
        "starfighter" => new StarFighter(kit).Draw(),
        "shuttle" => new OrbitalShuttle(kit).Draw(),
        "freighter" => new StarFreighter(kit).Draw(),
        "drone" => new CargoDrone(kit).Draw(),
        "plane" => new LightAircraft(kit).Draw(),
        "helicopter" => new Helicopter(kit).Draw(),
        "fighter" => new JetFighter(kit).Draw(),
        "airliner" => new Jetliner(kit, JetlinerPlan.Airliner).Draw(),
        "bizjet" => new Jetliner(kit, JetlinerPlan.BusinessJet).Draw(),
        "warbird" => new PropellerFighter(kit).Draw(),
        "cropduster" => new CropDuster(kit).Draw(),
        "waterbomber" => new WaterBomber(kit).Draw(),
        "gunship" => new Gunship(kit).Draw(),
        "airlifter" => new CargoPlane(kit).Draw(),
        "heavylift" => new HeavyLifter(kit).Draw(),
        var other => throw new InvalidOperationException($"Nobody can draw \"{other}\"."),
    };
}
