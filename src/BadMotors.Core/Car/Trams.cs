namespace BadMotors.Core;

/// <summary>Everything on rails with rows of seats: two trams, the railbus and the coach.</summary>
internal sealed class Trams(BodyKit kit) : RailKit(kit)
{
    public Drawn Tram()
    {
        const double sill = 0.78, end = 1.17, door = 0.62;
        double half = D.Width / 2, length = D.Length;
        int windows = (int)D.Windows!, doors = windows > 4 ? 3 : 2;
        double pane = (length - end * 2 - doors * door * 2) / windows;
        double[] lean = [0.06, 0, 0, 0.1, 0.16, 0.34, 0.62, 0.8];
        var nose = new EndWall { Cuts = [-1, -0.6, 0.6, 1], Windows = [[0], [1], [2]], Bow = 0.22, Rake = r => lean[r] };
        List<Bay> bays = [new(end - 0.22, BayKind.Window) { Scale = 0.84 }];
        foreach (int n in doors == 3 ? new[] { (windows + 1) / 2, windows / 2 } : [windows])
        {
            bays.AddRange(Bay.Row(2, door * 2, BayKind.Window, BayKind.Door));
            bays.AddRange(Bay.Row(n, n * pane, BayKind.Window));
        }
        bays.AddRange([.. Bay.Row(2, door * 2, BayKind.Window, BayKind.Door), new(end - 0.22, BayKind.Window)]);
        var body = new BayBody(Kit, new()
        {
            Front = length / 2 - 0.22, Profile = Section(half, sill, 1.6, 2.5, 2.66, D.Height), Windows = (2, 3), Bays = bays, Nose = nose, Tail = nose with { Scale = 0.84 },
            Paint = (r, _) => r < 2 ? Material.Paint : r < 4 ? Material.Paint2 : Material.Roof, Lined = true, Inside = Material.Lining, Frame = 0.055,
        });

        double bogie = length * 0.27;
        foreach (var (way, letter) in Ends) Bogie(letter, way * bogie, 1.75);
        foreach (int side in Workshop.BothSides) // skirts between the wheels
            foreach (var (a, b) in new[] { (-bogie + 1.35, bogie - 1.35), (bogie + 1.3, length / 2 - 1.15), (-length / 2 + 1.15, -bogie - 1.3) })
                if (b - a > 0.2) Kit.Slab(Body, (side * (half - 0.09), side * (half - 0.035)), (0.36, sill + 0.02), (a, b), Material.Paint);
        Kit.Box(Body, new(0, 0.6, 0), 1.2, 0.3, length - 1.6, Material.Underbody);
        Underfloor(sill, D.Width - 0.24, bogie * 2 - 2.8);
        DrawBars(length / 2 - 0.02, 0.56);
        foreach (var (way, letter) in Ends)
        {
            Kit.Box(Body, new(0, 0.62, way * (length / 2 - 0.12)), half * 1.5, 0.26, 0.24, Material.Trim, 0.05);
            var at = new Vec3(0, 2.62, way * (length / 2 - 0.3));
            Kit.Box(Kit.AddNode(new($"Sign_{letter}", Body, at) { Part = "sign" }), at, 0.95, 0.26, 0.16, Material.GlassDark, 0.03);
        }
        EndLamps(length / 2 - 0.06, 1.12, 0.6, 0.1);
        Collector(D.Height - 0.02, length * 0.12);
        if (Detail > 0) foreach (double z in new[] { -0.2, 0.32 }) Kit.Box(Body, new(0, D.Height + 0.05, -length * z), 1.1, 0.2, 1.7, Material.Roof, 0.05);
        Seats(sill + 0.045, half, Spread(length / 2 - 2.6, -length / 2 + 2.6, windows), 0.38, 2.5);
        Desk(sill + 0.045, half * 0.7, length / 2 - 0.62, 1);
        return Finish(1500, body.OpenEdges);
    }

    /// <summary>Two axles, a platform at each end and a clerestory along the roof.</summary>
    public Drawn OldTram()
    {
        const double sill = 0.82;
        double half = D.Width / 2, length = D.Length, saloon = length - 1.45 * 2 - 0.4;
        int windows = (int)D.Windows!;
        var nose = new EndWall { Cuts = [-1, -0.36, 0.36, 1], Windows = [[0], [1], [2]], Bow = 0.3, Rake = r => r > 4 ? 0.05 * (r - 4) : 0 };
        var body = new BayBody(Kit, new()
        {
            Front = length / 2 - 0.2, Profile = Section(half, sill, 1.62, 2.44, 2.58, D.Height - 0.24, 0.07), Windows = (3, 4), Nose = nose, Tail = nose with { Scale = 0.88 },
            Bays = [new(0.55, BayKind.Window) { Scale = 0.88 }, new(0.9, BayKind.Door), .. Bay.Row(windows, saloon, BayKind.Window), new(0.9, BayKind.Door), new(0.55, BayKind.Window)],
            Paint = (r, _) => r < 2 ? Material.Paint : r == 2 ? Material.Trim : r < 5 ? Material.Paint2 : Material.Roof, Lined = true, Inside = Material.Lining, Frame = 0.06,
        });
        Kit.Box(Body, new(0, D.Height - 0.2, 0), half * 1.02, 0.24, saloon + 0.7, Material.Paint2, 0.04);
        Kit.Box(Body, new(0, D.Height - 0.05, 0), half * 1.16, 0.08, saloon + 0.9, Material.Roof, 0.035);
        if (Fine)
            foreach (int side in Workshop.BothSides)
                foreach (double z in Spread(saloon / 2 + 0.2, -saloon / 2 - 0.2, windows + 1)) Kit.Box(Body, new(side * half * 0.515, D.Height - 0.18, z), 0.02, 0.12, 0.5, Material.GlassDark);

        TwoAxles(3.0);
        Kit.Box(Body, new(0, 0.66, 0), 1.7, 0.2, length - 1.6, Material.Underbody);
        Underfloor(sill, D.Width, 1.7);
        foreach (int side in Workshop.BothSides)
        {
            foreach (var (way, _) in Ends) Step(side * (half - 0.06), 0.46, way * (length / 2 - 1.2), 0.8);
            if (Detail > 0) Kit.Box(Body, new(side * (half - 0.1), 0.42, 0), 0.04, 0.26, 4.6, Material.Trim);
        }
        DrawBars(length / 2 + 0.06, 0.62);
        foreach (var (way, letter) in Ends)
        {
            RoundLamp.Draw(Kit, $"Headlight_{letter}", new(0, 1.24, way * (length / 2 + 0.1)), 0.13, way);
            if (Detail == 0) continue;
            TailLamp(letter.ToString(), new(0.62, 1.05, way * (length / 2 - 0.02)), 0.05, way);
            Kit.Tube(Body, [new(-half * 0.72, 0.62, way * (length / 2 + 0.02)), new(0, 0.3, way * (length / 2 + 0.24)), new(half * 0.72, 0.62, way * (length / 2 + 0.02))], 0.025, Material.Trim, 5);
        }
        Collector(D.Height - 0.02, 0);
        Seats(sill + 0.045, half, Spread(saloon / 2 - 0.2, -saloon / 2 + 0.2, windows), 0.3);
        Desk(sill + 0.045, half * 0.5, length / 2 - 0.42, 1, "_F");
        return Finish(1250, body.OpenEdges);
    }

    public Drawn RailBus()
    {
        const double sill = 1.0;
        double half = D.Width / 2, length = D.Length;
        int windows = (int)D.Windows!, ahead = (windows + 1) / 2, behind = windows - ahead;
        double pane = (length - 0.7 - 2 * 0.95 - 1.4) / windows;
        double[] lean = [0.04, 0, 0.02, 0.24, 0.3, 0.42, 0.58, 0.7];
        var nose = new EndWall { Cuts = [-1, -0.5, 0.5, 1], Windows = [[0], [1], [2]], Bow = 0.24, Rake = r => lean[r] };
        var body = new BayBody(Kit, new()
        {
            Front = length / 2 - 0.35, Profile = Section(half, sill, 1.86, 2.62, 2.76, D.Height), Windows = (2, 3), Nose = nose, Tail = nose with { Scale = 0.9 },
            Bays = [new(0.95, BayKind.Window) { Scale = 0.9 }, .. Bay.Row(ahead, ahead * pane, BayKind.Window), .. Bay.Row(2, 1.4, BayKind.Door), .. Bay.Row(behind, behind * pane, BayKind.Window), new(0.95, BayKind.Window)],
            Paint = (r, _) => r < 2 ? Material.Paint : r < 4 ? Material.Paint2 : Material.Roof, Lined = true, Inside = Material.Lining, Frame = 0.06,
        });
        TwoAxles(length * 0.48);
        Kit.Box(Body, new(0, 0.84, 0), 1.9, 0.24, length - 1.4, Material.Underbody);
        Underfloor(sill, D.Width, length * 0.48 - 1.6);
        Buffers(length / 2 - 0.34, 1.0);
        foreach (var (way, _) in Ends) Kit.Box(Body, new(0, 0.94, way * (length / 2 - 0.36)), D.Width * 0.86, 0.3, 0.16, Material.Trim);
        EndLamps(length / 2 - 0.16, 1.5, 0.78, 0.1);
        foreach (int side in Workshop.BothSides) Step(side * (half - 0.08), 0.56, 0, 1.3);
        if (Detail > 0) foreach (double z in new[] { -2.2, 2.2 }) Kit.Box(Body, new(0, D.Height + 0.02, z), 0.9, 0.14, 1.3, Material.Roof, 0.04);
        Seats(sill + 0.045, half, [.. Spread(length / 2 - 1.5, 0.9, ahead), .. Spread(-0.9, -length / 2 + 1.5, behind)], 0.32);
        Desk(sill + 0.045, half * 0.7, length / 2 - 0.85, 1, "_F");
        Desk(sill + 0.045, half * 0.7, -length / 2 + 0.85, -1, "_R");
        return Finish(1300, body.OpenEdges);
    }

    public Drawn Coach()
    {
        const double sill = 1.12;
        double half = D.Width / 2, length = D.Length;
        int windows = (int)D.Windows!;
        double pitch = (length - 3.2) / windows;
        var body = new BayBody(Kit, new()
        {
            Front = length / 2, Profile = Section(half, sill, 2.06, 2.98, 3.34, D.Height), Windows = (2, 3), Doors = BayDoors.Hinged,
            Bays =
            [
                new(0.35), new(0.78, BayKind.Door), new(0.47),
                .. Enumerable.Range(0, windows).SelectMany(_ => new Bay[] { new(pitch * 0.12), new(pitch * 0.76, BayKind.Window), new(pitch * 0.12) }),
                new(0.47), new(0.78, BayKind.Door), new(0.35),
            ],
            Paint = (r, _) => r < 4 ? Material.Paint : Material.Roof, Lined = true, Inside = Material.Lining, Frame = 0.05,
        });
        foreach (var (way, letter) in Ends)
        {
            string gangway = Kit.AddNode(new($"Gangway_{letter}", Body, new(0, 1.2, way * length / 2)) { Part = "gangway" });
            Kit.Box(gangway, new(0, 2.16, way * (length / 2 + 0.17)), 1.1, 2.1, 0.34, Material.Rubber, 0.12);
            Kit.Box(Body, new(0, 2.12, way * (length / 2 + 0.345)), 0.78, 1.84, 0.02, Material.Trim);
            foreach (int side in Workshop.BothSides)
            {
                Step(side * (half - 0.12), 0.62, way * (length / 2 - 0.74), 0.7);
                if (Detail > 0) TailLamp($"{letter}{Workshop.Letter(side)}", new(side * 1.1, 1.62, way * (length / 2 + 0.03)), 0.06, way);
            }
        }
        if (Detail > 0) foreach (double z in Spread(length / 2 - 2, -length / 2 + 2, Math.Max(2, (int)Maths.Round(windows / 2.0)))) Kit.Box(Body, new(0, D.Height + 0.02, z), 0.34, 0.14, 0.42, Material.Roof, 0.04);
        foreach (var (way, letter) in Ends) Bogie(letter, way * (length / 2 - 2.9), 2.3);
        Kit.Box(Body, new(0, 1.0, 0), 2.0, 0.24, length - 0.3, Material.Underbody);
        Underfloor(sill, D.Width, length - 5.8 - 4.2);
        Buffers(length / 2 - 0.06);
        Seats(sill + 0.045, half, Spread(length / 2 - 1.7, -length / 2 + 1.7, windows), 0.32);
        return Finish(1750, body.OpenEdges);
    }
}
