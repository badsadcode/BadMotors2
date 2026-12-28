namespace BadMotors.Core;

/// <summary>The living box of a motorhome: wheels in its flanks, a door on the right, and the bed over the cab in front.</summary>
internal static class Motorhome
{
    private const string Body = "Body";

    /// <summary>Returns where the tail lamps go.</summary>
    public static LampPlace Build(CarBuild car, BedPlace bed)
    {
        var (d, skin, z) = (car.Design, car.Skin, car.Skin.Places);
        var kit = new BodyKit(car);
        double half = bed.Width / 2, y = bed.Y, front = bed.Front, back = bed.Back, wheel = d.WheelRadius, arch = wheel + 0.08, archHalf = arch + 0.07;
        // Without room for the arches the box stands above the wheels. A big rig like that has details enough.
        bool inside = d.LoadW is not null && d.Axles < 2 && front - z.RearAxle - archHalf > 0.12 && z.RearAxle - archHalf - back - 0.05 > 0.06;
        kit.Fine &= inside;

        double top = Math.Max(Math.Max(d.LoadTop ?? 0, d.Height + 0.72), y + 1.95), tail = back + 0.05;
        double sill = inside ? Math.Max(d.Clearance + 0.06, Math.Min(y - 0.24, wheel + 0.1)) : Math.Max(y, wheel * 2 + 0.09), low = inside ? wheel + arch + 0.05 : sill + 0.2;
        double stripe = Math.Max(low + 0.12, y + 0.56), belt = stripe + 0.16, glass = Math.Min(belt + 0.68, top - 0.45), floor = inside ? Math.Max(y, wheel + arch + 0.05) : sill + 0.08;
        double ahead = front - z.RearAxle - archHalf, behind = z.RearAxle - archHalf - tail, door = Math.Min(0.64, ahead - 0.5), rest = ahead - 0.1 - door - 0.08;

        var bays = new List<Bay> { new(0.1) };
        if (door > 0.4)
            bays.AddRange([
                new(rest * 0.55, rest > 0.7 ? BayKind.Window : BayKind.Wall), new(door, BayKind.Wall, BayKind.Door), new(0.08),
                new(rest * 0.45, rest > 1.1 ? BayKind.Window : BayKind.Wall, BayKind.Wall)]);
        else bays.Add(new(Math.Max(0.05, ahead - 0.1)));
        bays.Add(new(archHalf * 2, BayKind.Window) { Arch = inside ? new(z.RearAxle, wheel, arch, Math.Max(0.3, half - 0.14 - d.TyreWidth)) : null });
        if (behind > 0.8) bays.AddRange([new(0.12), new(behind - 0.26, BayKind.Window), new(0.14)]);
        else bays.Add(new(Math.Max(0.05, behind)));

        var box = new BayBody(kit, new()
        {
            Front = front, Name = "_H", Frame = 0.05, Windows = (3, 4), Doors = BayDoors.Hinged, Lined = true, Inside = Material.Lining, Bays = bays,
            Paint = (row, _) => row == 2 ? Material.Paint2 : Material.Paint,
            Profile = [(half - 0.03, sill), (half, low), (half, stripe), (half, belt), (half, glass), (half, top - 0.12), (half - 0.08, top - 0.03), (0, top)],
            Tail = new() { Cuts = [-1, -0.6, 0.6, 1], Windows = [[1]], Rows = (3, 4), Bow = 0.03, Rake = row => row > 5 ? 0.06 : 0 },
        });
        car.OpenOnPurpose += box.OpenEdges;
        Campers.Alcove(kit, half - 0.004, Math.Max(Math.Max(skin.RoofY(front), skin.RoofY(z.RoofFront)), d.Height) + 0.035, top - 0.022, front - 0.03, z.RoofFront + 0.42);

        double doorFront = front - 0.1 - rest * 0.55;
        if (car.Detail.Opens) Furnish();
        if (kit.Detail > 0) FitOutside();
        Campers.Awning(kit, new(-half, top - 0.17, 0), front - 0.25, Math.Max(tail + 0.3, front - 3.4));
        return new(Body, sill + 0.17, back - 0.01);

        void Furnish()
        {
            kit.Box(Body, new(0, floor - 0.02, (front + tail) / 2), bed.Width - 0.24, 0.04, bed.Length - 0.24, Material.WoodPale);
            Campers.Bed(kit, new(0, floor, tail + 0.52), bed.Width - 0.3, 0.86);
            Campers.Galley(kit, new(half - 0.36, floor, z.RearAxle + 0.1), Math.Min(1.3, archHalf * 2), 0.5, Math.Min(0.86, belt - floor - 0.02));
            Campers.Bench(kit, new(half - 0.42, floor, front - 0.34), 0.62, 0.42, 1);
            if (ahead > 1.6)
            {
                Campers.Table(kit, new(half - 0.42, floor, front - 0.84), 0.6, 0.46);
                Campers.Bench(kit, new(half - 0.42, floor, front - 1.34), 0.62, 0.42, -1);
            }
            kit.Box(Body, new(-half + 0.36, Maths.Lerp(floor, top, 0.45), Math.Min(z.RearAxle + 0.05, doorFront - door - 0.5)), 0.52, (top - floor) * 0.86, 0.72, Material.Lining); // the bathroom
        }

        void FitOutside()
        {
            foreach (double t in new[] { 0.3, 0.78 }) Campers.Vent(kit, Body, top - 0.005, Maths.Lerp(front, tail, t));
            kit.Box(Body, new(0, top + 0.075, Maths.Lerp(front, tail, 0.54)), 0.72, 0.19, 0.86, Material.Plate, chamfer: 0.06);
            if (door > 0.4) kit.Box(Body, new(-half + 0.05, sill - 0.06, doorFront - door / 2), 0.32, 0.03, door - 0.06, Material.Mechanical); // a step
            if (!kit.Fine) return;

            double ladder = half * 0.66, at = tail - 0.075;
            foreach (double q in new[] { -0.16, 0.16 })
                kit.Tube(Body, [new(ladder + q, sill + 0.35, at), new(ladder + q, top + 0.03, at), new(ladder + q, top + 0.06, at + 0.12), new(ladder + q, top - 0.01, at + 0.3)], 0.015, Material.Rim, 5);
            foreach (double h in BodyKit.Spread(sill + 0.5, top - 0.14, 6)) kit.Tube(Body, [new(ladder - 0.16, h, at), new(ladder + 0.16, h, at)], 0.012, Material.Rim, 5);
            foreach (double q in new[] { z.RearAxle - archHalf - 0.35, front - 0.45 }) kit.Box(Body, new(half - 0.008, Maths.Lerp(sill, low, 0.5), q), 0.02, 0.2, 0.42, Material.Plate); // flaps for gas and water
            foreach (int side in CarBuild.BothSides)
                foreach (double q in new[] { front - 0.12, tail + 0.12 }) kit.Box(Body, new(side * (half + 0.004), top - 0.2, q), 0.02, 0.04, 0.09, Material.LightIndicator);
        }
    }
}
