namespace BadMotors.Core;

/// <summary>
/// A walking machine: two legs with knees that point backwards, a cab that turns on top, a gun on each side.
/// Its gait is worked out here: where each foot is at every moment, then the angles that put it there. A foot on the ground slides straight back and stays flat. <see cref="Motion"/> plays it as a <see cref="Stride"/>.
/// </summary>
internal sealed class Walker(BodyKit kit) : SciFiKit(kit)
{
    /// <summary>How big it is, against the usual.</summary>
    private double _u;
    private double _end;
    /// <summary>Heights of the hips and the ankles, lengths of the thigh and the shin, and how far apart the legs are.</summary>
    private double _hip, _ankle, _thigh, _shin, _legs;
    private Limb _rest;
    private string _hull = "", _turret = "";
    /// <summary>The cab: its floor and roof, half its width, its sections.</summary>
    private double _floor, _roof, _cabHalf;
    private HalfSection[] _cab = [];

    public Drawn Draw()
    {
        (_u, _end) = (D.Height / 4.5, D.Length / 2);
        (_hip, _ankle, _thigh, _shin) = (2.45 * _u, 0.34 * _u, 1.12 * _u, 1.5 * _u);
        _legs = Math.Min(0.86, Half - 0.42);
        _rest = Reach(new(0, _hip), new(0, _ankle), _thigh, _shin, 1);

        var sway = MakeStride(Bob);
        _hull = Kit.AddNode(new("Hull", Body, new(0, _hip, 0)) { Part = "hull", Joint = Range(sway, Vec3.Up, 0.02) with { Slides = true }, Stride = sway });
        foreach (var (side, letter) in Sides) DrawLeg(side, letter);
        DrawHips();
        DrawCab();
        DrawEngine();
        DrawRoof();
        foreach (var (side, letter) in Sides) DrawGun(side, letter);
        return new(new("legs", Maths.Round(26 * D.Length * D.Width * D.Height / 5) * 50) { Gauge = Maths.Fixed(2 * _legs, 3) });
    }

    // ---------------------------------------------------------------- gait

    /// <summary>The whole machine goes up and down twice in a stride.</summary>
    private double Bob(double t) => 0.05 * _u * Math.Cos(t * Math.PI * 4 + 0.4);

    // ---------------------------------------------------------------- legs

    private void DrawLeg(int side, char letter)
    {
        double x = side * _legs, step = 0.62 * _u, lift = 0.42 * _u, u = _u;
        Limb At(double t)
        {
            var (ahead, high) = Foot(t + (side > 0 ? 0 : 0.5));
            return Reach(new(0, _hip + Bob(t)), new(ahead * step, _ankle + high * lift), _thigh, _shin, 1);
        }
        string Joined(string name, string parent, Side pivot, string part, Stride stride) => Kit.AddNode(new($"{name}_{letter}", parent, pivot.At(x)) { Part = part, Joint = Range(stride, Vec3.Right), Stride = stride });
        Side hip = new(0, _hip), knee = _rest.Knee, ankle = new(0, _ankle);
        string thigh = Joined("Thigh", _hull, hip, "leg", MakeStride(t => Short(At(t).Upper - _rest.Upper)));
        string shin = Joined("Shin", thigh, knee, "leg", MakeStride(t => Short(At(t).Lower - At(t).Upper - (_rest.Lower - _rest.Upper))));
        string foot = Joined("Foot", shin, ankle, "foot", MakeStride(t => -Short(At(t).Lower - _rest.Lower)));

        DrawLimb(thigh, hip, knee, [(-0.1, 0.17), (0.12, 0.26), (0.62, 0.22), (1.02, 0.13)], Material.Paint, 0.17 * u, x);
        if (Near) DrawLimb(thigh, hip, knee, [(0.16, 0.17), (0.7, 0.14)], Material.Paint2, 0.03 * u, x + side * 0.18 * u);
        DrawLimb(shin, knee, ankle, [(-0.08, 0.1), (0.1, 0.19), (0.45, 0.17), (1.0, 0.085)], Material.Paint, 0.13 * u, x);
        if (Near) DrawLimb(shin, knee, ankle, [(0.12, 0.12), (0.5, 0.1)], Material.Paint2, 0.025 * u, x + side * 0.14 * u);
        Kit.Pin(thigh, hip, 0.27 * u, 0.24 * u, x: x);
        Kit.Pin(shin, knee, 0.22 * u, 0.16 * u, x: x);
        Kit.Pin(foot, ankle, 0.19 * u, 0.12 * u, x: x);
        if (Fine)
            foreach (var (at, r, part) in new[] { (hip, 0.15, thigh), (knee, 0.09, shin) })
                Kit.Tube(part, [at.At(x + side * 0.26 * u), at.At(x + side * 0.3 * u)], r * u, Material.Paint2, 10);
        if (Near)
            foreach (double q in new[] { -0.05, 0.05 })
            {
                Vec3 Behind(double along, double off) => new(x + q * u, Maths.Lerp(knee.Y, ankle.Y, along), Maths.Lerp(knee.Z, ankle.Z, along) - off * u);
                Kit.Tube(shin, [Behind(0.28, 0.2), Behind(0.84, 0.12)], [0.045 * u, 0.028 * u], Material.Chrome, 7);
            }

        DrawToe(foot, x, 0.09, 0.28, -0.08, 0.66, 0.11);
        DrawToe(foot, x, -0.09, -0.28, -0.08, 0.66, 0.11);
        DrawToe(foot, x, 0, 0, 0.05, -0.46, 0.13); // the heel
        Kit.Box(foot, new(x, 0.18 * u, 0), 0.4 * u, 0.3 * u, 0.4 * u, Material.Paint, 0.06 * u);
    }

    /// <summary>A beam along the line of a limb, given as shares of its length and half its thickness there.</summary>
    private void DrawLimb(string part, Side from, Side to, (double Along, double Thick)[] shape, Material material, double halfWidth, double x)
    {
        double length = Maths.Hypot(to.Z - from.Z, to.Y - from.Y);
        Side along = new((to.Z - from.Z) / length, (to.Y - from.Y) / length), across = new(-along.Y, along.Z);
        Kit.Beam(part, [.. shape.Select(s => new BeamStation(Go(from, along, s.Along * length, across, s.Thick * _u), Go(from, along, s.Along * length, across, -s.Thick * _u), halfWidth))], material, x);
    }

    private void DrawToe(string foot, double x, double off, double turn, double back, double front, double half)
    {
        double c = Math.Cos(turn), s = Math.Sin(turn), u = _u;
        Vec3[] Level(double taper, double yBack, double yFront)
        {
            Vec3 At(double across, double z, double y) => new(x + (off + across * c + z * s) * u, y * u, (z * c - across * s) * u);
            return [At(-half, back, yBack), At(half, back, yBack), At(half * taper, front, yFront), At(-half * taper, front, yFront)];
        }
        Prism(foot, Level(0.75, 0, 0), Level(0.5, 0.24, 0.09), Material.Paint2);
    }

    /// <summary>Hips, and the ring the cab turns on.</summary>
    private void DrawHips()
    {
        double u = _u, x = _legs - 0.1 * u;
        Kit.Tube(_hull, [new(-x, _hip, 0), new(x, _hip, 0)], 0.2 * u, Material.Mechanical, 14);
        Kit.Box(_hull, new(0, _hip + 0.02 * u, -0.02 * u), 0.9 * u, 0.5 * u, 0.86 * u, Material.Paint2, 0.12 * u);
        _floor = _hip + 0.4 * u;
        Kit.Tube(_hull, [new(0, _hip + 0.2 * u, 0), new(0, _floor + 0.02, 0)], 0.42 * u, Material.Mechanical, 18);
        _turret = Kit.AddNode(new("Turret", _hull, new(0, _floor, 0)) { Part = "turret", Joint = new(Vec3.Up, -2.6, 2.6), Cycle = [0, 0.35, 0.35, 0, -0.35, -0.35, -0.35, 0] });
    }

    // ---------------------------------------------------------------- cab

    /// <summary>A height in the cab, from 0 at its floor to 1 at its roof.</summary>
    private double Up(double share) => Maths.Lerp(_floor, _roof, share);

    /// <summary>The cab: a chin, a slit of glass, a sloping roof.</summary>
    private void DrawCab()
    {
        double w = _cabHalf = Math.Min(0.78 * _u, Half - 0.62 * _u), u = _u;
        _roof = D.Height - 0.34 * u;
        HalfSection Section(double z, double x1, double y1, double x2, double y2, double x3, double y3, double x4, double y4) =>
            new(z * _end, (0, Up(y1)), (x1 * w, Up(y1)), (x2 * w, Up(y2)), (x3 * w, Up(y3)), (x4 * w, Up(y4)), (0, Up(y4)));
        _cab =
        [
            Section(0.99, 0.36, 0.2, 0.46, 0.3, 0.46, 0.42, 0.4, 0.48),
            Section(0.72, 0.62, 0.06, 0.86, 0.26, 0.84, 0.52, 0.72, 0.62),
            Section(0.42, 0.74, 0, 1, 0.24, 0.96, 0.62, 0.74, 0.96),
            Section(-0.2, 0.76, 0, 1, 0.24, 0.98, 0.66, 0.74, 1),
            Section(-0.52, 0.72, 0.03, 0.94, 0.26, 0.92, 0.62, 0.68, 0.9),
        ];
        Skin(_turret, _cab, (i, j) => i == 1 && j >= 3 ? Material.GlassDark : j < 2 && i < 2 ? Material.Paint2 : Material.Paint, crease: 18);
        if (!Near) return;
        foreach (int side in CarBuild.BothSides)
        {
            Vec3 At(int i, int j) => _cab[i].Points[j].OnSide(side);
            foreach (int j in new[] { 3, 4 }) Kit.Tube(_turret, [At(1, j), At(2, j)], 0.028 * u, Material.Paint, 5);
            Kit.Tube(_turret, [At(1, 3), At(1, 4)], 0.028 * u, Material.Paint, 5);
        }
        Kit.Tube(_turret, [_cab[1].Points[5], _cab[2].Points[5]], 0.024 * u, Material.Paint, 5);
    }

    private void DrawEngine()
    {
        double w = _cabHalf, e = _end;
        Kit.Box(_turret, new(0, Up(0.46), -0.72 * e), 1.36 * w, (_roof - _floor) * 0.66, 0.46 * e, Material.Paint2, 0.1 * _u);
        if (!Near) return;
        foreach (double q in Fine ? BodyKit.Spread(0.24, 0.68, 6) : [0.46]) Kit.Box(_turret, new(0, Up(q), -0.955 * e), 1.0 * w, (Fine ? 0.045 : 0.4) * _u, 0.05, Material.Trim);
        BothTubes(_turret, [new(0.42 * w, Up(0.74), -0.76 * e), new(0.44 * w, Up(1.05), -0.8 * e), new(0.46 * w, Up(1.16), -0.92 * e)], 0.075 * _u, Material.Mechanical, 10); // exhausts
    }

    /// <summary>The hatch, an aerial, and a sensor that goes round.</summary>
    private void DrawRoof()
    {
        double w = _cabHalf, top = _roof, u = _u, z = -0.2 * _end;
        Hatch("Hatch", _turret, new(0, top - 0.012, 0), 0.3 * u);
        if (!Near) return;
        Kit.Tube(_turret, [new(-0.5 * w, top - 0.05, -0.3 * _end), new(-0.52 * w, D.Height, -0.42 * _end)], [0.016, 0.006], Material.Trim, 5);
        string sensor = Kit.AddNode(new("Sensor", _turret, new(0.5 * w, top + 0.1 * u, z)) { Part = "radar", Spin = Vec3.Up, Run = 1.8 });
        Kit.Tube(_turret, [new(0.5 * w, top - 0.04, z), new(0.5 * w, top + 0.12 * u, z)], 0.04 * u, Material.Mechanical, 7);
        Kit.Box(sensor, new(0.5 * w, top + 0.2 * u, z), 0.34 * u, 0.17 * u, 0.09 * u, Material.Trim, 0.03);
    }

    // ---------------------------------------------------------------- guns

    /// <summary>A gun on a shoulder that tips. Its two barrels slide back when it fires.</summary>
    private void DrawGun(int side, char letter)
    {
        double u = _u, x = side * (Half - 0.25 * u), y = Up(0.44), z = 0.02 * _end, muzzle = Math.Min(0.96 * _end, z + 1.5 * u), kick = -0.22 * u;
        Kit.Tube(_turret, [new(side * _cabHalf * 0.9, y, z), new(x, y, z)], 0.14 * u, Material.Mechanical, 12);
        string gun = Kit.AddNode(new($"Gun_{letter}", _turret, new(x, y, z)) { Part = "gun", Joint = new(Vec3.Right, -0.5, 0.5), Cycle = [0, -0.18, -0.18, 0.1, 0.1, -0.12, -0.12, 0] });
        string barrel = Kit.AddNode(new($"Barrel_{letter}", gun, new(x, y, z + 0.4 * u))
        {
            Part = "barrel", Joint = new(Vec3.Ahead, -0.24 * u, 0, true),
            Cycle = side > 0 ? [0, 0, kick, 0, 0, 0, kick, 0] : [0, 0, 0, kick, 0, kick, 0, 0],
        });
        Kit.Box(gun, new(x, y, z - 0.02 * _end), 0.44 * u, 0.5 * u, 0.96 * u, Material.Paint, 0.09 * u);
        if (Near)
        {
            Kit.Box(gun, new(x + side * 0.2 * u, y, z - 0.02 * _end), 0.09 * u, 0.3 * u, 0.66 * u, Material.Paint2);
            Kit.Box(gun, new(x, y - 0.31 * u, z - 0.12 * u), 0.28 * u, 0.2 * u, 0.42 * u, Material.Trim);
        }
        foreach (double o in new[] { 0.09, -0.09 })
        {
            Vec3 Along(double share) => new(x, y + o * u, Maths.Lerp(z + 0.42 * u, muzzle, share));
            Kit.Tube(barrel, [Along(-0.1), Along(0.7), Along(0.71), Along(0.97)], [0.045 * u, 0.04 * u, 0.062 * u, 0.062 * u], Material.Mechanical, 9);
            Kit.Tube(barrel, [Along(0.95), Along(1)], 0.034 * u, Material.Underbody);
        }
        Lamp($"Headlight_{letter}", _turret, new(side * _cabHalf * 0.62, Up(0.2), 0.76 * _end), 0.075 * u, 1);
        Lamp($"Taillight_{letter}", _turret, new(side * _cabHalf * 0.52, Up(0.16), -0.94 * _end), 0.05 * u, -1, Material.LightTail);
    }
}
