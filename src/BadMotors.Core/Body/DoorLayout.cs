namespace BadMotors.Core;

/// <summary>Where the doors of a car lie along its side, as Z: the front edge of the front door, the pillar between the doors, and the rear edge of the last one.</summary>
/// <param name="Opens">Where the front door really begins. Where you sit on the front axle, it reaches forward over the wheel.</param>
internal readonly record struct DoorLayout(double Start, double Pillar, double End, double Opens)
{
    /// <summary>Metal between a wheel opening and a door.</summary>
    public const double Gap = 0.06;
    /// <summary>The least that two rows of doors leave each other, whatever the pillar says.</summary>
    private const double LeastFront = 0.72, LeastFrontOverAxle = 0.24, LeastRear = 0.25;
    /// <summary>A door over the wheel still has to reach the seat behind it.</summary>
    private const double LeastBehindWheel = 0.4;
    /// <summary>The share of the front door in a crew cab.</summary>
    private const double CrewCabShare = 0.53;

    public double Front => Opens - Pillar;
    public double Rear => Pillar - End;

    public static DoorLayout Of(BodyShape shape)
    {
        var d = shape.D;
        double start = Math.Min(shape.FrontAxle - shape.FrontArch - shape.Lip - 0.07, shape.ScreenFoot + 0.1);
        double beforeRearWheel = shape.RearAxle + shape.RearArch + shape.Lip + (d.IsPickup ? 0 : Gap);
        double end = d.IsPickup ? shape.RearFoot + 0.13 : beforeRearWheel;
        double pillar =
            d.Doors == 0 ? Maths.Lerp(start, end, 0.5)
            : !d.IsPickup ? Maths.Clamp(d.PillarB, end + LeastRear, start - (d.Forward ? LeastFrontOverAxle : LeastFront))
            : d.HasCrewCab ? Maths.Lerp(start, end, CrewCabShare) + d.PillarShift
            : end + 0.07;
        return new(start, pillar, end, d.DoorsOverWheels ? shape.ScreenFoot : start);
    }

    // ---------------------------------------------------------------- room for people

    /// <summary>Nobody gets through anything narrower than this. It's measured along the foot of the door, between two wheel openings.</summary>
    private const double NarrowestFront = 0.85, NarrowestRear = 0.65;
    /// <summary>What a slider may ask for.</summary>
    private const double SmallestFront = 0.72, LargestFront = 2.4, SmallestRear = 0.45, LargestRear = 1.6;

    /// <summary>
    /// Gives the doors the widths that the recipe asks for, or at least enough for people. First the pillar between them moves; if that won't do, the middle of the car grows.
    /// Its nose and its tail keep their shape.
    /// </summary>
    public static void MakeRoom(CarDesign d)
    {
        bool two = d.Doors == 4 && (!d.PanelVan || d.SideDoor);
        if (d.Doors == 0) d.Remove("frontDoor", "doorFit");
        if (!two) d.Remove("rearDoor");
        if (d.Doors == 0) return;

        double? frontAsked = d.FrontDoor is { } a ? Maths.Clamp(a, SmallestFront, LargestFront) : null, rearAsked = d.RearDoor is { } b ? Maths.Clamp(b, SmallestRear, LargestRear) : null;
        bool fit = d.DoorFit == "fit";
        if (fit || frontAsked is not null || rearAsked is not null)
        {
            var now = Of(new BodyShape(d));
            double leastFront = fit ? NarrowestFront : 0, leastRear = two && fit ? NarrowestRear : Math.Min(now.Rear, LeastRear);
            double rear = rearAsked ?? Math.Max(now.Rear, leastRear), front;
            if (frontAsked is { } wanted)
            {
                front = d.DoorsOverWheels ? Math.Max(wanted, now.Opens - now.Start + LeastBehindWheel) : wanted;
                if (!two && !d.IsPickup) rear = Math.Max(leastRear, now.Front + now.Rear - front); // behind the only door there's plain metal, which can give way
            }
            else front = Math.Max(leastFront, rearAsked is null ? now.Front + now.Rear - rear : now.Front);
            if (frontAsked is null && rearAsked is null) rear = Math.Max(leastRear, now.Front + now.Rear - front);
            Stretch(d, front + rear - now.Front - now.Rear);
            PlacePillar(d, front);
        }
        var done = Of(new BodyShape(d));
        d.FrontDoor = Maths.Fixed(done.Front, 3);
        if (two) d.RearDoor = Maths.Fixed(done.Rear, 3);
    }

    /// <summary>Makes the car longer between its axles.</summary>
    private static void Stretch(CarDesign d, double by)
    {
        if (Math.Abs(by) < 1e-6) return;
        d.Length += by;
        d.Wheelbase += by;
        if (d.Cab is { } cab) d.Cab = cab + by;
    }

    private static void PlacePillar(CarDesign d, double front)
    {
        var now = Of(new BodyShape(d));
        if (!d.IsPickup) d.PillarB = now.Opens - front;
        else if (d.HasCrewCab) d.PillarShift += now.Front - front;
    }
}
