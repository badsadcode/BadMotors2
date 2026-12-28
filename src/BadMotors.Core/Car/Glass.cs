namespace BadMotors.Core;

/// <summary>Windows: cells of the skin with a frame of paint and a rubber or chrome strip round them.</summary>
internal static class Glass
{
    public static void Cut(CarBuild car)
    {
        var (d, x) = (car.Design, car.Columns);
        CarBuild.Paint(car.Pick(t => t.Patch == Patch.Side && t.J == 0), d.PanelVan ? Material.Paint : d.TrimMaterial);
        CarBuild.Paint(car.Pick(t => t.Patch == Patch.Screen && t.J == 0), Material.Trim);
        foreach (int side in CarBuild.BothSides) CutSide(car, side);

        Window(car, car.Pick(t => t.Patch == Patch.Screen && t.J is 1 or 2), d.PillarW * 0.45, "Windshield");
        car.AddFixed("Windshield");
        if (d.PanelVan)
            foreach (int side in CarBuild.BothSides)
                Window(car, car.Pick(t => t.Patch == Patch.Rear && t.Side == side && t.J is 1 or 2), 0.07, $"RearWindow_{CarBuild.Letter(side)}");
        else if (!d.Blind && BigRig.SleeperLength(d) == 0) Window(car, car.Pick(t => t.Patch == Patch.Rear && t.J is 1 or 2), d.Load == "fifth" ? Math.Min(0.16, (d.Height - d.BeltRearY) * 0.27) : d.RearPane ?? d.PillarW * (d.ShortDeck ? 0.9 : 0.6), "RearWindow");
    }

    private static void CutSide(CarBuild car, int side)
    {
        var (d, x, skin) = (car.Design, car.Columns, car.Skin);
        char s = CarBuild.Letter(side);
        // Columns of the house are counted from the windscreen.
        List<Face> Cells(int from, int to) => car.Pick(t => t.Patch == Patch.Side && t.Side == side && t.I >= from - x.Screen && t.I < to - x.Screen && t.J is 1 or 2);

        Window(car, Cells(car.FrontDoorStart, x.MiddlePillar), d.PillarW * 0.62, $"Window_F{s}");
        if (d.PanelVan && d.Glazed)
        {
            Window(car, Cells(x.MiddlePillar, x.DoorEnd), d.PillarW * 1.5, $"Window_R{s}");
            Window(car, Cells(x.DoorEnd, x.RearPillar), d.PillarW * 1.5, $"Window_C{s}");
            car.AddFixed($"Window_R{s}");
        }
        if (!d.PanelVan && (!d.IsPickup || d.HasCrewCab) && !d.Intakes) // behind the front door: the window of the back door, or a coupe's quarter window
            Window(car, Cells(x.MiddlePillar, d.IsCoupe && (d.ShortDeck || d.LongQuarter) ? x.RearPillar : x.DoorEnd), d.PillarW * 0.62, d.IsCoupe ? $"Window_Q{s}" : $"Window_R{s}");

        bool roomInFront = skin.ShoulderZ(x.Screen) - skin.ShoulderZ(x.FrontDoor) > 0.27; // for a small pane ahead of the door
        if (roomInFront && !d.DoorsOverWheels) Window(car, Cells(x.Screen, x.FrontDoor), d.PillarW * 0.6, $"Window_Q{s}");
        double behindDoors = skin.ShoulderZ(x.DoorEnd) - skin.ShoulderZ(x.RearPillar);
        bool lastPane = d.SixLight ? behindDoors > 0.3 : d.ShortDeck && !d.PanelVan && !d.IsCoupe && behindDoors > 0.42;
        if (lastPane && !d.Blind) Window(car, Cells(x.DoorEnd, x.RearPillar), d.QuarterPane ?? d.PillarW * 0.95, $"Window_C{s}");
        car.AddFixed($"Window_C{s}");
        car.AddFixed($"Window_Q{s}");
    }

    private static void Window(CarBuild car, List<Face> cells, double frame, string part)
    {
        if (cells.Count == 0) return;
        bool soft = car.Design.SoftGlass != 0;
        if (car.Detail.Parts > 0)
        {
            car.Inset(cells, frame, 0, Material.Paint);
            car.Inset(cells, soft ? 0.021 : 0.012, car.Detail.Parts > 1 ? 0.007 : 0, soft ? Material.Trim : car.Design.TrimMaterial, Material.Trim);
        }
        CarBuild.Paint(cells, Material.Glass);
        CarBuild.Claim(cells, part);
        if (soft && car.Detail.Parts > 0) RoundCorners(car, cells, part.StartsWith("Window_F") ? "Door_" + part["Window_".Length..] : "Body");
    }

    /// <summary>Rounds a pane off: a small piece of paint with a curved edge over each corner, and the rubber following it.</summary>
    private static void RoundCorners(CarBuild car, List<Face> cells, string host)
    {
        const double outwards = 0.0225; // how far the piece reaches over the rubber, onto the paint
        var mesh = car.Mesh;
        if (Outline(mesh, cells) is not { } loop) return;
        int n = loop.Count, steps = car.Detail.Parts > 1 ? 4 : 2;
        double lift = car.Detail.Parts > 1 ? 0.0095 : 0.003;
        var normal = cells.Aggregate(Vec3.Zero, (sum, f) => sum + mesh.AreaNormal(f)).Unit();
        var tag = new FaceTag(Chart: Chart.Side, Near: cells[0].Tag.Patch);

        // The point on the outline that lies one corner radius away from corner i.
        Vec3 Walk(int i, int way)
        {
            double left = car.Design.SoftGlass;
            var p = loop[i];
            for (int q = 1; q < n; q++)
            {
                var next = loop[(i + way * q + n * q) % n];
                double length = (next - p).Length;
                if (length >= left) return Vec3.Mix(p, next, left / length);
                left -= length;
                p = next;
            }
            return p;
        }

        void Put(int[] corners, Material material)
        {
            if (mesh.Add(corners, material, tag) is not { } f) return;
            if (Vec3.Dot(mesh.AreaNormal(f), normal) < 0) f.Flip();
            f.Part = host;
        }

        for (int i = 0; i < n; i++)
        {
            var corner = loop[i];
            Vec3 before = (loop[(i + n - 1) % n] - corner).Unit(), after = (loop[(i + 1) % n] - corner).Unit();
            if (Vec3.Dot(before, after) < -0.72) continue; // hardly a corner
            Vec3 from = Walk(i, -1), to = Walk(i, 1), u = (from - corner).Unit(), w = (to - corner).Unit(), up = normal * lift;
            Vec3 middle = corner + up + (u + w) * -outwards, start = from + up + w * -outwards, end = to + up + u * -outwards, inwards = (u + w).Unit() * 0.022;
            Vec3[] arc = [.. Enumerable.Range(0, steps + 1).Select(q =>
            {
                double t = (double)q / steps;
                return start * ((1 - t) * (1 - t)) + middle * (2 * t * (1 - t)) + end * (t * t);
            })];
            int hub = mesh.Loose(middle);
            int[] edge = [.. arc.Select(mesh.Loose)], rubber = [.. arc.Select(p => mesh.Loose(p + inwards))];
            for (int q = 0; q < steps; q++)
            {
                Put([hub, edge[q], edge[q + 1]], Material.Paint);
                Put([edge[q], rubber[q], rubber[q + 1], edge[q + 1]], Material.Trim);
            }
        }
    }

    /// <summary>The points round a group of cells in order, or null if they don't form one ring.</summary>
    private static List<Vec3>? Outline(Mesh mesh, List<Face> cells)
    {
        var rim = mesh.Rim(cells);
        var next = new Dictionary<int, int>();
        foreach (var e in rim) next[e.A] = e.B;
        var loop = new List<Vec3>();
        int first = rim[0].A, v = first;
        do
        {
            loop.Add(mesh.Points[v]);
            if (!next.TryGetValue(v, out v)) return null;
        } while (v != first);
        return loop;
    }
}
