namespace BadMotors.Core;

/// <summary>
/// A rear loader for rubbish. The tailgate carries the hopper and the press, and swings up to empty the body; two bins are tipped in from behind.
/// A bin has the same joint as the comb that lifts it, but stands on its own, so the tailgate can go up without it.
/// </summary>
internal sealed class RefuseBody
{
    private const string Body = "Body", Tub = "Bed", Gate = "Tailgate", Press = "Press";
    private const double Wall = 0.05;

    private readonly CarBuild _car;
    private readonly BodyKit _kit;
    private readonly BedPlace _at;
    /// <summary>Everything at the back shrinks along with a short bed.</summary>
    private readonly double _scale;
    private readonly double _half, _top, _split;
    /// <summary>The middle of the round hopper, which the press turns about, and its radius.</summary>
    private readonly Side _axle;
    private readonly double _radius;
    /// <summary>The lip of the hopper.</summary>
    private readonly Side _sill;

    public RefuseBody(CarBuild car, BedPlace at)
    {
        (_car, _kit, _at) = (car, new(car, spareFine: true), at);
        var d = car.Design;
        _scale = Math.Min(1, at.Length / 4.2);
        double deep = 1.5 * _scale;
        _split = at.Back + deep; // where the tailgate begins
        _half = at.Width / 2 - 0.1;
        _top = Math.Max(d.Height + 0.12, at.Y + 2.0);
        bool low = _split < car.Skin.Places.RearAxle - d.WheelRadius - 0.05; // clear of the wheels it can hang lower
        _axle = new(_split - 0.68 * _scale, at.Y + (low ? 0.95 : 1.24) * _scale);
        _radius = 1.2 * _scale;
        _sill = new(at.Back, _axle.Y - _radius * 0.72);
    }

    public LampPlace Build()
    {
        MakeTub();
        MakeGate();
        foreach (int side in CarBuild.BothSides) MakeBin(side);
        return new(Gate, _sill.Y - 0.02, _at.Back - 0.045);
    }

    /// <summary>The body: hollow, ribbed, a little rounded at the top.</summary>
    private void MakeTub()
    {
        const Material paint = Material.Paint2;
        double foot = _at.Y + 0.02, front = _at.Front, middle = (front + _split) / 2, length = front - _split, high = _top - foot, centre = (foot + _top) / 2;
        _car.AddNode(new(Tub, Body, new(0, _at.Y, middle)) { Part = "bed" });
        double wall = front - Wall;
        _car.AddSpace(new(Tub, new(0, foot + 0.04, (_split + wall) / 2), (_half - Wall) * 2, high - 0.14, wall - _split));
        _kit.Box(Tub, new(0, foot, middle), _half * 2, 0.08, length, Material.Trim);
        _kit.Box(Tub, new(0, _top - 0.05, middle), _half * 2, 0.1, length, paint, chamfer: 0.06);
        _kit.Box(Tub, new(0, centre, front - Wall / 2), _half * 2 - Wall * 2, high - 0.12, Wall, paint);
        foreach (int side in CarBuild.BothSides)
        {
            _kit.Box(Tub, new(side * (_half - Wall / 2), centre - 0.03, middle), Wall, high - 0.06, length, paint);
            if (_kit.Detail == 0) continue;
            if (_kit.Fine) foreach (double z in new[] { front - 0.05, _split + 0.05 }) _kit.Box(Tub, new(side * (_half + 0.02), centre - 0.02, z), 0.06, high - 0.1, 0.1, paint);
            _kit.Box(Tub, new(side * (_half + 0.02), foot + 0.02, middle), 0.06, 0.12, length, Material.Trim);
            foreach (double h in new[] { 0.2, 0.86 }) _kit.Box(Tub, new(side * (_half + 0.015), Maths.Lerp(foot, _top, h), middle), 0.05, 0.07, length - 0.18, paint);
            if (!_kit.Fine) continue;
            for (int i = 1; i < 4; i++)
                foreach (var (a, b) in new[] { (0.04, 0.2), (0.86, 0.96) })
                    _kit.Box(Tub, new(side * (_half + 0.012), Maths.Lerp(foot, _top, (a + b) / 2), Maths.Lerp(front, _split, i / 4.0)), 0.04, high * (b - a), 0.07, paint);
        }
    }

    private void MakeGate()
    {
        const Material paint = Material.Paint2;
        double q = _scale, back = _at.Back, y = _at.Y, r = _radius, cover = _axle.Y + 0.52 * q;
        int steps = _kit.Detail > 0 ? 7 : 3;
        Side[] arc = [.. Enumerable.Range(0, steps + 1).Select(i =>
        {
            double a = Maths.Lerp(Math.Asin((_axle.Z - back) / r), -Math.Asin(Math.Min(0.95, (_split - _axle.Z) / r)), (double)i / steps);
            return new Side(_axle.Z - Math.Sin(a) * r, _axle.Y - Math.Cos(a) * r);
        })];
        Side hub = new(_split, _top - 0.05), foot = new(_split + 0.3 * q, y + 0.5 * q), head = new(_split - 0.22 * q, y + 1.15 * q);
        var open = BodyKit.FitRange(foot, head, hub, 0, 1.3);
        _car.AddNode(new(Gate, Body, hub.At(0)) { Part = "tailgate", Joint = new(Vec3.Right, 0, open.Max), Cycle = [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, open.Max, open.Max] });

        arc[^1] = arc[^1] with { Z = _split - 0.004 };
        Side[] roof = [new(_split - 0.004, _top), new(_split - 0.62 * q, _top), new(back, cover)];
        foreach (int side in CarBuild.BothSides) _kit.Plate(Gate, [.. roof, .. arc], side * (_half - Wall), side * _half, paint);
        _kit.Beam(Gate, [.. roof.Select((p, i) => new BeamStation(p, new(p.Z + (i == 2 ? 0.05 : 0), p.Y - (i == 2 ? 0.03 : 0.06)), _half - 0.005))], paint);
        _kit.Beam(Gate, [.. arc.Select(p => new BeamStation(Side.Mix(p, _axle, 0.035), p, _half - 0.005))], Material.Mechanical); // the hopper
        _kit.Box(Gate, new(0, _sill.Y - 0.02, back + 0.02), _half * 2 + 0.04, 0.2, 0.09, Material.Trim); // and the bar along its lip
        GateTrim(cover);

        // The press swings back over the hopper, then pushes everything forward.
        double reach = r - 0.06;
        _car.AddNode(new(Press, Gate, _axle.At(0)) { Part = "press", Joint = new(Vec3.Right, -0.5, 0.66), Cycle = [0, -0.4, -0.4, -0.4, -0.4, -0.4, 0.62, 0.62, -0.45, 0, 0, 0] });
        (double Z, double Y, double Half)[] blade = [(0, 0.1, 0.05), (0.05, -0.5 * reach, 0.05), (0.02, -0.82 * reach, 0.04), (-0.1, -Math.Sqrt(reach * reach - 0.01), 0.012)];
        _kit.Beam(Press, [.. blade.Select(b => new BeamStation(new(_axle.Z + b.Z - b.Half, _axle.Y + b.Y), new(_axle.Z + b.Z + b.Half, _axle.Y + b.Y), _half - Wall - 0.03))], Material.Frame);
        _kit.Pin(Gate, _axle, _half + 0.03, 0.06);

        foreach (int side in CarBuild.BothSides)
        {
            _kit.Ram($"Tailgate_{CarBuild.Letter(side)}", Body, foot, Gate, head, hub, open, side * (_half + 0.06), 0.045);
            if (_kit.Detail == 0) continue;
            _kit.Box(Body, foot.At(side * (_half + 0.03)), 0.1, 0.16, 0.16, Material.Trim);
            _kit.Box(Gate, head.At(side * (_half + 0.02)), 0.08, 0.14, 0.14, Material.Trim);
        }
    }

    /// <summary>Lamps, and rails to hold on to.</summary>
    private void GateTrim(double cover)
    {
        double q = _scale, back = _at.Back;
        if (_kit.Detail == 0) return;
        foreach (int side in CarBuild.BothSides)
        {
            _kit.Box(Gate, new(side * (_half + 0.012), cover - 0.12 * q, back + 0.22 * q), 0.03, 0.34 * q, 0.2 * q, Material.LightIndicator);
            _kit.Box(Gate, new(side * (_half + 0.012), _sill.Y + 0.32 * q, back + 0.18 * q), 0.03, 0.22 * q, 0.16 * q, Material.Trim);
            if (!_kit.Fine) continue;
            _kit.Box(Gate, new(side * (_half + 0.03), _sill.Y + 0.27 * q, back + 0.18 * q), 0.02, 0.05, 0.05, Material.LightTail);
            _kit.Box(Gate, new(side * (_half + 0.03), _sill.Y + 0.36 * q, back + 0.18 * q), 0.02, 0.05, 0.05, Material.LightReverse);
        }
        if (!_kit.Fine) return;
        _kit.Box(Gate, new(0, cover + 0.08, back - 0.012), _half * 1.5, 0.05, 0.05, Material.Trim);
        foreach (int side in CarBuild.BothSides)
        {
            double x = side * (_half - 0.08);
            _kit.Tube(Gate, [new(x, cover - 0.04, back + 0.02), new(x, cover - 0.08, back - 0.1), new(x, _sill.Y + 0.35, back - 0.1), new(x, _sill.Y + 0.3, back)], 0.016, Material.LightIndicator, 5);
        }
    }

    /// <summary>A bin behind the truck, and the comb that tips it in.</summary>
    private void MakeBin(int side)
    {
        const double height = 1.06, tipped = 2.35;
        char s = CarBuild.Letter(side);
        double back = _at.Back, x = side * Math.Min(0.42, _half * 0.45), z = back - 0.07 - 0.29; // the bin's middle
        var hinge = new Side(back - 0.06, Math.Max(_sill.Y + 0.2, height + 0.28));
        double[] tip = side > 0 ? [0, tipped, tipped, 0, 0, 0, 0, 0, 0, 0, 0, 0] : [0, 0, 0, tipped, tipped, 0, 0, 0, 0, 0, 0, 0];
        var joint = new Joint(Vec3.Right, 0, tipped);
        string comb = _car.AddNode(new($"Comb_{s}", Gate, hinge.At(x)) { Part = "bin lift", Joint = joint, Cycle = tip });
        string bin = _car.AddNode(new($"Bin_{s}", Body, hinge.At(x)) { Part = "bin", StandsAlone = true, Joint = joint, Cycle = tip });

        _kit.Pin(comb, hinge, 0.22, 0.035, Material.Mechanical, x);
        foreach (double e in new[] { -0.16, 0.16 }) _kit.Box(comb, new(x + e, (hinge.Y + height - 0.12) / 2, back - 0.045), 0.06, hinge.Y - height + 0.16, 0.035, Material.Mechanical);
        _kit.Box(comb, new(x, height - 0.06, back - 0.045), 0.4, 0.09, 0.035, Material.LightIndicator);

        Vec3[] Outline(double h, double size)
        {
            double wide = Maths.Lerp(0.21, 0.27, h / height), deep = 0.27 * size;
            return [new(x - wide, h, z - deep), new(x + wide, h, z - deep), new(x + wide, h, z + deep), new(x - wide, h, z + deep)];
        }
        CarBuild.Claim(_car.Mesh.Prism(Outline(0.07, 0.86), Outline(height, 1), Material.Bin), bin);
        string lid = _car.AddNode(new($"Lid_{s}", bin, new(x, height + 0.02, z - 0.27)) { Part = "lid", StandsAlone = true, Joint = new(Vec3.Right, -1.9, 0), Cycle = [.. tip.Select(v => v != 0 ? -1.5 : 0)] });
        _kit.Box(lid, new(x, height + 0.02, z + 0.01), 0.58, 0.05, 0.58, Material.Bin);
        if (_kit.Detail == 0) return;
        _kit.Box(lid, new(x, height + 0.055, z), 0.44, 0.03, 0.4, Material.Bin);
        _kit.Tube(bin, [new(x - 0.2, height - 0.02, z - 0.33), new(x + 0.2, height - 0.02, z - 0.33)], 0.016, Material.Bin, 5);
        foreach (int e in new[] { -1, 1 })
        {
            _kit.Tube(bin, [new(x + e * 0.215, 0.1, z - 0.21), new(x + e * 0.26, 0.1, z - 0.21)], 0.1, Material.Rubber, 12);
            _kit.Box(bin, new(x + e * 0.2, height - 0.03, z - 0.29), 0.03, 0.05, 0.1, Material.Bin);
        }
    }
}
