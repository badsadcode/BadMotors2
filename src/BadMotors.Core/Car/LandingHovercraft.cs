namespace BadMotors.Core;

/// <summary>A landing craft on a cushion: an open deck between two rows of engine rooms, a ramp at each end, two big fans behind. It carries a tank.</summary>
internal sealed class LandingHovercraft(BodyKit kit) : HoverKit(kit)
{
    /// <summary>Height of the skirt and of the deck.</summary>
    private const double Skirts = 1.2, Deck = 1.62;
    /// <summary>How much of a room's outer top edge is cut off.</summary>
    private const double Slant = 0.42;

    private double _w, _end, _height;
    /// <summary>The rooms beside the lane: their width, their inner and outer walls, their ends and their roof.</summary>
    private double _roomWidth, _inner, _outer, _roomBack, _roomFront, _roof;
    /// <summary>The fans: their radius, the wall of their ducts, and where the left one is.</summary>
    private double _radius, _wall;
    private Vec3 _fan;

    public Drawn Draw()
    {
        double bulge = Math.Min(0.75, D.Width * 0.055);
        (_w, _end, _height) = (Half - bulge, D.Length / 2 - bulge, Math.Max(D.Height, 5.6));
        Outline hull = new(_w, -_end, _end, (1.5, 1.5), (1.1, 1.1));
        Skirt(hull, Skirts, bulge, 1.2);
        var spots = Outline.Bends(Kit.Car.ByDetail(2, 4, 7), 1);
        (double Off, double Y)[] rows = [(-0.1, Skirts - 0.2), (0, Skirts - 0.06), (0, Deck - 0.12), (0.05, Deck - 0.1), (0.05, Deck - 0.02), (0, Deck)];
        Hull([.. rows.Select(r => hull.Ring(spots, r.Off, r.Y))], i => i < 2 ? Material.Paint : Material.Trim, Material.Underbody, Material.DeckGrey, 30);

        // how it's shared out: a lane in the middle, rooms beside it, fans behind the rooms
        _roomWidth = Maths.Clamp(_w * 0.3, 1.35, 2.1);
        _outer = _w - 0.22;
        _inner = _outer - _roomWidth;
        _radius = Math.Min(Math.Min((_height - 1.0 - Deck - 0.35) / 2, _w * 0.3), 2.0);
        _wall = _radius * 0.1;
        _fan = new(_w - 0.1 - _radius - _wall, Deck + 0.3 + _radius + _wall, -_end + _radius * 0.72 + 0.75);
        (_roomBack, _roomFront) = (_fan.Z + _radius * 0.4 + 0.5, _end - 2.5);
        _roof = Deck + Math.Min(2.15, (_height - Deck) * 0.42);

        double floor = Deck + 0.02, lane = 2 * _inner - 0.3, back = _roomBack + 0.7, front = _end - 1.5;
        Kit.AddSpace(new(Body, new(0, floor, (back + front) / 2), lane, 5, front - back) { Kind = "deck", Doors = ["Ramp_F", "Ramp_R"] });
        foreach (var (side, letter) in Sides)
        {
            DrawRooms(side);
            if (Near) DrawRoomDetails(side, letter);
            DrawThruster(side, letter);
            DrawFan(side, letter);
            Lamp($"Taillight_{letter}", Body, new(side * (_w - 1.3), Deck + 0.14, -_end + 0.16), 0.1, -1, Material.LightTail);
            Lamp($"Headlight_{letter}", Body, new(side * (_inner + 0.3), _roof - 0.32, _roomFront + 0.18), 0.13, 1);
            NavLight(side, new(side * (_outer - Slant * 0.4), _roof - 0.2, _roomFront + 0.02), Body);
        }
        DrawCabin();
        DrawGun();
        DrawRamp(1, 'F', _inner - 0.12, 0.42, 3.9);
        DrawRamp(-1, 'R', Math.Min(_inner - 0.1, _fan.X - _radius - _wall - 0.15), 0.3, 3.3);
        if (Near) DrawDeckMarks();
        return Hovering(Maths.Round(0.24 * D.Length * D.Width) * 1000, 2 * _w,
            new(Maths.Fixed(floor, 3), Maths.Fixed(lane, 3), Maths.Fixed(front, 3), Maths.Fixed(back, 3)) { Height = 9 });
    }

    // ---------------------------------------------------------------- rooms

    /// <summary>A row of rooms. Its front leans back towards the thruster.</summary>
    private void DrawRooms(int side)
    {
        (double X, double Y)[] room = [(side * _inner, Deck - 0.02), (side * _outer, Deck - 0.02), (side * _outer, _roof - 0.6), (side * (_outer - Slant), _roof), (side * _inner, _roof)];
        Kit.FrontPlate(Body, room, _roomBack, _roomFront, Material.Paint);
        double Front(double y) => _roomFront + 0.75 * (1 - (y - Deck) / (_roof - Deck)) + 0.05;
        Kit.Claim(Kit.Car.Mesh.Prism([.. room.Select(p => new Vec3(p.X, p.Y, _roomFront - 0.002))], [.. room.Select(p => new Vec3(p.X, p.Y, Front(p.Y)))], Material.Paint), Body);
    }

    private double AlongRooms(double share) => Maths.Lerp(_roomBack, _roomFront, share);

    private void DrawRoomDetails(int side, char letter)
    {
        // air intakes in the outer wall
        double wall = _roof - 0.6;
        int n = (int)Maths.Clamp(Maths.Round((_roomFront - _roomBack) / 2.6), 3, 7);
        double pitch = (_roomFront - _roomBack) / n;
        for (int i = 0; i < n; i++)
        {
            double z = _roomBack + (i + 0.5) * pitch;
            if (Fine) Kit.Box(Body, new(side * (_outer + 0.005), (Deck + _roof - 0.6) / 2, z - pitch / 2 + 0.04), 0.05, _roof - 0.62 - Deck, 0.07, Material.Paint);
            if (i % 2 != 0 || i >= n - 1) continue;
            Kit.Box(Body, new(side * (_outer + 0.01), Maths.Lerp(Deck, wall, 0.54), z), 0.04, (wall - Deck) * 0.6, pitch * 0.62, Material.Trim);
            if (Fine) foreach (double q in BodyKit.Spread(-1, 1, 5)) Kit.Box(Body, new(side * (_outer + 0.03), Maths.Lerp(Deck, wall, 0.54 + q * 0.27), z), 0.04, 0.04, pitch * 0.6, Material.Paint2);
        }
        DrawDoor($"Door_F{letter}", side, AlongRooms(0.8));
        DrawDoor($"Door_R{letter}", side, AlongRooms(0.22));
        DrawRoofDetails(side);

        // a ladder and a lifebuoy
        double ladder = AlongRooms(0.6);
        if (Fine)
            foreach (double q in BodyKit.Spread(0, 1, 6))
            {
                double y = Maths.Lerp(Deck + 0.25, _roof - 0.05, q), near = side * (_inner - 0.02), far = side * (_inner - 0.08);
                Kit.Tube(Body, [new(near, y, ladder - 0.2), new(far, y, ladder - 0.2), new(far, y, ladder + 0.2), new(near, y, ladder + 0.2)], 0.014, Material.Mechanical, 4);
            }
        Lifebuoy(new(side * (_inner - 0.03), Deck + 1.35, AlongRooms(0.45)), -side);
    }

    /// <summary>A panel over a dark hole in the wall beside the lane. It swings on its front edge.</summary>
    private void DrawDoor(string name, int side, double z)
    {
        const double w = 0.8;
        double x = side * _inner, y = Deck + 0.98, h = Math.Min(1.75, _roof - Deck - 0.15);
        int way = -side;
        Kit.Box(Body, new(x, y, z), 0.03, h, w, Material.Underbody);
        string door = Kit.AddNode(new(name, Body, new(x + way * 0.03, y, z + w / 2)) { Part = "door", Hinge = new(Vec3.Up, way * 1.7) });
        Kit.Box(door, new(x + way * 0.035, y, z), 0.05, h - 0.03, w - 0.03, Material.Paint);
        if (!Fine) return;
        Kit.Box(door, new(x + way * 0.075, y, z - w * 0.36), 0.04, 0.18, 0.05, Material.Trim);
        Kit.Tube(door, [new(x + way * 0.05, y + h * 0.26, z), new(x + way * 0.068, y + h * 0.26, z)], w * 0.2, Material.GlassDark, 12);
    }

    /// <summary>On the roof: air boxes, exhausts, a raft and a rail.</summary>
    private void DrawRoofDetails(int side)
    {
        double x = (_inner + _outer - Slant) / 2, w = _roomWidth - Slant, y = _roof;
        foreach (double share in new[] { 0.12, 0.36 })
        {
            double z = AlongRooms(share);
            Kit.Box(Body, new(side * x, y + 0.2, z), w * 0.8, 0.42, 1.5, Material.Paint, 0.08);
            foreach (int q in CarBuild.BothSides) Kit.Box(Body, new(side * (x + q * w * 0.4), y + 0.22, z), 0.02, 0.26, 1.25, Material.Trim);
            if (!Fine) continue;
            foreach (double q in BodyKit.Spread(-0.62, 0.62, 5))
                foreach (int u in CarBuild.BothSides) Kit.Box(Body, new(side * (x + u * w * 0.41), y + 0.22, z + q), 0.02, 0.26, 0.04, Material.Paint);
        }
        foreach (double share in new[] { 0.22, 0.29 })
        {
            double z = AlongRooms(share);
            Kit.Tube(Body, [new(side * (x + 0.1), y - 0.1, z), new(side * (x + 0.12), y + 0.4, z - 0.02), new(side * (x + 0.32), y + 0.68, z - 0.06), new(side * (_outer + 0.05), y + 0.8, z - 0.1)], [0.21, 0.21, 0.21, 0.19], Material.Mechanical, 12);
            Kit.Tube(Body, [new(side * (_outer + 0.04), y + 0.797, z - 0.099), new(side * (_outer + 0.056), y + 0.803, z - 0.101)], 0.15, Material.Underbody, 12);
        }
        Raft(new(side * x, y, AlongRooms(0.52)), true);
        Guard([.. Posts(AlongRooms(0.45), AlongRooms(0.68), Fine ? 5 : 3).Select(z => new Vec3(side * (_inner + 0.08), y, z))], 0.75, 1, 0.022, Material.Mechanical);
    }

    // ---------------------------------------------------------------- engines

    /// <summary>The thruster on the bow: a bent nozzle that swivels.</summary>
    private void DrawThruster(int side, char letter)
    {
        double x = side * ((_inner + _outer) / 2 - 0.02), z = _end - 1.05;
        Vec3 At(double up, double back = 0) => new(x, Deck + up, z - back);
        string thruster = Kit.AddNode(new($"Thruster_{letter}", Body, At(0)) { Part = "thruster", Joint = new(Vec3.Up, -Math.PI, Math.PI), Cycle = HelmBeats(0.9) });
        Kit.Tube(Body, [At(-0.02), At(0.14)], 0.66, Material.Mechanical, 16);
        Kit.Tube(thruster, [At(0.1), At(0.5), At(0.88, 0.12), At(1.08, 0.42), At(1.1, 0.86)], [0.52, 0.52, 0.52, 0.48, 0.42], Material.Paint2, 14);
        Kit.Tube(thruster, [At(1.1, 0.85), At(1.1, 0.875)], 0.36, Material.Underbody, 14);
    }

    /// <summary>The big fan behind, on its own feet, with two rudders, its shaft and gearbox.</summary>
    private void DrawFan(int side, char letter)
    {
        double r = _radius, length = r * 0.8, x = side * _fan.X, y = _fan.Y, z = _fan.Z, foot = y - r * 0.8;
        Vec3 At(double dz) => new(x, y, z + dz);
        Duct(At(0), r, length, _wall, Material.Paint2);
        foreach (double q in new[] { -0.6, 0.6 }) Kit.Box(Body, new(x + q * r, Maths.Lerp(Deck, foot, 0.5), z), 0.16, foot - Deck + 0.02, length * 0.62, Material.Paint);
        new Airscrew(r * 0.965, 4, r * 0.17, r * 0.34, r * 0.24) { Spinner = Material.Mechanical, Run = 9, Start = 0.4, Lean = !Fine, Tips = Material.Paint2 }.Draw(Kit, $"Propeller_{letter}", At(0.05));
        Kit.Tube(Body, [At(-0.05), At(-length * 0.42), At(-length * 0.62)], [r * 0.16, r * 0.16, r * 0.05], Material.Mechanical, 12);
        int struts = Near ? 6 : 3;
        for (int i = 0; i < struts; i++)
        {
            double a = (double)i / struts * Math.PI * 2 + 0.5;
            Kit.Tube(Body, [At(-length * 0.32), At(-length * 0.32) + new Vec3(Math.Sin(a) * r * 1.03, Math.Cos(a) * r * 1.03, 0)], r * 0.028, Material.Mechanical, 5);
        }
        double behind = z - length / 2 - r * 0.1;
        Rudders($"_{letter}", new(x, y, behind), r, [-0.42, 0.42], r * 0.42);
        foreach (int q in CarBuild.BothSides) Kit.Box(Body, new(x, y + q * r * 0.985, behind), r * 1.0, 0.06, r * 0.12, Material.Mechanical);
        Kit.Tube(Body, [new(x, y, _roomBack - 0.02), At(r * 0.36)], r * 0.07, Material.Mechanical);
        if (y + r * 0.1 > _roof) Kit.Box(Body, new(x, (_roof + y) / 2 + r * 0.06, _roomBack + 0.3), 0.6, y - _roof + r * 0.3, 0.7, Material.Paint, 0.06);
    }

    // ---------------------------------------------------------------- on the roof

    /// <summary>The cabin on the right.</summary>
    private void DrawCabin()
    {
        double w = _roomWidth - Slant * 0.4, length = 2.7, x = -(_inner + w / 2), z = _roomFront - 0.15, sill = _roof + 0.32, top = Math.Min(_roof + 1.55, _height - 0.9);
        Vec3[] Level(double inset, double y, double lean) =>
            [new(x - w / 2 + inset, y, z - length + inset), new(x + w / 2 - inset, y, z - length + inset), new(x + w / 2 - inset, y, z - inset - lean), new(x - w / 2 + inset, y, z - inset - lean)];
        void Tier(string part, Vec3[] a, Vec3[] b, Material material) => Kit.Claim(Kit.Car.Mesh.Prism(a, b, material), part);

        Tier(Body, Level(0, _roof - 0.03, 0), Level(0, sill, 0), Material.Paint);
        Vec3[] foot = Level(0.03, sill, 0), head = Level(0.14, top - 0.14, 0.12);
        Tier(Kit.AddNode(new("Windshield", Body, new(x, sill, z)) { Part = "glass" }), foot, head, Material.GlassDark);
        Tier(Body, Level(0.0, top - 0.14, 0.06), Level(0.1, top, 0.16), Material.Paint);
        for (int i = 0; i < 4; i++)
        {
            Kit.Tube(Body, [foot[i], head[i]], 0.06, Material.Paint, 5);
            int j = (i + 1) % 4;
            if (Near) for (int t = 1; t <= 2; t++) Kit.Tube(Body, [Vec3.Mix(foot[i], foot[j], t / 3.0), Vec3.Mix(head[i], head[j], t / 3.0)], 0.035, Material.Paint, 5);
        }

        double mast = z - length * 0.6, y = _height - 0.38;
        Kit.Tube(Body, [new(x, top - 0.02, mast), new(x, _height - 0.36, mast)], [0.09, 0.06], Material.Mechanical);
        string radar = Kit.AddNode(new("Radar", Body, new(x, y, mast)) { Part = "radar", Spin = Vec3.Up, Run = 1.6 });
        Kit.Tube(radar, [new(x, y - 0.02, mast), new(x, y + 0.22, mast)], 0.12, Material.Mechanical);
        Kit.Box(radar, new(x, y + 0.3, mast), 1.5, 0.16, 0.13, Material.Plate);
        if (!Near) return;
        foreach (double q in new[] { -0.5, 0.5 })
        {
            Kit.Tube(Body, [new(x + q * w * 0.7, top - 0.04, z - length + 0.35), new(x + q * w * 0.72, Math.Min(_height - 0.1, top + 1.1), z - length + 0.2)], [0.02, 0.008], Material.Trim, 4);
            Lamp($"Light_Search_{(q > 0 ? 'L' : 'R')}", Body, new(x + q * w * 0.6, top + 0.1, z - 0.45), 0.1, 1);
        }
        Hatch("Hatch_Cabin", Body, new(x, top - 0.01, z - 1.05), 0.3);
    }

    /// <summary>A lookout with a gun on the left.</summary>
    private void DrawGun()
    {
        double x = (_inner + _outer - Slant) / 2, y = _roof, z = _roomFront - 0.95;
        string turret = Kit.AddNode(new("Turret", Body, new(x, y, z)) { Part = "turret", Joint = new(Vec3.Up, -Math.PI, Math.PI), Cycle = [0, 0.5, 0.5, 0.5, -0.4, -0.4, 0, 0] });
        Kit.Tube(turret, [new(x, y - 0.02, z), new(x, y + 0.12, z)], Math.Min(0.62, (_roomWidth - Slant) / 2), Material.Paint, 16);
        Kit.Tube(turret, [new(x, y + 0.1, z), new(x, y + 0.72, z + 0.16)], 0.05, Material.Mechanical, 7);
        foreach (int side in CarBuild.BothSides) Kit.Box(turret, new(x + side * 0.3, y + 0.64, z + 0.36), 0.42, 0.72, 0.03, Material.Paint);
        Kit.Box(turret, new(x, y + 0.76, z + 0.2), 0.11, 0.17, 0.62, Material.Trim);
        Kit.Tube(turret, [new(x, y + 0.78, z + 0.5), new(x, y + 0.78, z + 1.35)], 0.025, Material.Trim, 7);
        if (Near) Kit.Box(turret, new(x - 0.17, y + 0.7, z + 0.2), 0.2, 0.22, 0.3, Material.Paint2);
    }

    // ---------------------------------------------------------------- deck

    /// <summary>A ramp. Shut, it leans in over the deck; open, it reaches the ground past the skirt.</summary>
    private void DrawRamp(int way, char letter, double half, double lean, double length)
    {
        double c = Math.Cos(lean), s = Math.Sin(lean);
        Vec3 hub = new(0, Deck - 0.02, way * (_end + 0.3));
        Frame leaning = new(Vec3.Right, new(0, c, -way * s), new(0, s, way * c));
        string ramp = Kit.AddNode(new($"Ramp_{letter}", Body, hub) { Part = "ramp", Hinge = new(Vec3.Right, Maths.Fixed(way * (lean + Math.PI / 2 + Math.Asin((hub.Y - 0.05) / length)), 3)) });
        void Put(double x, double along, double out_, double w, double h, double d, Material material) => Kit.Box(ramp, hub with { X = x } + (leaning.Y * along + leaning.Z * out_), w, h, d, material, frame: leaning);

        Kit.Box(Body, new(0, Deck - 0.13, way * (_end + 0.12)), half * 2, 0.22, 0.34, Material.Mechanical);
        Put(0, length / 2, 0, half * 2, length, 0.09, Material.Paint);
        if (!Near) return;
        foreach (double x in Fine ? new[] { -0.96, -0.48, 0, 0.48, 0.96 } : [-0.96, 0.96]) Put(x * half, length / 2, 0.08, 0.12, length * 0.97, 0.08, Material.Paint);
        foreach (double share in Fine ? new[] { 0.3, 0.62, 0.95 } : [0.95]) Put(0, length * share, 0.075, half * 1.95, 0.1, 0.06, Material.Paint);
        if (Fine) foreach (double share in BodyKit.Spread(0.06, 0.94, 9)) Put(0, length * share, -0.055, half * 1.7, 0.05, 0.025, Material.Mechanical);
    }

    /// <summary>Lanes to keep to, and eyes to tie things to.</summary>
    private void DrawDeckMarks()
    {
        double front = _end - 1.2;
        foreach (int side in CarBuild.BothSides) Kit.Box(Body, new(side * (_inner - 0.35), Deck + 0.004, (_roomBack + front) / 2), 0.1, 0.012, front - _roomBack, Material.Paint2);
        if (!Fine) return;
        foreach (double x in new[] { -0.6, 0, 0.6 })
            foreach (double z in BodyKit.Spread(_roomBack, _end - 1.5, 6)) Kit.Box(Body, new(x * _inner, Deck + 0.008, z), 0.2, 0.02, 0.2, Material.Mechanical);
    }
}
