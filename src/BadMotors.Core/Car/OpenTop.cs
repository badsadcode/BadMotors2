namespace BadMotors.Core;

/// <summary>
/// Open cars: the roof comes off, raw edges get a rail, and something has to lie behind the seats.
/// A targa keeps everything behind its doors, held up by a broad hoop.
/// </summary>
internal static class OpenTop
{
    // ---------------------------------------------------------------- taking the roof off

    /// <summary>Removes the house except the windscreen, together with its lining.</summary>
    public static void TakeOff(CarBuild car)
    {
        var x = car.Columns;
        int? upTo = car.Design.Top == "targa" ? x.MiddlePillar - x.Screen : null;
        bool Gone(Face f) => f.Tag.ColourPatch switch
        {
            // A small piece round a window has no place of its own in the house. On a targa it stays: the hoop covers it.
            Patch.Roof => upTo is not { } last || (f.Tag.Patch == Patch.Roof && f.Tag.J < last),
            Patch.Side => upTo is not { } last || (f.Tag.Patch == Patch.Side && f.Tag.I < last),
            Patch.Rear => upTo is null,
            _ => false,
        };
        var inside = car.Lining.Faces.Where(f => f.Source is not null && Gone(f.Source)).Select(f => f.Face).ToHashSet();
        car.Mesh.Faces.RemoveAll(f => Gone(f) || inside.Contains(f));
        car.Skin.Faces.RemoveAll(Gone);
        car.Lining.Faces.RemoveAll(f => inside.Contains(f.Face));
        car.OpenEdge = [.. car.Skin.Band[x.Screen..((upTo is null ? x.RearPillar : x.MiddlePillar) + 1)].SelectMany(c => CarBuild.BothSides.Select(side => car.Mesh.Weld(c[6].OnSide(side))))];
    }

    // ---------------------------------------------------------------- rails

    /// <summary>A whole line across the car, from left to right, made from its left half that starts in the middle.</summary>
    private static Vec3[] AcrossBack(IReadOnlyList<Vec3> half) => [.. half.Reverse(), .. half.Skip(1).Select(p => p.OnSide(-1))];

    public static void Rails(CarBuild car, string tailPart)
    {
        var (d, skin, x) = (car.Design, car.Skin, car.Columns);
        bool targa = d.Top == "targa";
        int segments = car.ByDetail(3, 4, targa ? 5 : 6);
        const double r = 0.02;
        foreach (int side in CarBuild.BothSides)
        {
            var spans = new List<(int From, int To, string Part)> { (x.Screen, x.FrontDoor, "Body") };
            int end = x.FrontDoor;
            foreach (var door in car.Doors.Where(q => q.Side == side && (!targa || q.To <= x.MiddlePillar)))
            {
                spans.Add((door.From, door.To, door.Part));
                end = door.To;
            }
            if (!targa) spans.Add((end, x.RearPillar, "Body"));
            if (car.Detail.Parts > 0)
                foreach (var (from, to, part) in spans.Where(s => s.To > s.From))
                    car.Tube(part, [.. skin.Band[from..(to + 1)].Select(c => (c[6] with { X = Math.Max(0, c[6].X - 0.011) }).OnSide(side))], r, Material.Trim, segments);
        }
        Vec3[] Thin(Vec3[] line) => car.Detail.Parts > 1 ? line : [.. line.Where((_, i) => i % 2 == 0 || i == line.Length - 1)];
        Vec3[] foot = [.. skin.Deck.Select(q => q[0])];
        if (!targa) car.Tube(tailPart, AcrossBack(foot), r, Material.Trim, segments);
        Vec3[] frame = Thin(skin.House[0]);
        foreach (int side in CarBuild.BothSides) car.Tube("Body", [.. frame.Select(p => p.OnSide(side))], 0.024, Material.Paint, segments);
        car.Tube("Body", Thin(AcrossBack([.. skin.Roof.Select(q => q[0])])), 0.024, Material.Paint, segments);
        if (!targa && d.Rollbar && car.Detail.Parts > 0) Rollbar(car, foot[0].Z, segments);
    }

    private static void Rollbar(CarBuild car, double footZ, int segments)
    {
        var (d, skin, x) = (car.Design, car.Skin, car.Columns);
        double z = Math.Min(skin.ShoulderZ(x.MiddlePillar) - 0.05, skin.ShoulderZ(x.FrontDoor) - 1.25), w = Math.Min(skin.FloorHalfWidth, d.Width / 2 - 0.16);
        double low = skin.FloorY, high = d.Height - 0.06;
        string part = car.AddNode(new("Rollbar", "Body", new(0, low, z)) { Part = "cage" });
        car.Tube(part, [new(w, low, z), new(w, high - 0.16, z), new(w - 0.05, high - 0.04, z), new(w - 0.17, high, z), new(-w + 0.17, high, z), new(-w + 0.05, high - 0.04, z), new(-w, high - 0.16, z), new(-w, low, z)], 0.026, Material.Trim, segments);
        var header = skin.Roof[^1][0];
        foreach (int side in CarBuild.BothSides)
        {
            car.Tube(part, [new(side * (w - 0.12), high - 0.01, z), new(side * Math.Min(w - 0.1, header.X - 0.06), header.Y - 0.03, header.Z - 0.02)], 0.022, Material.Trim, segments);
            car.Tube(part, [new(side * (w - 0.02), high - 0.08, z), new(side * (w - 0.02), skin.Band[x.RearPillar][6].Y - 0.12, Math.Max(footZ + 0.1, z - 0.95))], 0.022, Material.Trim, segments);
        }
    }

    // ---------------------------------------------------------------- behind the seats

    /// <summary>Where a line of points ordered from front to back passes a place along the car.</summary>
    private static Vec3 AtZ(Vec3[] line, double z)
    {
        for (int i = 0; i + 1 < line.Length; i++)
        {
            Vec3 a = line[i], b = line[i + 1];
            if ((a.Z - z) * (b.Z - z) <= 0 && a.Z != b.Z) return Vec3.Mix(a, b, (a.Z - z) / (a.Z - b.Z));
        }
        return z > line[0].Z ? line[0] : line[^1];
    }

    /// <summary>
    /// The panel between the last seats and the trunk lid: a painted lid, the cloth roof folded down, or humps behind the heads with a hoop in front of each.
    /// </summary>
    /// <param name="seatZ">Where the last row of seats stands.</param>
    /// <param name="seatX">How far the seats are off the middle.</param>
    public static void Cover(CarBuild car, double seatZ, double seatX)
    {
        var (d, skin, x) = (car.Design, car.Skin, car.Columns);
        if (d.Cover == "none") return;
        Vec3[] belt = [.. skin.Band[x.Screen..(x.RearPillar + 1)].Select(c => c[6])], foot = [.. skin.Deck.Select(q => q[0])];
        var corner = foot[^1];
        bool humps = d.Cover == "humps", cloth = d.Cover == "cloth", fine = car.Detail.Parts > 1, far = car.Detail.Parts == 0;
        double front = Math.Min(seatZ - 0.5, belt[0].Z - 0.5);
        if (front - corner.Z < 0.1) return; // the seats reach the lid already

        // Across: 0 is the middle, 1 the edge. Along: 0 is at the seats, 1 at the lid.
        double[] across = far ? [0, 1]
            : humps ? fine ? [0, 0.16, 0.26, 0.36, 0.46, 0.56, 0.66, 0.76, 0.88, 1] : [0, 0.2, 0.46, 0.72, 1]
            : fine ? [0, 0.35, 0.7, 0.92, 1] : [0, 0.7, 1];
        double[] along = far ? [0, 1]
            : cloth ? fine ? [0, 0.08, 0.26, 0.33, 0.4, 0.58, 0.64, 0.7, 0.88, 1] : [0, 0.12, 0.8, 1]
            : humps ? fine ? [0, 0.12, 0.3, 0.5, 0.75, 1] : [0, 0.3, 1] : [0, 0.5, 1];
        double[] folds = fine ? [0.02, 0.085, 0.1, 0.055, 0.095, 0.09, 0.05, 0.08, 0.05, 0.006] : [0.03, 0.09, 0.07, 0.006]; // three folds, one behind the other
        double crown = foot[0].Y - corner.Y, headX = Maths.Clamp(seatX / Math.Max(0.3, AtZ(belt, front).X), 0.35, 0.6);

        double FootZ(double at)
        {
            for (int i = 0; i + 1 < foot.Length; i++)
                if (at <= foot[i + 1].X) return Maths.Lerp(foot[i].Z, foot[i + 1].Z, (at - foot[i].X) / Math.Max(1e-6, foot[i + 1].X - foot[i].X));
            return corner.Z;
        }
        static double Bell(double t) => Math.Abs(t) < 1 ? Math.Pow(Math.Cos(t * Math.PI / 2), 2) : 0;
        double Lift(double u, double v, int j) => far ? 0
            : cloth ? folds[j] * (1 - Math.Pow(u, 8))
            : humps ? 0.1 * Bell((u - headX) / 0.27) * Math.Pow(1 - v, 0.8) * (1 + 0.6 * v) : 0;
        Vec3 At(double u, double v, int j)
        {
            var edge = AtZ(belt, Maths.Lerp(front, corner.Z, v));
            double at = (edge.X - 0.012) * u;
            return new(at, edge.Y + 0.004 + crown * (1 - u * u) * v + Lift(u, v, j), Maths.Lerp(front, FootZ(at), v));
        }

        var rows = along.Select((v, j) => across.Select(u => At(u, v, j)).ToArray()).ToList();
        rows.Insert(0, [.. rows[0].Select(p => new Vec3(p.X * 0.97, Math.Min(p.Y, corner.Y) - 0.16, p.Z - 0.03))]); // it turns down behind the seats, so nobody looks under it
        int[][] whole = [.. rows.Select(r => r.Reverse().Select(p => p.OnSide(-1)).Concat(r.Skip(1)).Select(car.Mesh.Loose).ToArray())];
        var made = new List<Face>();
        for (int j = 0; j + 1 < whole.Length; j++)
            for (int i = 0; i + 1 < whole[j].Length; i++)
            {
                var material = cloth ? Material.Canvas : j > 0 ? Material.Paint : Material.Interior;
                if (car.AddFacing([whole[j][i], whole[j][i + 1], whole[j + 1][i + 1], whole[j + 1][i]], material, j > 0 ? Vec3.Up : Vec3.Ahead) is { } f) made.Add(f);
            }
        car.Mesh.Shade(made, cloth ? 60 : 32);
        CarBuild.Claim(made, "Body");
        if (humps && !far) HeadHoops(car, AtZ(belt, front), headX, front);
    }

    /// <summary>A hoop for each head.</summary>
    private static void HeadHoops(CarBuild car, Vec3 edge, double headX, double front)
    {
        const double w = 0.15;
        double x = edge.X * headX, y = edge.Y - 0.02, z = front + 0.03, top = Math.Min(car.Design.Height - 0.05, y + 0.24);
        foreach (int side in CarBuild.BothSides)
            car.Tube("Body", [.. new[] { (-w, y - 0.12), (-w, top - 0.09), (-w * 0.72, top - 0.02), (-w * 0.3, top), (w * 0.3, top), (w * 0.72, top - 0.02), (w, top - 0.09), (w, y - 0.12) }
                .Select(p => new Vec3(x * side + p.Item1, p.Item2, z))], 0.017, car.Design.TrimMaterial, car.Detail.Parts > 1 ? 7 : 4);
    }

    /// <summary>The hoop that stays when a targa's roof panel comes off: a broad band over the cut edge, from one shoulder to the other.</summary>
    public static void Hoop(CarBuild car)
    {
        var (d, skin) = (car.Design, car.Skin);
        int column = car.Columns.MiddlePillar - car.Columns.Screen;
        Vec3[] all = [.. skin.House[column][..5], .. skin.Roof.Select(q => q[column]).Reverse().Skip(1)];
        Vec3[] half = car.Detail.Parts > 1 ? all : [.. all.Where((_, i) => i % 2 == 0 || i == all.Length - 1)];
        Vec3[] path = [.. half, .. half.Reverse().Skip(1).Select(p => p.OnSide(-1))];
        int n = path.Length;
        double w = car.Detail.Parts > 0 ? 0.055 : 0.04;
        Vec3[] outwards = [.. path.Select((p, i) =>
        {
            var along = path[Math.Min(n - 1, i + 1)] - path[Math.Max(0, i - 1)];
            var q = new Vec3(along.Y, -along.X, 0).Unit();
            return Vec3.Dot(q, new(p.X, p.Y - d.CowlY, 0)) < 0 ? q * -1 : q;
        })];
        (double Out, double Z)[] profile = [(-0.034, w), (0.009, w), (0.009, -w), (-0.034, -w)];
        int[][] rings = [.. path.Select((p, i) => profile.Select(q => car.Mesh.Loose(p + (outwards[i] * q.Out + new Vec3(0, 0, q.Z)))).ToArray())];
        var made = new List<Face>();
        for (int i = 0; i + 1 < n; i++)
            for (int k = 0; k < (car.Detail.Parts > 0 ? 4 : 3); k++) // from far away nobody sees its underside
            {
                int next = (k + 1) % profile.Length;
                double middleOut = Maths.Lerp(profile[k].Out, profile[next].Out, 0.5), middleZ = Maths.Lerp(profile[k].Z, profile[next].Z, 0.5);
                if (car.AddFacing([rings[i][k], rings[i + 1][k], rings[i + 1][next], rings[i][next]], d.Trim == "Chrome" ? Material.Chrome : Material.Rim, outwards[i] * (middleOut + 0.012) + new Vec3(0, 0, middleZ)) is { } f) made.Add(f);
            }
        car.Mesh.Shade(made, 40);
        CarBuild.Claim(made, "Body");
    }

    /// <summary>From further away there's no lining and no furniture, and one would look through an open car at the road: a plain tub with block seats fills the hole.</summary>
    public static void Tub(CarBuild car, double rearZ, double frontZ, double seatX)
    {
        var (d, skin, x, places) = (car.Design, car.Skin, car.Columns, car.Skin.Places);
        bool targa = d.Top == "targa", near = car.Detail.Parts > 0;
        Vec3[] belt = [.. skin.Band[x.Screen..((targa ? x.MiddlePillar : x.RearPillar) + 1)].Select(c => c[6])];
        double front = belt[0].Z - 0.02, back = belt[^1].Z - (targa ? 0.5 : -0.01), floor = skin.FloorY + 0.04, reach = d.WheelRadius + d.ArchGap + 0.06;
        var stops = new List<double> { front, back };
        foreach (double wheel in new[] { places.FrontAxle, places.RearAxle })
            foreach (double z in near ? new[] { wheel + reach, wheel + reach + 0.02, wheel - reach, wheel - reach - 0.02 } : [wheel + reach, wheel - reach])
                if (z < front - 0.05 && z > back + 0.05) stops.Add(z);
        bool OverWheel(double z) => Math.Abs(z - places.FrontAxle) < reach + 0.01 || Math.Abs(z - places.RearAxle) < reach + 0.01;
        double slim = d.Fender is not null ? 0.05 : 0;
        Vec3[][] rows = [.. stops.OrderByDescending(z => z).Select(z =>
        {
            var edge = AtZ(belt, z);
            double wall = OverWheel(z) && d.Fender is null ? Math.Min(skin.FloorHalfWidth - 0.02, edge.X - 0.05) : edge.X - 0.05 - slim;
            return new[] { new Vec3(edge.X - 0.012, edge.Y - 0.01, z), new(wall, edge.Y - 0.1, z), new(wall, floor, z) };
        })];

        var made = new List<Face>();
        void Put(IEnumerable<Vec3> corners, Vec3 towards) { if (car.AddFacing(corners, Material.Interior, towards) is { } f) made.Add(f); }
        for (int j = 0; j + 1 < rows.Length; j++)
        {
            Vec3[] a = rows[j], b = rows[j + 1];
            foreach (int side in CarBuild.BothSides)
                foreach (int r in new[] { 0, 1 }) Put(new[] { a[r], a[r + 1], b[r + 1], b[r] }.Select(p => p.OnSide(side)), new(-side, 0.2, 0));
            Put([a[2], b[2], b[2].OnSide(-1), a[2].OnSide(-1)], Vec3.Up);
        }
        foreach (var (row, way) in new[] { (rows[0], -1), (rows[^1], 1) }) Put([.. row, .. row.Reverse().Select(p => p.OnSide(-1))], new(0, 0, way));
        Vec3[] all = [.. skin.Hood.Select(q => q[^1])], cowl = [.. all.Where((_, i) => near || i % 2 == 0 || i == all.Length - 1)]; // the foot of the screen bows forward: a shelf reaches out to it
        for (int i = 0; i + 1 < cowl.Length; i++)
            foreach (int side in CarBuild.BothSides)
            {
                Vec3 Raised(Vec3 c) => new(c.X * side, c.Y - 0.012, c.Z);
                Vec3 p = Raised(cowl[i]), q = Raised(cowl[i + 1]);
                Vec3 Low(Vec3 c) => new(c.X * 0.985, rows[0][0].Y, front);
                Put([p, q, Low(q), Low(p)], Vec3.Up);
            }
        CarBuild.Claim(made, "Body");

        double y = floor + 0.22, height = Math.Min(0.56, d.Height - y - 0.28);
        void Seat(double at, double z, double width)
        {
            if (near) car.Box("Body", new(at, y, z), width, 0.16, 0.5, d.SeatMaterial);
            car.Box("Body", new(at, y + height / 2, z - 0.3), width, height, 0.12, d.SeatMaterial);
        }
        foreach (int side in CarBuild.BothSides) Seat(side * seatX, frontZ, 0.46);
        if (d.Seats > 2 && d.Top == "open" && frontZ - rearZ > 0.4) Seat(0, rearZ, Math.Min(seatX * 3.4, skin.FloorHalfWidth * 2 - 0.1));
    }
}
