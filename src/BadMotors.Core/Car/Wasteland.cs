namespace BadMotors.Core;

/// <summary>
/// After the end of the world: what people weld, bolt and tie to a car when nobody sells parts any more.
/// Every piece is an option that works on any car or truck; the Wasteland job and some characters switch them on. The big wheels are in <see cref="Suspension"/>.
/// </summary>
internal sealed class Wasteland
{
    private readonly CarBuild _car;
    private readonly CarDesign _d;
    private readonly BodySkin _skin;
    private readonly BandColumns _x;
    private readonly BodyPlaces _z;
    private readonly bool _fine;
    /// <summary>Sides of an ordinary tube.</summary>
    private readonly int _round;

    private Wasteland(CarBuild car)
    {
        (_car, _d, _skin, _x, _z) = (car, car.Design, car.Skin, car.Columns, car.Skin.Places);
        _fine = car.Detail.Parts > 1;
        _round = _fine ? 7 : 4;
    }

    private bool IsRoofless => _d.IsOpen;

    public static void Fit(CarBuild car)
    {
        var d = car.Design;
        var w = new Wasteland(car);
        bool plates = d.Armour is "plates" or "full", cage = d.Armour is "cage" or "full";
        if (d.Ram != "none") w.Ram(d.Ram == "spiked");
        if (car.Detail.Parts == 0)
        {
            if (d.Armour != "none") w.FlankPlates(far: true);
            return;
        }
        if (plates)
        {
            w.FlankPlates(far: false);
            w.WindowBars();
            w.ScreenGuard();
        }
        if (cage && !w.IsRoofless) w.Cage();
        if (d.Spikes != "none") w.Spikes();
        if (d.Blower != "none" && !d.RearEngine) w.Blower();
        if (d.Pipes != "none" && !d.IsTruck)
            foreach (int side in CarBuild.BothSides) w.SidePipes(side);
        if (d.Topper == "harpoon" && (d.Top == "hard" || d.IsPickup)) w.Harpoon();
        if (d.Topper == "loot" && d.Top == "hard") w.Loot();
        if (d.Aerials != "none")
            foreach (int side in CarBuild.BothSides) w.Aerial(side);
    }

    /// <summary>What's gone: glass, hood, lamps, mirrors, back bumper. Far away the holes are just dark.</summary>
    public static void Strip(CarBuild car)
    {
        bool opens = car.Detail.Opens;
        var gone = new HashSet<string> { "Mirror_L", "Mirror_R" };
        if (opens) gone.Add("Hood");
        if (!car.MouldedBumper)
        {
            gone.Add("Bumper_Rear");
            if (car.Design.Ram != "none") gone.Add("Bumper_Front");
        }
        car.Mesh.Faces.RemoveAll(f => (f.Part is not null && gone.Contains(f.Part)) || (opens && f.Material == Material.Glass) || f.Material == Material.Plate);
        foreach (var f in car.Mesh.Faces)
        {
            if (f.Material is Material.LightHead or Material.LightTail or Material.LightIndicator or Material.LightReverse) f.Material = Material.LensDead;
            if (!opens && (f.Material == Material.Glass || f.Part == "Hood")) f.Material = Material.Trim;
        }
    }

    // ---------------------------------------------------------------- helpers

    private string Kit(string name) => _car.AddNode(new("Kit_" + name, "Body", Vec3.Zero) { Part = "kit" });

    private string Door(int side) => _car.Nodes.ContainsKey($"Door_F{CarBuild.Letter(side)}") ? $"Door_F{CarBuild.Letter(side)}" : "Body";

    private void Spike(Vec3 foot, Vec3 way, double length, string part, double radius, Material material = Material.Scrap) =>
        _car.Tube(part, [foot, foot + way.Unit() * length], [radius, 0.003], material, _fine ? 6 : 4);

    /// <summary>A solid between two outlines.</summary>
    private void Between(Vec3[] a, Vec3[] b, Material material, string part) => CarBuild.Claim(_car.Mesh.Prism(a, b, material), part);

    // ---------------------------------------------------------------- ram and armour

    /// <summary>A welded plough on two stout arms: two plates that meet in a prow.</summary>
    private void Ram(bool spiked)
    {
        const double tip = 0.2, thick = 0.03, lean = 0.07;
        string part = Kit("Ram");
        double w = _d.Width * 0.47, low = _d.Clearance + 0.02, high = Math.Max(low + 0.24, _d.LampBottom - 0.03), middle = (low + high) / 2, z = _z.Nose + 0.1;
        foreach (int side in CarBuild.BothSides)
        {
            Vec3[] Plate(double o) => [new(0, low, z + tip + lean + o), new(side * w, low, z - 0.06 + lean + o), new(side * w * 0.96, high, z - 0.06 + o), new(0, high, z + tip + o)];
            Between(Plate(0), Plate(-thick), Material.Scrap, part);
            if (_car.Detail.Parts > 0)
            {
                _car.Tube(part, [new(side * w * 0.52, middle, z + 0.03), new(side * w * 0.46, middle, z - 0.55)], 0.045, Material.Mechanical, _round);
                _car.Tube(part, [new(0, high, z + tip - 0.01), new(side * w * 0.97, high, z - 0.07)], 0.032, Material.Mechanical, _round);
            }
            if (_fine)
                foreach (double t in new[] { 0.3, 0.62, 0.92 })
                    _car.Box(part, Vec3.Mix(new(0, middle, z + tip + lean / 2 + 0.012), new(side * w * 0.98, middle, z - 0.06 + lean / 2 + 0.012), t), 0.035, (high - low) * 0.92, 0.025, Material.Mechanical);
            if (!spiked || _car.Detail.Parts == 0) continue;
            foreach (double t in _fine ? new[] { 0.08, 0.36, 0.64, 0.92 } : [0.2, 0.8])
                Spike(Vec3.Mix(new(0, high - 0.09, z + tip + 0.01), new(side * w * 0.97, high - 0.09, z - 0.05), t), new(side * 0.28, 0.05, 1), 0.24, part, 0.032);
        }
    }

    private void FlankPlates(bool far)
    {
        foreach (int side in CarBuild.BothSides)
        {
            bool left = side > 0;
            Sheet(side, _x.FrontDoor + 0.12, _x.MiddlePillar - 0.12, 1.5, 4.5, far ? "Body" : Door(side), Material.Scrap, 0.016, left ? (0, 0.35, 0, -0.5) : (0.3, 0, -0.35, 0.1));
            if (far || _d.IsTruck || _d.IsPickup) continue;
            double from = _x.MiddlePillar + 0.15, to = _x.DoorEnd - 0.1;
            if (to - from <= 0.8) continue;
            string rear = $"Door_R{CarBuild.Letter(side)}";
            Sheet(side, from, to, 1.7, 4.7, _d.Doors == 4 && !_d.PanelVan && _car.Nodes.ContainsKey(rear) ? rear : "Body", left ? Material.Mechanical : Material.Scrap, 0.02, left ? (0.2, 0, 0, -0.3) : (0, 0.4, -0.2, 0));
        }
    }

    /// <summary>A plate that follows the flank. `cut` moves its corners up or down by so many rows, because nobody measured.</summary>
    private void Sheet(int side, double fromColumn, double toColumn, double fromRow, double toRow, string part, Material material, double stand, (double A, double B, double C, double D) cut)
    {
        const int columns = 3, rows = 2;
        SurfacePoint On(double u, double v)
        {
            double slip = Maths.Lerp(Maths.Lerp(cut.A, cut.B, u), Maths.Lerp(cut.C, cut.D, u), v);
            return _skin.BandAt(Maths.Lerp(fromColumn, toColumn, u), Maths.Clamp(Maths.Lerp(fromRow, toRow, v) + slip, 0.1, 5.9), side);
        }
        Vec3[][] Layer(double lift) => [.. Enumerable.Range(0, columns + 1).Select(i => Enumerable.Range(0, rows + 1).Select(j =>
        {
            var q = On((double)i / columns, (double)j / rows);
            return q.Point + q.Normal * lift;
        }).ToArray())];
        Vec3[][] outer = Layer(stand + 0.012), inner = Layer(stand - 0.02);
        var faces = new List<Vec3[]>();
        for (int i = 0; i < columns; i++)
        {
            for (int j = 0; j < rows; j++) faces.Add([outer[i][j], outer[i + 1][j], outer[i + 1][j + 1], outer[i][j + 1]]);
            foreach (int j in new[] { 0, rows }) faces.Add([outer[i][j], outer[i + 1][j], inner[i + 1][j], inner[i][j]]);
        }
        foreach (int i in new[] { 0, columns })
            for (int j = 0; j < rows; j++) faces.Add([outer[i][j], outer[i][j + 1], inner[i][j + 1], inner[i][j]]);
        CarBuild.Claim(_car.Mesh.Solid(faces, material, 25), part);
        if (!_fine) return;
        foreach (var (u, v) in new[] { (0.07, 0.12), (0.93, 0.12), (0.07, 0.88), (0.93, 0.88) }) // a bolt in each corner
            _car.Plaque(part, On(u, v), stand + 0.015, 0.026, 0.026, 0.014, Material.Mechanical);
    }

    /// <summary>Bars across the front side windows.</summary>
    private void WindowBars()
    {
        if (IsRoofless) return;
        int count = _fine ? 5 : 3;
        foreach (int side in CarBuild.BothSides)
        {
            Vec3[][] columns = _skin.House[(_x.FrontDoor - _x.Screen)..(_x.MiddlePillar - _x.Screen + 1)];
            for (int bar = 0; bar < count; bar++)
                _car.Tube(Door(side), [.. columns.Select((c, i) =>
                {
                    var q = Vec3.Mix(c[1], c[3], (bar + 0.5) / count);
                    double inwards = i == 0 ? 0.03 : i == columns.Length - 1 ? -0.03 : 0;
                    return new Vec3(side * (q.X + 0.028), q.Y, q.Z - inwards);
                })], 0.011, Material.Mechanical, _fine ? 4 : 3);
        }
    }

    /// <summary>A grid in front of the windscreen.</summary>
    private void ScreenGuard()
    {
        Vec3[] foot = [.. _skin.Hood.Select(c => c[^1])], edge = [.. _skin.Roof.Select(c => c[0])];
        Vec3[] Across(double v, double stand)
        {
            Vec3[] half = [.. foot.Select((p, i) =>
            {
                var q = Vec3.Mix(p, edge[i], v);
                return new Vec3(q.X * 0.96, q.Y, q.Z + stand + _d.ScreenCurve * 4 * v * (1 - v));
            })];
            return [.. half.Skip(1).Reverse().Select(p => p.OnSide(-1)), .. half];
        }
        string part = Kit("ScreenGuard");
        int sides = _fine ? 4 : 3;
        for (int i = 0; i < 3; i++) _car.Tube(part, Across(Maths.Lerp(0.12, 0.92, (i + 0.5) / 3), 0.05), 0.013, Material.Mechanical, sides);
        foreach (double x in _fine ? new[] { -0.8, -0.4, 0, 0.4, 0.8 } : [0])
        {
            Vec3 At(double v)
            {
                var line = Across(v, 0.055);
                double t = (x + 1) / 2 * (line.Length - 1);
                int i = Math.Min(line.Length - 2, (int)Math.Floor(t));
                return Vec3.Mix(line[i], line[i + 1], t - i);
            }
            _car.Tube(part, [At(0.03), At(0.5), At(0.97)], 0.011, Material.Mechanical, sides);
        }
    }

    /// <summary>Tubes on the outside, from the hood to the tail.</summary>
    private void Cage()
    {
        const double r = 0.027, stand = 0.05;
        string part = Kit("Cage");
        Vec3[] front = _skin.House[0], back = _skin.House[^1];
        var hood = _skin.Band[(int)Maths.Round(Maths.Lerp(_x.NoseCorner, _x.Screen, 0.25))][6];
        Vec3[] left =
        [
            new(hood.X + 0.01, hood.Y + 0.02, hood.Z), new(front[0].X + 0.015, front[0].Y + 0.09, front[0].Z + 0.03), new(front[4].X + stand, front[4].Y + stand, front[4].Z + 0.02),
            new(back[4].X + stand, back[4].Y + stand, back[4].Z), new(back[0].X + 0.015, back[0].Y + 0.03, back[0].Z - 0.04),
        ];
        Vec3[] right = [.. left.Select(p => p.OnSide(-1))];
        _car.Tube(part, left, r, Material.Scrap, _round);
        _car.Tube(part, right, r, Material.Scrap, _round);

        void Over(Vec3 a, Vec3 b) => _car.Tube(part, [a, new(0, Math.Max(a.Y, _skin.RoofY(a.Z) + 0.045), a.Z), b], r * 0.9, Material.Scrap, _round);
        var middle = Vec3.Mix(left[2], left[3], 0.5);
        middle = middle with { Y = Math.Max(middle.Y, _skin.RoofY(middle.Z) + 0.01) };
        Over(left[2], right[2]);
        Over(left[3], right[3]);
        Over(middle, middle.OnSide(-1));
        if (!_fine) return;
        foreach (var (a, b) in new[] { (left[2], middle.OnSide(-1)), (right[2], middle) }) // a cross over the front seats
            _car.Tube(part, [a + new Vec3(0, 0.01, 0), new((a.X + b.X) / 2, _skin.RoofY((a.Z + b.Z) / 2) + 0.05, (a.Z + b.Z) / 2), b], 0.018, Material.Scrap, 5);
    }

    private void Spikes()
    {
        string part = Kit("Spikes");
        if (!IsRoofless)
        {
            Vec3[] edge = [.. _skin.Roof.Select(c => c[0])];
            int count = _fine ? 7 : 3;
            for (int i = 0; i < count; i++)
            {
                double x = Maths.Lerp(-0.86, 0.86, i / (count - 1.0)) * edge[^1].X;
                int j = 0;
                while (j < edge.Length - 2 && edge[j + 1].X < Math.Abs(x)) j++;
                var p = Vec3.Mix(edge[j], edge[j + 1], Maths.Clamp((Math.Abs(x) - edge[j].X) / (edge[j + 1].X - edge[j].X), 0, 1));
                Spike(new(x, p.Y - 0.012, p.Z - 0.05), new(x * 0.35, 0.75, 0.55), 0.17, part, 0.022);
            }
        }
        if (_d.IsTruck || _d.IsPickup || _d.PanelVan) return;
        foreach (int side in CarBuild.BothSides)
            foreach (double t in _fine ? new[] { 0.1, 0.32, 0.54, 0.76 } : [0.3])
            {
                int column = (int)Maths.Round(Maths.Lerp(_x.MiddlePillar + 0.2, _x.RearPillar, t));
                var p = _skin.Band[column][6];
                Spike(new(side * (p.X - 0.02), p.Y - 0.03, _skin.ShoulderZ(column)), new(side, 0.55, 0), 0.15, part, 0.02);
            }
    }

    // ---------------------------------------------------------------- engine

    /// <summary>A blower that never fitted under the hood.</summary>
    private void Blower()
    {
        if (_skin.Hood[0][0].Z - _skin.Hood[0][^1].Z <= 0.55) return;
        string on = _d.Shell == "stripped" ? "Body" : "Hood", part = _car.AddNode(new("Kit_Blower", on, _car.Nodes[on].Pivot) { Part = "kit" });
        var (_, y, z) = BodySkin.OnLid(_skin.Hood, 0, 0.52).Point;
        void Box(double up, double ahead, double w, double h, double depth, Material material, double chamfer = 0) => _car.Box(part, new(0, y + up, z + ahead), w, h, depth, material, chamfer);

        Box(0.03, 0, 0.34, 0.12, 0.5, Material.Mechanical, 0.02);
        Box(0.15, 0, 0.29, 0.15, 0.46, Material.Chrome, 0.05);
        if (_fine)
            foreach (double t in new[] { -0.32, -0.11, 0.11, 0.32 }) Box(0.155, t * 0.46, 0.315, 0.165, 0.022, Material.Chrome, 0.05);
        Box(0.25, -0.02, 0.24, 0.06, 0.36, Material.Trim);

        // The scoop flares towards the front.
        Vec3[] Ring(double w, double low, double high, double ahead) => [new(-w, y + low, z + ahead), new(w, y + low, z + ahead), new(w * 0.92, y + high, z + ahead), new(-w * 0.92, y + high, z + ahead)];
        Between(Ring(0.2, 0.28, 0.45, 0.2), Ring(0.15, 0.28, 0.38, -0.2), Material.Paint, part);
        foreach (double x in _fine ? new[] { -0.115, 0, 0.115 } : [0])
            _car.Tube(part, [new(x, y + 0.365, z + 0.195), new(x, y + 0.365, z + 0.212)], _fine ? 0.05 : 0.09, Material.LightTail, _fine ? 10 : 6);
        foreach (var (up, r) in new[] { (0.16, 0.085), (0.0, 0.06) }) // two pulleys and a belt
            _car.Tube(part, [new(0, y + up, z + 0.24), new(0, y + up, z + 0.31)], r, Material.Mechanical, _fine ? 10 : 6);
        Box(0.08, 0.275, 0.15, 0.17, 0.045, Material.Rubber);
    }

    /// <summary>Pipes out of a front wing, along the sill.</summary>
    private void SidePipes(int side)
    {
        string part = Kit($"Pipes_{CarBuild.Letter(side)}");
        double column = _x.FrontArch + _car.Detail.Arch + 0.15, front = _skin.BandAt(column, 2, side).Point.Z;
        double end = Math.Max(_z.RearAxle + _d.WheelRadius + _d.ArchGap + 0.1, front - 2.4), y = _d.Clearance + 0.07;
        double x = new[] { column, _x.FrontDoor, _x.MiddlePillar }.Max(c => Math.Max(_skin.BandAt(c, 1).Point.X, _skin.BandAt(c, 2).Point.X)) + 0.055;
        if (front - end < 0.5) return;
        _car.Tube(part, [new(side * x, y, front - 0.02), new(side * x, y, end + 0.28), new(side * (x + 0.03), y + 0.05, end + 0.12), new(side * (x + 0.09), y + 0.13, end)],
            [0.045, 0.05, 0.05, 0.056], Material.Chrome, _fine ? 9 : 5);
        for (int i = 0; i < (_fine ? 4 : 2); i++)
        {
            var q = _skin.BandAt(column, 2.9, side).Point;
            double z = front - 0.04 - i * 0.085, high = Math.Max(y + 0.14, q.Y);
            _car.Tube(part, [new(side * (q.X - 0.03), high, z), new(side * (x + 0.02), high - 0.01, z - 0.03), new(side * (x + 0.015), Maths.Lerp(high, y, 0.6), z - 0.07), new(side * x, y, z - 0.12)],
                0.024, Material.Mechanical, _fine ? 6 : 4);
        }
    }

    // ---------------------------------------------------------------- up top

    /// <summary>A harpoon gun that turns, on the roof or on a pickup's bed.</summary>
    private void Harpoon()
    {
        bool onBed = _d.IsPickup && !_d.IsTruck;
        double usualZ = Maths.Lerp(_z.RoofFront, _z.RoofRear, 0.42), roof = _skin.RoofY(usualZ), z = onBed ? Maths.Lerp(_z.RoofRear, _z.Tail, 0.42) : usualZ;
        double foot = onBed ? _d.TailY - 0.45 : roof - 0.02, y = Math.Max(roof, foot) + (onBed ? 0.16 : 0.34);
        string part = _car.AddNode(new("Kit_Harpoon", "Body", new(0, y, z)) { Part = "kit", Spin = Vec3.Up }), stand = Kit("HarpoonStand");
        Vec3 At(double x, double up, double ahead) => new(x, y + up, z + ahead);

        _car.Tube(stand, [new(0, foot, z), At(0, -0.08, 0)], 0.055, Material.Mechanical, _round);
        _car.Tube(stand, [new(0, foot, z), new(0, foot + 0.035, z)], onBed ? 0.26 : 0.2, Material.Scrap, _fine ? 12 : 6);
        _car.Box(part, At(0, 0, 0), 0.14, 0.17, 0.42, Material.Scrap, chamfer: 0.03);
        _car.Tube(part, [At(0, 0.03, 0.2), At(0, 0.03, 0.85)], 0.05, Material.Mechanical, _fine ? 9 : 5);
        _car.Tube(part, [At(0, 0.03, 0.8), At(0, 0.03, 1.22)], 0.02, Material.Chrome, 5);
        Spike(At(0, 0.03, 1.2), Vec3.Ahead, 0.24, part, 0.052, Material.Chrome);
        if (_fine)
            foreach (double a in new[] { 0, 2.09, 4.19 }) // barbs
                Spike(At(Math.Sin(a) * 0.03, 0.03 + Math.Cos(a) * 0.03, 1.24), new(Math.Sin(a) * 0.8, Math.Cos(a) * 0.8, -1), 0.15, part, 0.014, Material.Chrome);
        foreach (int side in CarBuild.BothSides) // a shield and a grip
        {
            _car.Box(part, At(side * 0.27, 0.05, 0.24), 0.36, 0.42, 0.022, Material.Scrap, frame: new(new Vec3(1, 0, -side * 0.45).Unit(), Vec3.Up, new Vec3(side * 0.45, 0, 1).Unit()));
            if (_fine) _car.Tube(part, [At(side * 0.05, -0.02, -0.2), At(side * 0.12, -0.06, -0.42)], 0.017, Material.Rubber, 5);
        }
        if (_fine) _car.Tube(part, [At(-0.13, -0.02, 0), At(0.13, -0.02, 0)], 0.12, Material.Rubber, 10); // the line on its drum
    }

    /// <summary>Everything they own, on the roof.</summary>
    private void Loot()
    {
        string part = Kit("Loot");
        double z = Maths.Lerp(_z.RoofFront, _z.RoofRear, 0.42), y = _skin.RoofY(z) + 0.035, half = _skin.RoofX(z) * 0.8, length = Math.Min(1.5, (_z.RoofFront - _z.RoofRear) * 0.8);
        foreach (double t in new[] { -0.4, 0, 0.4 }) _car.Box(part, new(0, y, z + t * length), half * 2, 0.03, 0.05, Material.Scrap);
        foreach (int side in CarBuild.BothSides)
        {
            _car.Box(part, new(side * half, y + 0.02, z), 0.035, 0.05, length, Material.Scrap);
            foreach (double t in new[] { -0.42, 0.42 }) _car.Box(part, new(side * half, y - 0.05, z + t * length), 0.035, 0.16, 0.05, Material.Mechanical);
        }

        // A tyre lying flat: turned round X, like every wheel, and then laid down.
        double r = Math.Min(0.33, half * 0.55);
        var mesh = _car.Mesh;
        int firstPoint = mesh.Points.Count;
        var tyre = mesh.Lathe(Vec3.Zero, [(0.09, r * 0.6), (0.1, r * 0.8), (0.07, r), (-0.07, r), (-0.1, r * 0.8), (-0.09, r * 0.6), (0.09, r * 0.6)], _fine ? 14 : 7, _ => Material.Rubber, 30);
        CarBuild.Claim(tyre, part);
        static Vec3 Laid(Vec3 p) => new(p.Y, p.X, -p.Z);
        foreach (var f in tyre) f.Normals = f.Normals?.Select(Laid).ToArray();
        for (int v = firstPoint; v < mesh.Points.Count; v++) mesh.Points[v] = Laid(mesh.Points[v]) + new Vec3(-half * 0.42, y + 0.02 + 0.1, z + length * 0.2);

        for (int i = 0; i < 3; i++) _car.Box(part, new(half * 0.5, y + 0.17, z + length * 0.34 - i * 0.2), 0.34, 0.34, 0.16, i % 2 == 1 ? Material.Scrap : Material.Mechanical, chamfer: 0.03); // cans
        Vec3 Roll(double x) => new(x, y + 0.13, z - length * 0.34);
        _car.Tube(part, [Roll(-half * 0.9), Roll(half * 0.9)], 0.12, Material.Canvas, _fine ? 9 : 5);
        if (!_fine) return;
        foreach (double x in new[] { -0.5, 0.5 }) _car.Tube(part, [Roll(x * half - 0.02), Roll(x * half + 0.02)], 0.127, Material.Trim, 9);
    }

    /// <summary>A whip with a rag, bent by the wind.</summary>
    private void Aerial(int side)
    {
        string part = Kit("Aerials");
        var foot = _skin.Band[_d.IsTruck ? _x.RearPillar - 1 : _x.TailCorner][6].OnSide(side);
        double height = side > 0 ? 1.55 : 1.2;
        Vec3 At(double t) => new(foot.X - side * 0.05, foot.Y - 0.02 + height * t, foot.Z + 0.06 - 0.32 * t * t);
        _car.Tube(part, [At(0), At(0.35), At(0.7), At(1)], [0.012, 0.009, 0.007, 0.004], Material.Trim, 4);
        _car.Box(part, At(0.02), 0.05, 0.07, 0.05, Material.Mechanical);
        Vec3 high = At(0.98), low = At(0.78);
        Vec3[] Rag(double o) => [high + new Vec3(o, 0, 0), low + new Vec3(o, 0, 0), low + new Vec3(o + side * 0.04, 0.06, -0.24), high + new Vec3(o - side * 0.03, -0.04, -0.38)];
        Between(Rag(0.004), Rag(-0.004), side > 0 ? Material.Cargo : Material.Canvas, part);
    }
}
