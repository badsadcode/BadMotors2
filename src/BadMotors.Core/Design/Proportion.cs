namespace BadMotors.Core;

internal enum Axis { X, Y, Z }

/// <summary>
/// What one slider of the group Proportions does to a vehicle that isn't a car. A slider at 1 changes nothing. <see cref="Reshaper"/> carries it out on the finished drawing.
/// </summary>
/// <param name="Key">The slider.</param>
internal abstract record Proportion(string Key)
{
    /// <summary>Lengthens or shortens everything beyond a place. That place is given in metres on a vehicle of the usual size.</summary>
    /// <param name="From">Above zero it's what lies ahead of it (or higher), below zero what lies behind it.</param>
    public sealed record Stretch(string Key, Axis Along, double From) : Proportion(Key)
    {
        /// <summary>The parts it leaves alone, with everything on them, as the beginnings of their names.</summary>
        public string[] Except { get; init; } = [];
    }

    /// <summary>Makes parts larger or smaller about their own pivots, with everything that hangs on them.</summary>
    /// <param name="Parts">The beginnings of their names.</param>
    public sealed record Scale(string Key, params string[] Parts) : Proportion(Key)
    {
        /// <summary>Only in this direction, or null for all three.</summary>
        public Axis? Only { get; init; }
    }

    /// <summary>The drawing itself sees to it.</summary>
    public sealed record Drawn(string Key) : Proportion(Key);

    private static Stretch Nose(double from, params string[] except) => new("nose", Axis.Z, from) { Except = except };
    private static Stretch Tail(double from, params string[] except) => new("tail", Axis.Z, -from) { Except = except };
    private static Stretch Upper(double from, params string[] except) => new("upper", Axis.Y, from) { Except = except };
    private static Scale Barrel => new("gun", "Barrel") { Only = Axis.Z };
    private static Scale Turret => new("turret", "Turret");
    private static Scale Fins(params string[] parts) => new("fins", parts);
    private static Scale Engines(params string[] parts) => new("engines", parts);

    /// <summary>By <see cref="CarDesign.Shape"/>. What isn't here has sliders enough of its own.</summary>
    private static readonly Dictionary<string, Proportion[]> ByShape = new()
    {
        ["tank"] = [Nose(2.7), Turret, Barrel],
        ["howitzer"] = [Nose(2.8), Turret, Barrel],
        ["carrier"] = [Nose(2.8), Upper(1.5), Turret, Barrel],
        ["scout"] = [Nose(2.15), Tail(2.15), Upper(1.3), Turret, Barrel],
        ["mrap"] = [Nose(2.5), Tail(2.5), Upper(1.6), Turret, Barrel],
        ["apc"] = [Nose(2.0), Upper(1.25), Turret, Barrel],
        ["halftrack"] = [Nose(2.25), Upper(1.2), Turret, Barrel],
        ["lander"] = [Upper(4.6), Turret],

        ["dozer"] = [Upper(1.9)],
        ["loader"] = [Upper(2.0, "Front")],
        ["backhoe"] = [Upper(1.75, "Lift")],
        ["tractor"] = [Upper(1.65)],
        ["steamroller"] = [Upper(1.7, "Chimney"), new Scale("chimney", "Chimney") { Only = Axis.Y }, Tail(2.3)],
        ["motorbike"] = [Nose(0.42), Tail(0.2), Upper(0.84)],

        ["city"] = [Nose(3.6), Tail(3.2), Upper(1.6)],
        ["touring"] = [Nose(4.0), Tail(4.0), Upper(2.0)],
        ["school"] = [Nose(4.7), Tail(3.2), Upper(1.7)],
        ["land"] = [Nose(4.2), Tail(3.4), Upper(1.7)],
        ["caravan"] = [Tail(0.95), Upper(1.2)],
        ["horsecart"] = [Upper(0.95, "Shaft")],
        ["haywagon"] = [Upper(0.95)],

        ["tram"] = [Nose(4.9), Tail(4.9), Upper(1.5)],
        ["oldtram"] = [Upper(1.5)],
        ["railbus"] = [Upper(1.6)],
        ["coach"] = [Upper(1.8)],
        ["electric"] = [Nose(6.0), Tail(6.0), Upper(2.2)],
        ["diesel"] = [Nose(5.6), Tail(5.6), Upper(2.4)],
        ["steam"] = [Nose(3.0), Upper(2.5, "Chimney"), new Scale("chimney", "Chimney") { Only = Axis.Y }],

        ["plane"] = [Nose(1.0), Tail(1.4), Fins("Tail")],
        ["helicopter"] = [Nose(2.1), Tail(1.6), Fins("Tail", "Stabilizer")],
        ["waterbomber"] = [Nose(5.5), Tail(3.0), Fins("Tail")],
        ["cropduster"] = [Nose(1.5), Tail(2.6), Fins("Tail")],
        ["bizjet"] = [Nose(3.6), Tail(5.2, "Engine"), Fins("Tail"), Engines("Engine")],
        ["airliner"] = [Nose(6.5), Tail(6.5), Fins("Tail"), Engines("Engine")],
        ["warbird"] = [Nose(1.3), Tail(2.4), Fins("Tail")],
        ["fighter"] = [Nose(2.8), Fins("Tail", "Stabilizer")],
        ["gunship"] = [Nose(3.4), Tail(1.6), Fins("Tail", "Stabilizer"), new Scale("gun", "Gun") { Only = Axis.Z }],
        ["airlifter"] = [Nose(10.6), Tail(12.6), Fins("Tail")],
        ["heavylift"] = [Nose(5.2), Engines("Engine")],

        ["motorboat"] = [Nose(1.0), Upper(0.95)],
        ["cutter"] = [Nose(2.2), Upper(2.4)],
        ["tug"] = [Nose(5.8), Upper(4.2)],
        ["ferry"] = [Upper(10.0)],
        ["trawler"] = [Nose(11.0), Upper(6.6)],
        ["pusher"] = [Upper(3.0, "Push_Knees")],
        ["submarine"] = [Nose(4.5), Tail(4.0), Upper(1.6)],
        ["containership"] = [Nose(60.0)],
        ["pirate"] = [Nose(9.5), Upper(6.0, "Lantern")],
        ["longship"] = [Nose(8.0), Tail(8.0), Upper(1.9, "Rudder", "Oar")],
        ["cog"] = [Nose(4.0), Upper(5.5)],
        ["yacht"] = [Nose(1.8), Upper(1.9)],
        ["hovercraft"] = [Nose(1.1), Upper(0.85)],

        ["hovercar"] = [Nose(0.5), Tail(1.55), Upper(0.72), Engines("Pad")],
        ["rover"] = [Upper(1.6, "Arm"), new Scale("dish", "Dish")],
        ["dropship"] = [Nose(4.4), new Drawn("hull"), Engines("Engine")],
        ["hovertank"] = [Nose(2.2), Tail(2.2), Turret, Barrel, Engines("Pad")],
        ["speeder"] = [Nose(0.55), Tail(0.75), Engines("Pad")],
        ["buggy"] = [Upper(0.75), new Scale("dish", "Dish")],
        ["orehauler"] = [Nose(5.6), Upper(2.7), new Scale("dish", "Dish")],
        ["strider"] = [Nose(1.75), new Drawn("hull"), Turret],
        ["starfighter"] = [Nose(1.8), new Drawn("hull"), Engines("Engine"), Fins("Fin")],
        ["shuttle"] = [Nose(5.2), new Drawn("hull"), Engines("Engine"), Fins("Fin")],
        ["freighter"] = [Nose(10.5), Tail(11.0), Engines("Engine"), new Scale("dish", "Dish")],
        ["drone"] = [new Drawn("hull"), Engines("Engine")],
        ["walker"] = [Turret, new Scale("gun", "Gun"), new Scale("dish", "Sensor")],
    };

    public static Proportion[] Of(string? shape) => shape is null ? [] : ByShape.GetValueOrDefault(shape, []);
}
