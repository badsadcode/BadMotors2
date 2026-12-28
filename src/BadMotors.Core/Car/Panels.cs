namespace BadMotors.Core;

/// <summary>Doors, hood and trunk lid: regions of the skin, cut free and hung on hinges or rails.</summary>
internal static class Panels
{
    public static void CutDoors(CarBuild car)
    {
        var (d, x) = (car.Design, car.Columns);
        foreach (int side in CarBuild.BothSides)
        {
            CutDoor(car, 'F', car.FrontDoorStart, x.MiddlePillar, side, slides: false);
            if (!d.IsCoupe && !d.PanelVan) CutDoor(car, 'R', x.MiddlePillar, x.DoorEnd, side, d.Sliders);
            if (d.SideDoor && side < 0) CutDoor(car, 'R', x.MiddlePillar, x.DoorEnd, side, slides: true); // a van's, on the right only
        }
    }

    private static void CutDoor(CarBuild car, char place, int from, int to, int side, bool slides)
    {
        var (skin, x) = (car.Skin, car.Columns);
        string name = $"{place}{CarBuild.Letter(side)}", part = "Door_" + name;
        var region = car.Pick(t => t.Side == side && (
            (t.Patch == Patch.Band && t.I >= from && t.I < to && t.J >= 1) ||
            (t.Patch == Patch.Side && t.I >= from - x.Screen && t.I < to - x.Screen && t.J <= 2)));
        var edge = from == x.Screen ? skin.House[0][0] : skin.Band[from][3]; // the hinge is at the door's foremost edge, or it would swing into the car
        var pivot = new Vec3(edge.X * side - 0.03 * side, edge.Y, edge.Z - 0.01);
        var way = new Vec3(side * 0.1, 0, -(skin.Band[from][3].Z - skin.Band[to][3].Z) * 0.96); // a little outwards, then along the car
        car.AddNode(slides
            ? new(part, "Body", pivot) { Slide = new(way * (1 / way.Length), way.Length), Part = "door" }
            : new(part, "Body", pivot) { Hinge = new(Vec3.Up, -side * 1.15), Part = "door" });
        CarBuild.ClaimFree(region, part);
        if (car.Detail.Parts > 0) car.CutPanel(region, part);
        car.AddNode(new("Window_" + name, part, pivot));
        car.Doors.Add((part, from, to, side));
    }

    public static void CutHood(CarBuild car)
    {
        var (d, skin) = (car.Design, car.Skin);
        var region = car.Pick(t => t.Patch == Patch.Hood && t.I < car.Columns.NoseCorner - 1);
        Vec3 nose = skin.Hood[0][0], back = skin.Hood[0][^1];
        car.HoodInHalves = d.Hood == "hinged" && car.Detail.Opens && d.Scoop == "none" && d.Blower == "none" && d.Shell != "stripped";
        if (!car.HoodInHalves)
        {
            car.AddNode(new("Hood", "Body", new(0, back.Y - 0.02, back.Z)) { Hinge = new(Vec3.Right, -0.95), Part = "hood" });
            CarBuild.Claim(region, "Hood");
            car.Lids.Add(("Hood", region));
            if (car.Detail.Parts > 0) car.HoodJamb = car.CutPanel(region, "Hood", CarBuild.LidDepth);
            return;
        }

        // Two halves that fold up from the middle. The spine between them stays on the body.
        var spine = (nose - back).Unit();
        var jamb = new List<Face>();
        foreach (var (side, part) in new[] { (1, "Hood"), (-1, "Hood_R") })
        {
            var half = region.Where(f => f.Tag.Side == side).ToList();
            car.AddNode(new(part, "Body", back) { Hinge = new(spine, side * 1.1), Part = "hood" });
            CarBuild.Claim(half, part);
            car.Lids.Add((part, half));
            jamb.AddRange(car.CutPanel(half, part, CarBuild.LidDepth));
        }
        car.HoodJamb = [.. jamb.Where(f => f.Corners.Any(v => Math.Abs(car.Mesh.Points[v].X) > 0.02))];
    }

    /// <summary>Whatever closes the back: a trunk lid, a hatch, a tailgate or two doors.</summary>
    public static void CutTail(CarBuild car)
    {
        var d = car.Design;
        if (d.PanelVan) CutBackDoors(car);
        else CutTrunk(car);
        if (d.IsPickup) SinkBed(car);
    }

    /// <summary>The first column of the tail that belongs to the lid below its upper edge: the lamps stay on the body.</summary>
    private static int LampEdge(CarBuild car) => car.Columns.Last - (car.Design.Tails == "tall" ? 3 : 2);

    private static void CutTrunk(CarBuild car)
    {
        var (d, skin) = (car.Design, car.Skin);
        int last = car.Columns.Last, lampEdge = LampEdge(car);
        bool hatch = d.ShortDeck && !d.IsPickup;
        bool OnGate(FaceTag t) => t.Patch == Patch.Band && t.I >= last - 4 && (t.J == 5 || (t.I >= lampEdge && t.J >= 2));
        var region = d.IsPickup ? car.Pick(OnGate)
            : hatch ? car.Pick(t => (t.Patch == Patch.Rear && t.J <= 2) || t.Patch == Patch.Deck || OnGate(t))
            : car.Pick(t => (t.Patch == Patch.Deck && t.I < 4) || (t.Patch == Patch.Band && t.I >= last - 4 && (t.J >= 4 || (t.I >= lampEdge && t.J == 3))));

        var (pivot, hinge) = d.IsPickup ? (skin.Band[last][2], null)
            : hatch ? (skin.Roof[0][^1], new Hinge(Vec3.Right, 1.25))
            : (skin.Deck[0][0], new Hinge(Vec3.Right, 0.95));
        double x = 0;
        if (d.ShortDeck && d.Spare == "tail") // the spare is heavy: the gate swings
        {
            pivot = skin.Band[last - 4][3];
            x = -pivot.X;
            hinge = new(Vec3.Up, 1.7);
        }
        else if (d.ShortDeck && d.Top == "open") (pivot, hinge) = (skin.Band[last][2], new(Vec3.Right, -1.5));

        car.AddNode(new("Trunk", "Body", new(x, pivot.Y - 0.02, pivot.Z)) { Hinge = hinge, Part = d.ShortDeck ? "hatch" : "trunk" });
        CarBuild.ClaimFree(region, "Trunk");
        if (car.Detail.Parts > 0) car.TrunkJamb = car.CutPanel(region, "Trunk", d.ShortDeck ? null : 0.018);
        if (!d.ShortDeck) car.Lids.Add(("Trunk", region));
        car.AddNode(d.ShortDeck ? new("RearWindow", "Trunk", car.Nodes["Trunk"].Pivot) : new("RearWindow", "Body", Vec3.Zero));
    }

    private static void CutBackDoors(CarBuild car)
    {
        int last = car.Columns.Last, lampEdge = LampEdge(car);
        foreach (int side in CarBuild.BothSides)
        {
            char letter = CarBuild.Letter(side);
            string part = "Door_B" + letter;
            var region = car.Pick(t => t.Side == side && (
                (t.Patch == Patch.Rear && t.J <= 2) || t.Patch == Patch.Deck ||
                (t.Patch == Patch.Band && t.I >= last - 4 && (t.J == 5 || (t.I >= lampEdge && t.J >= 2)))));
            var pivot = car.Skin.Band[last - 4][3].OnSide(side);
            car.AddNode(new(part, "Body", pivot) { Hinge = new(Vec3.Up, -side * 1.7), Part = "door" });
            CarBuild.ClaimFree(region, part);
            if (car.Detail.Parts > 0) car.CutPanel(region, part);
            car.AddNode(new("RearWindow_" + letter, part, pivot));
        }
    }

    /// <summary>A pickup's bed: the deck pushed straight down, walls and all.</summary>
    private static void SinkBed(CarBuild car)
    {
        var (d, x) = (car.Design, car.Columns);
        var bed = car.Pick(t => t.Patch == Patch.Deck && t.I < 4 && t.J >= 1 && t.J < x.TailCorner - x.RearPillar - 1);
        car.Inset(bed, 0.012, d.Bed, Material.Trim, Material.Paint);
        CarBuild.Paint(bed, Material.Plastic);
        if (car.Detail.Parts < 2) return;
        foreach (int side in CarBuild.BothSides) // the wheels need room
            car.Box("Body", new(side * (car.Skin.FloorHalfWidth + 0.12), d.BeltRearY - d.Bed + 0.13, car.Skin.Places.RearAxle), 0.34, 0.26, d.WheelRadius * 2 + 0.12, Material.Paint, chamfer: 0.05);
    }

    /// <summary>The inside of the lids that aren't part of the cabin, and the tubs under them.</summary>
    public static void GiveBacks(CarBuild car)
    {
        if (!car.Detail.Opens) return;
        var mesh = car.Mesh;
        foreach (var (part, region) in car.Lids)
        {
            var sum = new OrderedDictionary<int, Vec3>();
            foreach (var f in region)
                for (int i = 0; i < f.Corners.Length; i++) sum[f.Corners[i]] = sum.GetValueOrDefault(f.Corners[i]) + mesh.NormalAt(f, i);
            var behind = sum.ToDictionary(p => p.Key, p => mesh.Loose(mesh.Points[p.Key] - p.Value.Unit() * car.WallDepth));
            foreach (var f in region)
                if (mesh.Add([.. f.Corners.Reverse().Select(v => behind[v])], Material.Underbody, FaceTag.Hidden, f.Normals?.Reverse().Select(n => -n).ToArray()) is { } back)
                    back.Part = part;
        }
    }

    /// <summary>A dark tub hanging from the edge round a lid, down to `floor`. It keeps between the two Z limits, out of the cabin.</summary>
    public static void Tub(CarBuild car, List<Face> jamb, double floor, double minZ, double maxZ)
    {
        var mesh = car.Mesh;
        (int A, int B)[] rim = [.. jamb.Select(f => (f.Corners[3], f.Corners[2]))];
        double middleZ = 0;
        foreach (var (a, _) in rim) middleZ += mesh.Points[a].Z * (1.0 / rim.Length);
        int centre = mesh.Loose(new(0, floor, middleZ));
        double limit = car.Skin.FloorHalfWidth - 0.02;
        var (slim, deep) = car.Design.Fender is not null ? (0.92, 0.05) : (1, 0.03); // a hood that narrows and bends needs its tub further in
        Dictionary<int, int> shelf = [], bottom = [];
        foreach (int v in rim.SelectMany(e => new[] { e.A, e.B }))
        {
            if (shelf.ContainsKey(v)) continue;
            var p = mesh.Points[v];
            double x = Maths.Clamp(p.X * slim, -limit, limit), z = Maths.Clamp(p.Z, minZ, maxZ);
            shelf[v] = mesh.Loose(new(x, Math.Min(p.Y - 0.01, Math.Max(floor, p.Y - deep)), z));
            bottom[v] = mesh.Loose(new(x, Math.Min(floor, p.Y - 0.02), z));
        }
        foreach (var (a, b) in rim)
            foreach (int[] corners in new int[][] { [a, b, shelf[b], shelf[a]], [shelf[a], shelf[b], bottom[b], bottom[a]], [bottom[a], bottom[b], centre] })
                if (mesh.Add(corners, Material.Underbody, FaceTag.Plain) is { } f) f.Part = "Body";
    }
}
