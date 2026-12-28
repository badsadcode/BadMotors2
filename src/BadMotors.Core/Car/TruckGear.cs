namespace BadMotors.Core;

/// <summary>The bolt-ons between the cab and the wheels of a truck.</summary>
internal static class TruckGear
{
    private const string Body = "Body";

    /// <summary>Fuel tanks and lockers in the free stretch between the cab and the first rear wheel.</summary>
    public static void UnderBed(CarBuild car, BedPlace bed)
    {
        var (d, z) = (car.Design, car.Skin.Places);
        double first = d.Axles > 1 ? Wheels.MiddleAxle(car) : z.RearAxle;
        double front = Math.Min(bed.Front + 0.3, z.FrontAxle - d.WheelRadius - 0.62), room = front - (first + d.WheelRadius + 0.12);
        if (room < 0.4) return;
        double length = Math.Min(room, 1.35), radius = Math.Min(0.31, (bed.Y - 0.12 - d.Clearance * 0.75) / 2);
        var at = new Vec3(bed.Width / 2 - radius - 0.07, bed.Y - 0.13 - radius, front - length / 2);

        int[] tanks = d.Fuel switch { "box" or "round" => [1], "twin" => [1, -1], _ => [] }, lockers = d.Locker switch { "one" => [-1], "both" => [1, -1], _ => [] };
        foreach (int side in tanks) Tank(car, at, side, radius, length);
        foreach (int side in lockers.Except(tanks)) Locker(car, at, side, radius, length, bed.Width / 2);
    }

    private static void Tank(CarBuild car, Vec3 at, int side, double r, double length)
    {
        bool fine = car.Detail.Parts > 1, square = car.Design.Fuel == "box";
        int round = car.Design.Trailer != "none" ? 11 : 16; // with a trailer there's enough to draw
        var middle = at.OnSide(side);
        string part = car.AddNode(new($"FuelTank_{CarBuild.Letter(side)}", Body, middle) { Part = "fuel tank" });
        Vec3 Along(double z) => middle + Vec3.Ahead * z;
        if (square) car.Box(part, middle, r * 1.9, r * 1.9, length, Material.Trim, chamfer: 0.06);
        else car.Tube(part, [Along(-length / 2), Along(-length / 2 + 0.05), Along(length / 2 - 0.05), Along(length / 2)], [r * 0.8, r, r, r * 0.8], Material.Chrome, fine ? round : 8);
        if (!fine) return;
        foreach (double t in new[] { -0.28, 0.28 }) // straps
            if (square) car.Box(part, Along(t * length), r * 1.9 + 0.02, r * 1.9 + 0.02, 0.05, Material.Mechanical, chamfer: 0.06);
            else car.Tube(part, [Along(t * length - 0.025), Along(t * length + 0.025)], r + 0.012, Material.Trim, round);
        car.Tube(part, [new(side * (at.X + r * 0.45), at.Y + r * 0.7, at.Z + length * 0.4), new(side * (at.X + r * 0.62), at.Y + r * 1.02, at.Z + length * 0.4)], 0.05, Material.Trim, 8);
    }

    private static void Locker(CarBuild car, Vec3 at, int side, double r, double length, double half)
    {
        string part = car.AddNode(new($"Locker_{CarBuild.Letter(side)}", Body, new(side * (half - 0.05), at.Y + r, at.Z)) { Hinge = new(Vec3.Ahead, side * 1.4), Part = "locker" });
        double wide = r * 1.8;
        car.Box(Body, new(side * (half - 0.08 - wide / 2), at.Y, at.Z), wide, r * 1.8, length * 0.92, Material.Paint, chamfer: 0.02);
        car.Box(part, new(side * (half - 0.07), at.Y, at.Z), 0.025, r * 1.7, length * 0.88, Material.Paint);
        if (car.Detail.Parts > 1) car.Box(part, new(side * (half - 0.052), at.Y - r * 0.55, at.Z), 0.02, 0.035, 0.18, Material.Chrome);
    }

    /// <summary>Exhaust stacks, a spare wheel, jerrycans: whatever stands in the gap behind the cab.</summary>
    public static void BehindCab(CarBuild car, BedPlace bed)
    {
        var d = car.Design;
        bool fine = car.Detail.Parts > 1;
        double y = bed.Y, z = bed.Front + 0.17, x = d.Width / 2 - 0.13;
        foreach (int side in d.Stack switch { "none" => (int[])[], "twin" => [1, -1], _ => [-1] })
        {
            double at = side * x, top = d.Height + 0.42, guard = Math.Min(y + 0.35, top - 1.2);
            string part = car.AddNode(new($"Stack_{CarBuild.Letter(side)}", Body, new(at, y - 0.1, z)) { Part = "exhaust" });
            car.Tube(part, [new(at, y - 0.25, z), new(at, top - 0.12, z), new(at, top - 0.03, z - 0.03), new(at, top + 0.02, z - 0.13)], 0.055, Material.Chrome, fine ? 10 : 6);
            car.Tube(part, [new(at, guard, z), new(at, guard + 0.95, z)], 0.095, Material.Rim, fine ? 10 : 6);
            if (fine && d.Trailer == "none") for (int i = 0; i < 5; i++) car.Box(part, new(side * (x + 0.088), guard + 0.16 + i * 0.155, z), 0.022, 0.09, 0.05, Material.Trim);
        }
        if (d.Gear is "spare" or "both")
        {
            var at = new Vec3(d.Stack == "twin" ? 0 : 0.15, y + d.WheelRadius + 0.02, z);
            string part = car.AddNode(new("Spare", Body, at) { Part = "spare" });
            Wheels.MakeTurned(car, part, at, thin: Math.Min(1, 0.27 / d.TyreWidth));
            car.Box(Body, new(at.X, y - 0.05, z), 0.5, 0.08, 0.3, Material.Trim);
        }
        if (d.Gear is "cans" or "both") Cans(car, d.Gear == "both" ? 1 : 3, x, y, z);
    }

    private static void Cans(CarBuild car, int n, double x, double y, double z)
    {
        string part = car.AddNode(new("Jerrycans", Body, new(x - 0.28, y, z)) { Part = "cans" });
        car.Box(Body, new(x - 0.12 - n * 0.1, y - 0.03, z), n * 0.2 + 0.05, 0.05, 0.3, Material.Trim);
        for (int i = 0; i < n; i++)
        {
            double at = x - 0.22 - i * 0.2;
            car.Box(part, new(at, y + 0.225, z), 0.165, 0.42, 0.3, Material.Paint, chamfer: 0.03);
            if (car.Detail.Parts < 2) continue;
            car.Box(part, new(at, y + 0.455, z - 0.03), 0.03, 0.04, 0.17, Material.Trim);
            car.Box(part, new(at, y + 0.45, z + 0.11), 0.05, 0.05, 0.05, Material.Trim);
        }
    }
}
