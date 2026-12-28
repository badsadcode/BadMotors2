namespace BadMotors.Core;

/// <summary>Doors, hood and trunk lid: regions of the skin, cut free and hung on hinges.</summary>
internal static class Panels
{
    public static void CutDoors(CarBuild car)
    {
        var (skin, x) = (car.Skin, car.Columns);
        foreach (int side in CarBuild.BothSides)
            foreach (var (place, from, to) in new[] { ('F', x.FrontDoor, x.MiddlePillar), ('R', x.MiddlePillar, x.DoorEnd) })
            {
                string name = $"{place}{CarBuild.Letter(side)}", part = "Door_" + name;
                var region = car.Pick(t => t.Side == side && (
                    (t.Patch == Patch.Band && t.I >= from && t.I < to && t.J >= 1) ||
                    (t.Patch == Patch.Side && t.I >= from - x.Screen && t.I < to - x.Screen && t.J <= 2)));
                var edge = skin.Band[from][3]; // the hinge is at the door's foremost edge, or it would swing into the car
                var pivot = new Vec3(edge.X * side - 0.03 * side, edge.Y, edge.Z - 0.01);
                car.AddNode(new(part, "Body", pivot) { Hinge = new(Vec3.Up, -side * 1.15), Part = "door" });
                CarBuild.ClaimFree(region, part);
                if (car.Detail.Parts > 0) car.CutPanel(region, part);
                car.AddNode(new("Window_" + name, part, pivot));
                car.Doors.Add((part, from, to, side));
            }
    }

    public static void CutHood(CarBuild car)
    {
        var (d, skin) = (car.Design, car.Skin);
        var region = car.Pick(t => t.Patch == Patch.Hood && t.I < car.Columns.NoseCorner - 1);
        Vec3 nose = skin.Hood[0][0], back = skin.Hood[0][^1];
        car.HoodInHalves = d.Hood == "hinged" && car.Detail.Opens && d.Scoop == "none";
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

    public static void CutTrunk(CarBuild car)
    {
        int last = car.Columns.Last, lampEdge = last - 2;
        var region = car.Pick(t =>
            (t.Patch == Patch.Deck && t.I < 4) ||
            (t.Patch == Patch.Band && t.I >= last - 4 && (t.J >= 4 || (t.I >= lampEdge && t.J == 3))));
        var front = car.Skin.Deck[0][0];
        car.AddNode(new("Trunk", "Body", new(0, front.Y - 0.02, front.Z)) { Hinge = new(Vec3.Right, 0.95), Part = "trunk" });
        CarBuild.ClaimFree(region, "Trunk");
        if (car.Detail.Parts > 0) car.TrunkJamb = car.CutPanel(region, "Trunk", 0.018);
        car.Lids.Add(("Trunk", region));
        car.AddFixed("RearWindow");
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
            var behind = sum.ToDictionary(p => p.Key, p => mesh.Loose(mesh.Points[p.Key] - p.Value.Unit() * CarBuild.WallDepth));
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
        Dictionary<int, int> shelf = [], bottom = [];
        foreach (int v in rim.SelectMany(e => new[] { e.A, e.B }))
        {
            if (shelf.ContainsKey(v)) continue;
            var p = mesh.Points[v];
            double x = Maths.Clamp(p.X, -limit, limit), z = Maths.Clamp(p.Z, minZ, maxZ);
            shelf[v] = mesh.Loose(new(x, Math.Min(p.Y - 0.01, Math.Max(floor, p.Y - 0.03)), z));
            bottom[v] = mesh.Loose(new(x, Math.Min(floor, p.Y - 0.02), z));
        }
        foreach (var (a, b) in rim)
            foreach (int[] corners in new int[][] { [a, b, shelf[b], shelf[a]], [shelf[a], shelf[b], bottom[b], bottom[a]], [bottom[a], bottom[b], centre] })
                if (mesh.Add(corners, Material.Underbody, FaceTag.Plain) is { } f) f.Part = "Body";
    }
}
