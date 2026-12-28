namespace BadMotors.Core;

/// <summary>A Viking longship: low and slim, with twenty-four oars, shields along the rail and a dragon in front.</summary>
internal sealed class VikingLongship(BodyKit kit) : WoodenShipKit(kit)
{
    private double _s, _b, _h, _draught, _end;
    /// <summary>Where the posts end, and the deck.</summary>
    private double _postTop, _floor;
    /// <summary>The posts that rise out of the keel: a height, and how far from the end of the ship they are there.</summary>
    private (double Y, double In)[] _posts = [];
    /// <summary>Where the oars are, and how far apart.</summary>
    private double[] _oars = [];
    private double _oarGap;
    private Vessel _hull = null!;

    private int Segments => Kit.Car.ByDetail(5, 6, 9);

    /// <summary>How far in from the end of the ship a post is at a height.</summary>
    private double PostAt(double y)
    {
        int i = Math.Clamp(Array.FindIndex(_posts, p => p.Y >= y), 1, _posts.Length - 1);
        var (a, b) = (_posts[i - 1], _posts[i]);
        return Maths.Lerp(a.In, b.In, (y - a.Y) / (b.Y - a.Y));
    }

    public Drawn Draw()
    {
        (_s, _b, _h, _draught, _end) = (D.Length / 24, D.Width / 5, D.Height / 11.5, D.Draught!.Value, D.Length / 2);
        (_postTop, _floor) = (4.35 * _h, 0.12 * _h);
        _posts = [(-_draught, 4.6), (-_draught * 0.82, 3.5), (-_draught * 0.35, 2.55), (0.35 * _h, 1.9), (1.3 * _h, 1.4), (2.3 * _h, 1.12), (3.3 * _h, 1.02), (_postTop, 1.0)];
        _hull = DrawHull();
        DrawPosts();
        DrawDragon();
        DrawTail();
        DrawOars();
        DrawShields();
        if (Fine) foreach (double z in BodyKit.Spread(-8.4 * _s, 8.4 * _s, 9)) Kit.Box(Body, new(0, _floor + 0.05, z), _hull.Half(z, _floor) * 2 - 0.3, 0.07, 0.16, Material.Wood);
        DrawRudder();
        DrawRigging();
        DrawLuggage();
        return Afloat(_hull, 0.2487);
    }

    // ---------------------------------------------------------------- hull

    private Vessel DrawHull()
    {
        PlankEdge[] edges = [new(0, 1), new(0.17, 0.985), new(0.33, 0.95), new(0.49, 0.87), new(0.65, 0.72), new(0.82, 0.46), new(1, 0)];
        Func<double, double> full = Vessel.Outline(0, 0.5, 0.5, 2.3), slim = Vessel.Outline(0, 0.5, 0.5, 1.8);
        return Clinker(new()
        {
            Edges = [.. edges.Where((_, i) => Near || (i != 2 && i != 4))],
            Paint = i => i == 0 ? Material.Paint : Material.Tarred,
            Rail = t => _h * (1.22 + 1.45 * Math.Pow(Math.Abs(2 * t - 1), 3.2)),
            Stem = y => _end - PostAt(y) * _s,
            Stern = y => -_end + PostAt(y) * _s,
            Outline = i => i < 3 ? full : slim,
            Lap = 0.045,
            Decks = [new(99, Always(_floor), Material.WoodPale, 0.01)],
        });
    }

    private void DrawPosts()
    {
        (double Y, double In)[] posts = [.. _posts.Where((_, i) => Near || i % 2 == 0 || i == 7)];
        int n = posts.Length;
        foreach (int way in CarBuild.BothSides)
            Kit.Beam(Body, [.. posts.Select((p, i) =>
            {
                var (a, c) = (posts[Math.Max(0, i - 1)], posts[Math.Min(n - 1, i + 1)]);
                var along = new Vec3(0, c.Y - a.Y, (a.In - c.In) * _s).Unit();
                double f = (double)i / (n - 1), thick = Maths.Lerp(0.17, 0.13, f);
                Side Edge(int side) => new(way * (_end - p.In * _s + side * along.Y * thick), Math.Max(-_draught, p.Y - side * along.Z * thick * 0.6));
                return new BeamStation(Edge(1), Edge(-1), Maths.Lerp(0.12, 0.09, f));
            })], Material.Tarred);
        Kit.Box(Body, new(0, -_draught + 0.09, 0), 0.2, 0.18, D.Length - 8.6 * _s, Material.Tarred);
    }

    /// <summary>Neck, skull, open jaws, horns, and a mane down the back of its neck.</summary>
    private void DrawDragon()
    {
        Vec3 At(double z, double y) => new(0, _postTop + y * _h, _end - 1.0 * _s + z * _s);
        Kit.Tube(Body, [At(0, -0.12), At(-0.03, 0.22), At(0.1, 0.48), At(0.36, 0.52), At(0.62, 0.43), At(0.93, 0.44), At(1.0, 0.5)], [0.14, 0.17, 0.23, 0.22, 0.14, 0.11, 0.05], Material.Gilt, Segments);
        Kit.Tube(Body, [At(0.2, 0.3), At(0.5, 0.12), At(0.8, 0.12)], [0.13, 0.08, 0.035], Material.Gilt, Segments);
        if (!Near) return;
        Kit.Tube(Body, [At(0.35, 0.28), At(0.75, 0.24), At(0.92, 0.12)], [0.05, 0.04, 0.012], Material.LifeRed, 4); // its tongue
        foreach (int side in CarBuild.BothSides)
        {
            Vec3 Beside(double x, double z, double y) => At(z, y) with { X = side * x };
            Kit.Tube(Body, [Beside(0.13, 0.08, 0.62), Beside(0.22, -0.16, 0.85), Beside(0.17, -0.38, 0.92)], [0.075, 0.05, 0.012], Material.Plate, 5);
            Kit.Tube(Body, [Beside(0.15, 0.36, 0.62), Beside(0.215, 0.37, 0.63)], 0.055, Material.Trim, 6);
            if (Fine) foreach (double z in new[] { 0.66, 0.78, 0.9 }) Kit.Tube(Body, [Beside(0.07, z, 0.37), Beside(0.065, z + 0.01, 0.24)], [0.022, 0.004], Material.Plate, 3);
        }
        if (Fine)
            foreach (double y in Posts(2.6 * _h, _postTop + 0.1, 6))
            {
                double z = _end - PostAt(Math.Min(y, _postTop)) * _s - 0.11;
                Kit.Plate(Body, [new(z + 0.03, y - 0.14), new(z - 0.2, y + 0.12), new(z + 0.03, y + 0.14)], -0.035, 0.035, Material.Gilt);
            }
    }

    /// <summary>At the stern the dragon's tail curls up. Its outer edge is where the ship ends.</summary>
    private void DrawTail()
    {
        int n = Kit.Car.ByDetail(5, 8, 14);
        Vec3[] curl = [.. Enumerable.Range(0, n + 1).Select(i =>
        {
            double f = (double)i / n, a = -0.15 + f * 6.6, r = Maths.Lerp(0.5, 0.1, f);
            return new Vec3(0, _postTop + 0.32 * _h + Math.Sin(a) * r * _h * 0.98, Math.Cos(a) * r * _s * 0.98);
        })];
        double shift = -_end + 0.1 - curl.Min(p => p.Z);
        Kit.Tube(Body, [new(0, _postTop - 0.15, -_end + 1.0 * _s), .. curl.Select(p => p with { Z = p.Z + shift })], [0.13, .. curl.Select((_, i) => Maths.Lerp(0.12, 0.05, (double)i / n))], Material.Gilt, Segments);
    }

    // ---------------------------------------------------------------- crew

    /// <summary>Each oar turns about the line its middle would follow, so its blade goes round: down, aft, up, forward.</summary>
    private void DrawOars()
    {
        _oars = [.. BodyKit.Spread(-7.9 * _s, 7.9 * _s, 12)];
        _oarGap = _oars[1] - _oars[0];
        double reach = 4.3 * Math.Min(1.1, Math.Max(0.85, _b));
        foreach (var (side, letter) in Sides)
            for (int i = 0; i < _oars.Length; i++)
            {
                double z = _oars[i], y = _hull.Rail(z) - 0.5 * _h, x = _hull.Half(z, y);
                DrawOar($"Oar_{letter}{i + 1}", side, new(side * x, y, z), reach);
                if (Fine)
                {
                    const double r = 0.09;
                    Vec3 Hole(double dz, double dy) => _hull.Skin(side, z + dz, y + dy, 0.03);
                    Decal(Body, [[Hole(-r, -r), Hole(r, -r)], [Hole(-r, r), Hole(r, r)]], new(side, 0, 0), Material.Trim);
                }

                double zs = z - 0.35, seat = side * Math.Max(0.33, Math.Min(x - 0.85, _hull.Half(zs, _floor) - 0.45));
                if (Opens) Kit.AddPlace(new(Body, new(seat, _floor + 0.39, zs), "crew", Turn: Math.PI) { Exit = new(0, _floor, zs) }); // rowers look back where they came from
                if (Near) Kit.Box(Body, new(seat, _floor + 0.2, zs), 0.62, 0.38, 0.34, i % 3 != 0 ? Material.Wood : Material.WoodPale, Fine ? 0.03 : 0); // a sea chest to sit on
            }
    }

    private void DrawOar(string name, int side, Vec3 at, double reach)
    {
        const double swing = 0.17; // radians between the oar and the line it goes round
        double down = Math.Asin(Maths.Clamp((at.Y - 0.12) / reach, 0, 0.6));
        Vec3 Ray(double angle) => new(side * Math.Cos(angle), -Math.Sin(angle), 0);
        Vec3 along = Ray(down - swing), across = new(side * along.Y * -1, Math.Abs(along.X), 0), axis = Ray(down) * side;
        string oar = Kit.AddNode(new(name, Body, at) { Part = "oar", Spin = new(Maths.Fixed(axis.X, 4) + 0.0, Maths.Fixed(axis.Y, 4) + 0.0, 0), Run = Maths.Fixed(Math.PI, 5) });
        Vec3 On(double out_, double up = 0) => at + (along * out_ + across * up);
        Kit.Tube(oar, [On(-1.05), On(reach - 0.95)], [0.042, 0.036], Material.WoodPale, Fine ? 5 : 3);
        Vec3[] blade = [On(reach - 1.1, 0.03), On(reach - 0.75, 0.095), On(reach, 0.08), On(reach, -0.08), On(reach - 0.75, -0.095), On(reach - 1.1, -0.03)];
        Kit.FrontPlate(oar, [.. blade.Select(p => (p.X, p.Y))], at.Z - 0.014, at.Z + 0.014, Material.WoodPale);
    }

    /// <summary>Shields along the rail, by turns in the ship's colours.</summary>
    private void DrawShields()
    {
        double r = Math.Min(0.46, _oarGap * 0.42);
        double[] places = [.. BodyKit.Spread(-7.9 * _s - _oarGap / 2, 7.9 * _s + _oarGap / 2, 13)];
        foreach (int side in CarBuild.BothSides)
            for (int i = 0; i < places.Length; i++)
            {
                double z = places[i], y = _hull.Rail(z) + 0.06, x = _hull.Half(z, y - 0.1) + 0.05;
                Vec3 Out(double off) => new(side * (x + off), y, z);
                Kit.Tube(Body, [Out(0), Out(0.035), Out(0.085)], [r, r, r * 0.42], i % 2 != 0 ? Material.Gilt : Material.Frame, Kit.Car.ByDetail(6, 8, 12));
                if (Near) Kit.Tube(Body, [Out(0.05), Out(0.12), Out(0.17)], [r * 0.3, r * 0.26, r * 0.08], Material.Rim, Fine ? 7 : 5);
            }
    }

    /// <summary>The steering oar hangs over the right quarter: that side has been called starboard ever since.</summary>
    private void DrawRudder()
    {
        double z = -_end + 4.9 * _s, y = _hull.Rail(z) - 0.15, x = -(_hull.Half(z, y) + 0.17), foot = -_draught + 0.04;
        string rudder = Kit.AddNode(new("Rudder", Body, new(x, y, z)) { Part = "rudder", Joint = Rudderstock, Cycle = HelmBeats(0.4) });
        Kit.Tube(rudder, [new(x, y + 0.75, z), new(x, 0.0, z)], 0.07, Material.Wood, Segments);
        Kit.Plate(rudder, [new(z + 0.12, 0.35), new(z + 0.2, -0.1), new(z + 0.2, foot + 0.1), new(z + 0.05, foot), new(z - 0.42, foot), new(z - 0.36, -0.1), new(z - 0.12, 0.35)], x - 0.04, x + 0.04, Material.Wood);
        Kit.Tube(rudder, [new(x, y + 0.62, z), new(x + 0.95, y + 0.7, z + 0.05)], 0.035, Material.WoodPale, 5);
        if (Near) Kit.Tube(Body, [new(x + 0.2, y, z), new(x - 0.09, y, z)], 0.1, Material.Rope, 6);
        if (Opens) Kit.AddPlace(new(Body, new(0, _floor + 0.09, z - 0.2), "driver", "stand"));
    }

    // ---------------------------------------------------------------- rigging

    /// <summary>The mast on its block, the striped sail, ropes, and a gilt vane that shows the wind.</summary>
    private void DrawRigging()
    {
        double z = 0.35 * _s, top = D.Height - 0.5, yard = 10.0 * _h, foot = 2.75 * _h, wide = Maths.Clamp(_b, 0.85, 1.2);
        Kit.Box(Body, new(0, _floor + 0.14, z), 0.7, 0.32, 2.2 * _s, Material.Wood, Near ? 0.08 : 0);
        Mast((_floor, top), z, 0.17, yard);
        double back = -4.6 * _s, front = z - 1.2 * _s;
        Kit.AddSpace(new(Body, new(0, _floor + 0.09, (back + front) / 2), 1.5 * _b, 1.2, front - back) { Kind = "bed", Open = true, Doors = [] }); // loot goes between the rowers

        var cells = Kit.Car.ByDetail((7, 2), (7, 3), (7, 5));
        var sail = Square((4.5 * wide, 4.35 * wide), (foot, yard - 0.05), z + 0.33, 1.25 * _s);
        Stripes(Yard("Yard", yard, z, 4.75 * wide, sail, cells), sail, cells, Material.Frame);

        Vec3 head = new(0, top - 0.35, z);
        foreach (double end in new[] { _end - 2.3 * _s, -_end + 2.3 * _s }) Rope(head, new(0, _hull.Rail(end) + 0.02, end), 0.028);
        Vec3 AtRail(int side, double at, double off) => _hull.Skin(side, at, _hull.Rail(at), off);
        foreach (int side in CarBuild.BothSides)
        {
            foreach (double o in new[] { -1.0, -2.0 }) Rope(head, AtRail(side, z + o * _s, -0.06));
            Rope(new(side * 4.6 * wide, yard, z + 0.3), AtRail(side, -_end + 6.0 * _s, -0.05));
        }

        double tip = D.Height;
        string vane = Kit.AddNode(new("Vane", Body, new(0, tip, z)) { Part = "flag", Joint = Flagpole, Cycle = Flutter });
        Kit.Tube(Body, [new(0, top - 0.05, z), new(0, tip, z)], 0.03, Material.Gilt, 5);
        Kit.Plate(vane, [new(z + 0.03, tip - 0.42), new(z + 0.35, tip - 0.4), new(z + 0.8, tip - 0.02), new(z + 0.03, tip - 0.02)], -0.015, 0.015, Material.Gilt);
    }

    /// <summary>Just looking, they said.</summary>
    private void DrawLuggage()
    {
        if (!Near) return;
        foreach (var (x, z) in new[] { (-0.55, -5.6), (0.4, -5.9), (0.5, 5.4) }) Barrel(x * _b, _floor, z * _s, 0.75);
        Kit.Box(Body, new(-0.35 * _b, _floor + 0.24, 5.5 * _s), 0.6, 0.46, 0.85, Material.Wood, 0.04);
        if (Fine) Kit.Box(Body, new(-0.35 * _b, _floor + 0.49, 5.5 * _s), 0.5, 0.08, 0.75, Material.Gilt, 0.03);
    }
}
