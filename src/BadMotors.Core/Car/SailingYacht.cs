namespace BadMotors.Core;

/// <summary>
/// A cruising yacht: a light hull over a deep fin with lead at its foot, one tall mast, a mainsail and a jib. She heels when she sails.
/// The wind comes from starboard, so both sails belly to +X.
/// </summary>
internal sealed class SailingYacht(BodyKit kit) : SailingKit(kit)
{
    private const double Floor = 0.36, CabinHeight = 0.42;

    private double _s, _b, _draught, _bow, _stern, _belly;
    /// <summary>The ends of the cabin; the cockpit lies behind it.</summary>
    private double _cabinBack, _cabinFront, _cabinHalf;
    /// <summary>The cabin from the back to the front, each ring from the right foot over the left one and the ridge.</summary>
    private Vec3[][] _cabin = [];
    private Vessel _hull = null!;

    public Drawn Draw()
    {
        (_s, _b, _draught) = (D.Length / 12.2, Half / 1.9, D.Draught!.Value);
        (_bow, _stern, _belly) = (D.Length / 2, -D.Length / 2, -0.25 * _draught);
        (_cabinBack, _cabinFront) = (-0.11 * D.Length, 0.25 * D.Length);
        _hull = DrawHull();
        DrawKeel();
        DrawCabin();
        DrawCockpit();
        DrawRigging();
        DrawRails();
        var drawn = Afloat(_hull, 0.0911);
        return drawn with { Data = drawn.Data! with { Heel = 0.24 } };
    }

    private Vessel DrawHull()
    {
        double w = Half;
        var rise = Vessel.Sheer(1.02, 1.08, 1.36, 0.3);
        var full = Vessel.Outline(0.8, 0.45, 0.32, 1.9);
        var slim = Vessel.Outline(0.72, 0.5, 0.28, 1.6);
        return new(Kit, new()
        {
            Rail = 0.11, RailMaterial = Material.WoodPale,
            Lines =
            [
                new(_stern, _bow, rise, t => full(t) * w, Material.Paint2),
                new(_stern + 0.02, _bow - 0.03, t => rise(t) - 0.17, t => full(t) * w * 0.995, Material.Paint),
                new(_stern + 0.12 * _s, _bow - 0.2 * _s, Always(0.24), t => slim(t) * w * 0.9, Material.Paint2),
                new(_stern + 0.16 * _s, _bow - 0.24 * _s, Always(0.1), t => slim(t) * w * 0.87),
                new(_stern + 0.9 * _s, _bow - 0.6 * _s, Always(_belly * 0.55), t => slim(t) * w * 0.62),
                new(_stern + 1.8 * _s, _bow - 1.5 * _s, Always(_belly), Always(0)),
            ],
            Decks = [new(_cabinBack, Always(Floor), Material.WoodPale, 0), new(99, z => rise(Math.Min(1, Math.Max(0, (z - _stern) / D.Length))), Material.Paint2, 0.05)],
        });
    }

    /// <summary>What's under water: the fin and its lead, a spade rudder, a small folding screw.</summary>
    private void DrawKeel()
    {
        static Vec3[] Section(double y, double z, double chord, double t) =>
            [new(0, y, z + chord * 0.5), new(t, y, z + chord * 0.2), new(t * 0.85, y, z - chord * 0.1), new(0, y, z - chord * 0.5), new(-t * 0.85, y, z - chord * 0.1), new(-t, y, z + chord * 0.2)];
        void Fin(string part, Vec3[] top, Vec3[] foot) => Kit.Claim(Vintage.Loft(Kit.Car, [top, foot], _ => Material.Antifoul, 40), part);

        double z = 0.03 * D.Length, r = Math.Min(0.2, _draught * 0.1);
        Fin(Body, Section(_belly + 0.12, z, 2.0 * _s, 0.13), Section(-_draught + r, z - 0.2 * _s, 1.35 * _s, 0.09));
        (double Along, double Radius)[] lead = [(-1.15, 0.3), (-0.95, 0.75), (-0.2, 1), (0.45, 0.95), (0.85, 0.5), (0.98, 0.15)];
        Kit.Tube(Body, [.. lead.Select(p => new Vec3(0, -_draught + r, z - 0.2 * _s + p.Along * _s))], [.. lead.Select(p => p.Radius * r)], Material.Antifoul, 12);

        double zr = _stern + 1.25 * _s;
        string rudder = Kit.AddNode(new("Rudder", Body, new(0, 0, zr)) { Part = "rudder", Joint = Rudderstock, Cycle = HelmBeats(0.2) });
        Fin(rudder, Section(0.02, zr - 0.08 * _s, 0.52 * _s, 0.05), Section(-_draught * 0.78, zr - 0.02 * _s, 0.34 * _s, 0.03));

        double zp = -0.2 * D.Length, yp = _belly - 0.3;
        Kit.Plate(Body, [new(zp + 0.42, _belly + 0.1), new(zp + 0.05, _belly + 0.1), new(zp + 0.05, yp - 0.05), new(zp + 0.2, yp - 0.05)], -0.035, 0.035, Material.Antifoul);
        Screw("", new(0, yp, zp), 0.2, 0.16, 0, blades: 3);
    }

    /// <summary>Height of the cabin's ridge.</summary>
    private double Roof(double z)
    {
        int i = 0;
        while (i < _cabin.Length - 2 && z > _cabin[i + 1][0].Z) i++;
        double f = (z - _cabin[i][0].Z) / (_cabin[i + 1][0].Z - _cabin[i][0].Z);
        return Maths.Lerp(_cabin[i][4].Y, _cabin[i + 1][4].Y, Math.Min(1, Math.Max(0, f)));
    }

    /// <summary>The cabin, its windows and hatches, and the hood over the way down.</summary>
    private void DrawCabin()
    {
        double back = _cabinBack, front = _cabinFront, rail = _hull.Rail(back);
        _cabinHalf = Math.Min(0.66 * Half, _hull.Half(back) - 0.42);
        Vec3[] Ring(double z, double share, double h)
        {
            double y = _hull.Rail(z) - 0.03, x = Math.Min(_cabinHalf * share, _hull.Half(z) - 0.32);
            return [new(-x, y, z), new(x, y, z), new(x * 0.86, y + h * 0.88, z), new(x * 0.5, y + h, z), new(0, y + h * 1.06, z), new(-x * 0.5, y + h, z), new(-x * 0.86, y + h * 0.88, z)];
        }
        _cabin = [Ring(back, 1, CabinHeight), Ring(Maths.Lerp(back, front, 0.45), 0.98, CabinHeight * 0.95), Ring(Maths.Lerp(back, front, 0.8), 0.78, CabinHeight * 0.7), Ring(front, 0.5, 0.05)];
        Kit.Claim(Vintage.Loft(Kit.Car, _cabin, _ => Material.Paint2, 34), Body);

        (int Ring, double From, double To)[] windows = Near ? [(0, 0.1, 0.46), (0, 0.54, 0.94), (1, 0.1, 0.72)] : [(0, 0.1, 0.94)];
        foreach (int side in CarBuild.BothSides)
            foreach (var (i, from, to) in windows)
            {
                Vec3 OnWall(double along, double up)
                {
                    var p = Vec3.Mix(Vec3.Mix(_cabin[i][1], _cabin[i][2], up), Vec3.Mix(_cabin[i + 1][1], _cabin[i + 1][2], up), along);
                    return new(side * (p.X + 0.012), p.Y, p.Z);
                }
                Pane(Body, [OnWall(from, 0.3), OnWall(to, 0.32), OnWall(to, 0.78), OnWall(from, 0.8)], 0.018, Material.GlassDark);
            }
        Kit.Box(Body, new(0, (Floor + rail + CabinHeight) / 2, back - 0.015), 0.62, rail + CabinHeight - Floor - 0.12, 0.04, Material.WoodPale);
        if (!Near) return;
        double hatch = front + 0.8 * _s;
        Kit.Box(Body, new(0, Roof(back + 0.4 * _s) + 0.03, back + 0.42 * _s), 0.68, 0.07, 0.8 * _s, Material.GlassDark, 0.02);
        Kit.Box(Body, new(0, _hull.Rail(hatch) + 0.06, hatch), 0.55, 0.07, 0.55, Material.GlassDark, 0.02);

        int n = Fine ? 8 : 5;
        double hood = _cabinHalf * 0.86, foot = rail + CabinHeight * 0.75;
        Vec3 OnHood(double v, double a) => new(-Math.Cos(a) * hood, foot + Math.Pow(Math.Sin(a), 0.55) * Maths.Lerp(0.1, 0.62, Math.Sin(v * Math.PI * 0.5)), back + 0.75 * _s - v * 1.05 * _s);
        Sheet(Body, [.. new[] { 0, 0.35, 0.75, 1 }.Select(v => Enumerable.Range(0, n + 1).Select(i => OnHood(v, Math.PI * ((double)i / n))).ToArray())], 0.03, Material.Frame, 60);
    }

    /// <summary>Benches, a big wheel, winches.</summary>
    private void DrawCockpit()
    {
        double back = _stern + 2.15 * _s, seat = Math.Max(Floor + 0.4, _hull.Rail(back) - 0.3), wall = Math.Min(_hull.Half(back, Floor), _hull.Half(_cabinBack, Floor)) - 0.05;
        foreach (int side in CarBuild.BothSides)
        {
            double length = _cabinBack - 0.12 - back, x = side * (wall - 0.3), middle = back + length / 2;
            int people = (int)Math.Max(1, Math.Floor(length / 0.6));
            if (Opens)
                for (int i = 0; i < people; i++)
                {
                    double z = back + (i + 0.5) / people * length;
                    Kit.AddPlace(new(Body, new(x, seat + 0.04, z), Turn: -side * Math.PI / 2) { Exit = new(0, Floor, z) });
                }
            Kit.Box(Body, new(x, (Floor + seat) / 2, middle), 0.56, seat - Floor, length, Material.Paint2);
            Kit.Box(Body, new(x, seat + 0.02, middle), 0.6, 0.04, length, Material.WoodPale);
            if (!Near) continue;
            foreach (double z in new[] { back + 0.35 * _s, _cabinBack - 0.7 * _s })
            {
                double y = _hull.Rail(z), p = side * (_hull.Half(z) - 0.12);
                Kit.Tube(Body, [new(p, y - 0.02, z), new(p, y + 0.06, z), new(p, y + 0.16, z)], [0.09, 0.07, 0.085], Material.Chrome, 9);
            }
        }
        Kit.Box(Body, new(0, seat - 0.15, _stern + 0.42 * _s), 1.3 * _b, 0.1, 0.42 * _s, Material.WoodPale);

        Vec3 hub = new(0, Floor + 0.86, _stern + 1.45 * _s);
        if (Opens) Kit.AddPlace(new(Body, new(0, Floor, hub.Z - 0.42), "driver", "stand"));
        if (!Near) return;
        Kit.Box(Body, new(0, Floor + 0.45, hub.Z + 0.14), 0.24, 0.9, 0.22, Material.Paint2, 0.03, taper: 0.8);
        Kit.Box(Body, new(0, Floor + 0.98, hub.Z + 0.16), 0.3, 0.16, 0.14, Material.Trim, 0.03);
        string wheel = Kit.AddNode(new("SteeringWheel", Body, hub) { Part = "steering" });
        SteeringWheel(wheel, hub, 0.46, 1.5);
        Kit.Tube(wheel, [hub, hub with { Z = hub.Z + 0.06 }], 0.035, Material.Chrome, 6);
    }

    private void Wire(Vec3 from, Vec3 to, double radius = 0.011) => Kit.Tube(Body, [from, to], radius, Material.Rim, 3);

    /// <summary>The mast, its spreaders and wires, and both sails.</summary>
    private void DrawRigging()
    {
        double z = 0.075 * D.Length, foot = Roof(z), top = D.Height - 0.4;
        double Up(double share) => Maths.Lerp(foot, top, share);
        Vec3 stem = new(0, _hull.Rail(_bow) + 0.02, _bow - 0.12), hound = new(0, Up(0.93), z + 0.05);
        Kit.Tube(Body, [new(0, foot - 0.1, z), new(0, Up(0.6), z), new(0, top, z)], [0.105, 0.1, 0.06], Material.Rim, 9);
        Kit.Tube(Body, [new(0, top - 0.05, z), new(0, D.Height - 0.02, z)], 0.01, Material.Trim, 4);
        Lantern("Light_Mast", new(0, top + 0.06, z), 0.05);
        Wire(stem, hound, 0.014);
        Wire(new(0, top - 0.05, z - 0.05), new(0, _hull.Rail(_stern) + 0.02, _stern + 0.08));

        foreach (int side in CarBuild.BothSides)
        {
            double zs = z - 0.18 * _s;
            Vec3 chain = new(side * (_hull.Half(zs) - 0.1), _hull.Rail(zs), zs);
            if (!Near)
            {
                Wire(chain, hound);
                continue;
            }
            Vec3[] tips = [new(side * 1.0 * _b, Up(0.36), z - 0.22), new(side * 0.75 * _b, Up(0.67), z - 0.22)];
            foreach (var tip in tips) Kit.Tube(Body, [new(0, tip.Y - 0.04, z), tip], [0.035, 0.02], Material.Rim, 5);
            Wire(chain, tips[0]);
            Wire(tips[0], tips[1]);
            Wire(tips[1], hound);
            if (Fine) Wire(chain with { Z = zs + 0.25 }, new(0, tips[0].Y - 0.1, z));
        }
        DrawMainsail(z, foot, top);
        DrawJib(z, stem, hound);
    }

    /// <summary>Part of a sail: from a to b along its foot, 0 being the mast, and from c to e up its height.</summary>
    private static Sail Piece(Sail sail, double a, double b, double c, double e) => (u, v) => sail(Maths.Lerp(a, b, (u + 1) / 2) * 2 - 1, Maths.Lerp(c, e, v));

    /// <summary>At rest the boom is amidships; to sail it swings out to the lee side.</summary>
    private void DrawMainsail(double mast, double foot, double top)
    {
        double y = foot + 0.72, end = _stern + 1.35 * _s, luff = mast - 0.13;
        string boom = Kit.AddNode(new("Boom", Body, new(0, y, mast)) { Part = "boom", Joint = new(Vec3.Up, -1.25, 1.25), Cycle = [0, -0.12, -0.3, -0.36, -0.24, -0.1, -0.04, 0] });
        Kit.Tube(boom, [new(0, y, mast - 0.1), new(0, y, end)], [0.075, 0.065], Material.Rim);
        if (Near) Kit.Tube(boom, [new(0, y - 0.04, mast - 1.4 * _s), new(0, foot + 0.12, mast - 0.1)], 0.022, Material.Trim, 5);

        var straight = Spanned(new(0, y + 0.12, luff), new(0, y + 0.12, end + 0.12), new(0, top - 0.12, luff - 0.42 * _s), new(0, top - 0.12, luff), 0.42 * _b);
        Vec3 Main(double u, double v) // its back edge is rounder than a straight line
        {
            var p = straight(u, v);
            return p with { Z = p.Z - (u + 1) / 2 * Math.Sin(Math.PI * v) * 0.5 * _s };
        }
        Cloth(boom, Piece(Main, 0, 1, 0, 0.76), cells: SailCells);
        Cloth(boom, Piece(Main, 0, 1, 0.76, 1), Material.Frame, Kit.Car.ByDetail((3, 1), (4, 2), (6, 3)));
        if (Fine) foreach (double v in new[] { 0.2, 0.4, 0.58 }) Kit.Tube(boom, [.. new[] { 0, 0.33, 0.66, 1 }.Select(q => Main(q * 2 - 1, v))], 0.028, Material.Rope, 4);
    }

    private (int Across, int Up) SailCells => Kit.Car.ByDetail((3, 4), (4, 6), (6, 10));

    /// <summary>The jib turns about the wire from the bow to the mast.</summary>
    private void DrawJib(double mast, Vec3 stem, Vec3 hound)
    {
        Vec3 OnStay(double share) => Vec3.Mix(stem, hound, share);
        Vec3 head = OnStay(0.95), clew = new(0.4 * Half, _hull.Rail(mast) + 0.75, mast + 0.42 * _s);
        string jib = Kit.AddNode(new("Jib", Body, stem) { Part = "sail", Joint = new((hound - stem).Unit(), -1.1, 1.1), Cycle = [0, -0.04, -0.12, -0.15, -0.1, -0.04, -0.01, 0] });
        var sail = Spanned(OnStay(0.045), clew, head + new Vec3(0, -0.05, -0.08), head, 0.5 * _b);
        Cloth(jib, Piece(sail, 0, 0.84, 0, 1), cells: SailCells);
        Cloth(jib, Piece(sail, 0.84, 1, 0, 1), Material.Frame, (1, SailCells.Up));
        Kit.Tube(jib, [OnStay(0.02), OnStay(0.045)], 0.08, Material.Trim);
    }

    private void DrawRails()
    {
        if (Near)
        {
            foreach (int side in CarBuild.BothSides)
            {
                Guard([.. _hull.Along(0, Fine ? 9 : 5, -0.06, 0.02, 0.985).Select(p => new Vec3(side * Math.Max(0.05, p.X), p.Y, p.Z))], 0.6, 1, 0.013, Material.Chrome);
                if (!Fine) continue;
                foreach (double share in new[] { -0.28, 0.02 })
                {
                    double z = share * D.Length, y = _hull.Rail(z), x = side * (_hull.Half(z, y - 0.4) + 0.1);
                    Kit.Tube(Body, [new(x, y - 0.68, z), new(x, y - 0.6, z), new(x, y - 0.2, z), new(x, y - 0.12, z)], [0.03, 0.1, 0.1, 0.03], Material.Plate, 9);
                    Kit.Tube(Body, [new(x, y - 0.13, z), new(side * (_hull.Half(z) - 0.05), y + 0.02, z)], 0.01, Material.Trim, 4);
                }
            }
            double end = _hull.Half(_stern) - 0.12, high = _hull.Rail(_stern) + 0.6;
            Kit.Tube(Body, [new(end, high, _stern + 0.1), new(-end, high, _stern + 0.1)], 0.013, Material.Chrome, 5);
        }
        foreach (int side in CarBuild.BothSides)
        {
            double z = _bow - 0.55 * _s, y = _hull.Rail(z) - 0.08;
            NavLight(side, new(side * _hull.Half(z, y), y, z), Body);
        }
    }
}
