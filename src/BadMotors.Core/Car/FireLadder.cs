namespace BadMotors.Core;

/// <summary>A fire engine's body: lockers with roller shutters, and a ladder of three lengths on a turntable that rests over the cab.</summary>
internal sealed class FireLadder(CarBuild car, BedPlace at)
{
    private const string Body = "Body", Box = "Bed", Table = "Turntable";
    private readonly BodyKit _kit = new(car, spareFine: true);
    private readonly double _half = at.Width / 2, _top = Math.Min(car.Design.Height - 0.16, at.Y + 1.45), _foot = Math.Max(car.Design.Clearance + 0.06, at.Y - 0.62);

    public LampPlace Build()
    {
        MakeBox();
        MakeLadder();
        MakeJacks();
        return new(Body, at.Y - 0.16, at.Back - 0.012);
    }

    // ---------------------------------------------------------------- lockers

    private void MakeBox()
    {
        var d = car.Design;
        double w = at.Width, y = at.Y, front = at.Front, back = at.Back, middle = at.Middle, axle = car.Skin.Places.RearAxle;
        car.AddNode(new(Box, Body, new(0, y, middle)) { Part = "bed" });
        _kit.Box(Box, new(0, (y + _top) / 2, middle), w - 0.06, _top - y, at.Length, Material.Paint, chamfer: 0.05);
        _kit.Box(Box, new(0, _top + 0.012, middle), w - 0.24, 0.03, at.Length - 0.1, Material.Mechanical);

        // In front of the wheels and behind them it reaches further down.
        double wheelsFront = axle + (d.Axles > 1 ? d.WheelRadius * 2 + 0.14 : 0) + d.WheelRadius + 0.12, wheelsBack = axle - d.WheelRadius - 0.12;
        (double Front, double Back)[] pods = [.. new[] { (Front: front, Back: wheelsFront), (Front: wheelsBack, Back: back) }.Where(p => p.Front - p.Back > 0.35)];
        foreach (var pod in pods)
            foreach (int side in CarBuild.BothSides)
                _kit.Box(Box, new(side * (_half - 0.3), (_foot + y) / 2, (pod.Front + pod.Back) / 2), 0.54, y - _foot + 0.01, pod.Front - pod.Back, Material.Paint);
        if (_kit.Detail == 0) return;

        foreach (int side in CarBuild.BothSides)
        {
            int n = Math.Max(2, (int)Maths.Round(at.Length / 1.25));
            double step = (at.Length - 0.16) / n;
            for (int i = 0; i < n; i++)
            {
                double z1 = front - 0.08 - i * step, z0 = z1 - step + 0.07;
                Shutter(side, z0, z1, deep: pods.Any(p => z1 <= p.Front + 0.01 && z0 >= p.Back - 0.01));
            }
            _kit.Box(Box, new(side * (_half - 0.02), y + 0.045, middle), 0.04, 0.07, at.Length, Material.Paint2);
            _kit.Box(Box, new(side * (_half - 0.02), _top - 0.07, middle), 0.035, 0.1, at.Length - 0.04, Material.Paint2);
            foreach (double z in new[] { front - 0.14, back + 0.14 }) _kit.Box(Box, new(side * (_half - 0.07), _top + 0.06, z), 0.1, 0.09, 0.16, Material.LightBeacon);
        }

        // the pump at the back
        _kit.Box(Box, new(0, (y + _top) / 2, back - 0.004), w * 0.42, (_top - y) * 0.8, 0.03, Material.Rim);
        if (!_kit.Fine) return;
        foreach (double h in BodyKit.Spread(y + 0.16, _top - 0.16, 7)) _kit.Box(Box, new(0, h, back - 0.02), w * 0.41, 0.018, 0.012, Material.Mechanical);
        foreach (int side in CarBuild.BothSides) _kit.Tube(Box, [new(side * w * 0.3, y + 0.35, back - 0.05), new(side * w * 0.3, y + 0.35, back + 0.02)], 0.17, Material.Cargo, 14); // hoses
    }

    /// <summary>A roller shutter. A deep one reaches down beside the wheels.</summary>
    private void Shutter(int side, double back, double front, bool deep)
    {
        double low = deep ? _foot + 0.07 : at.Y + 0.1, high = _top - 0.16, z = (back + front) / 2;
        _kit.Box(Box, new(side * (_half - 0.026), (low + high) / 2, z), 0.03, high - low, front - back, Material.Rim);
        if (!_kit.Fine) return;
        foreach (double h in BodyKit.Spread(low, high, deep ? 9 : 6)) _kit.Box(Box, new(side * (_half - 0.01), h, z), 0.012, 0.018, front - back - 0.02, Material.Mechanical);
        _kit.Box(Box, new(side * (_half - 0.006), low + 0.06, z), 0.025, 0.03, (front - back) * 0.5, Material.Trim);
    }

    // ---------------------------------------------------------------- ladder

    private void MakeLadder()
    {
        double z = at.Back + Math.Min(0.85, at.Length * 0.24), y = Math.Max(car.Design.Height + 0.3, _top + 0.62), tip = car.Design.Length / 2 - 0.05;
        Side hub = new(z - 0.42, y), foot = new(hub.Z + 0.12, y - 0.44), head = new(hub.Z + 1.15, y - 0.05);
        var range = BodyKit.FitRange(foot, head, hub, -1.22, 0);
        double reach = Maths.Fixed((tip - hub.Z) * 0.72, 3); // how far the upper lengths slide out

        _kit.Tube(Box, [new(0, _top - 0.02, z), new(0, _top + 0.12, z)], 0.62, Material.Trim, 20);
        car.AddNode(new(Table, Body, new(0, _top + 0.12, z)) { Part = "turntable", Joint = new(Vec3.Up, -Math.PI, Math.PI), Cycle = [0, 0, 0, 0, 1.2, 1.2, 1.2, 1.2, 0, 0, 0, 0] });
        _kit.Tube(Table, [new(0, _top + 0.12, z), new(0, _top + 0.2, z)], 0.6, Material.Paint2, 20);
        foreach (int side in CarBuild.BothSides)
            _kit.Plate(Table, [new(hub.Z - 0.12, _top + 0.18), new(z + 0.42, _top + 0.18), new(hub.Z + 0.14, y + 0.1), new(hub.Z - 0.12, y + 0.1)], side * 0.36, side * 0.41, Material.Paint2);
        _kit.Pin(Table, hub, 0.44, 0.05);
        if (_kit.Detail > 0) // the operator's place
        {
            const double x = 0.56;
            if (car.Detail.Opens) car.Places.Add(new(Table, new(x, _top + 0.31, z - 0.4), "operator"));
            _kit.Box(Table, new(x, _top + 0.42, z - 0.1), 0.26, 0.42, 0.24, Material.Trim, chamfer: 0.03);
            _kit.Box(Table, new(x, _top + 0.26, z - 0.42), 0.34, 0.1, 0.32, Material.Seat);
            _kit.Box(Table, new(x, _top + 0.5, z - 0.57), 0.34, 0.42, 0.07, Material.Seat);
        }

        double low = range.Min;
        string below = Table;
        (double Half, double Up)[] lengths = [(0.31, 0), (0.25, 0.035), (0.19, 0.07)];
        for (int i = 0; i < lengths.Length; i++)
        {
            var (half, up) = lengths[i];
            double z0 = hub.Z + (i > 0 ? 0.25 + i * 0.12 : -0.1), z1 = tip - (2 - i) * 0.12;
            string part = car.AddNode(i == 0
                ? new("Ladder", below, hub.At(0)) { Part = "ladder", Joint = new(Vec3.Right, low, 0), Cycle = [0, 0, low * 0.5, low * 0.85, low * 0.85, low * 0.85, low * 0.85, low * 0.85, low * 0.85, low * 0.4, 0, 0] }
                : new($"Ladder_{i + 1}", below, new(0, y + up, z0)) { Part = "ladder", Joint = new(Vec3.Ahead, 0, reach, Slides: true), Cycle = [0, 0, 0, 0, 0, reach, reach, 0, 0, 0, 0, 0] });
            MakeLength(part, i, half, y + up, z0, z1);
            below = part;
        }
        foreach (int side in CarBuild.BothSides) _kit.Ram($"Ladder_{CarBuild.Letter(side)}", Table, foot, "Ladder", head, hub, range, side * 0.24, 0.05);
    }

    private void MakeLength(string part, int i, double half, double y, double z0, double z1)
    {
        double middle = (z0 + z1) / 2, length = z1 - z0;
        foreach (int side in CarBuild.BothSides)
        {
            _kit.Box(part, new(side * half, y, middle), 0.04, 0.07, length, Material.Rim);
            if (_kit.Detail == 0) continue;
            _kit.Box(part, new(side * half, y + 0.26 - i * 0.02, middle), 0.03, 0.035, length - 0.1, Material.Rim);
            int posts = _kit.Fine ? 10 : 2;
            for (int j = 0; j <= posts; j++) _kit.Box(part, new(side * half, y + 0.13, Maths.Lerp(z0 + 0.07, z1 - 0.07, (double)j / posts)), 0.022, 0.24, 0.022, Material.Rim);
        }
        if (_kit.Detail == 0) _kit.Box(part, new(0, y, middle), half * 2, 0.02, length, Material.Rim);
        else foreach (double z in BodyKit.Spread(z0, z1, _kit.Fine ? (int)Maths.Round(length / 0.32) : 5)) _kit.Box(part, new(0, y, z), half * 2, 0.03, 0.035, Material.Rim);

        if (i < 2 || !_kit.Fine) return; // a nozzle and two lamps at the very end
        _kit.Tube(part, [new(0, y + 0.03, z1 - 0.3), new(0, y + 0.17, z1 - 0.26), new(0, y + 0.19, z1 + 0.08)], [0.03, 0.045, 0.035], Material.Paint, 8);
        foreach (int side in CarBuild.BothSides) _kit.Tube(part, [new(side * half, y + 0.31, z1 - 0.14), new(side * half, y + 0.31, z1 - 0.03)], [0.05, 0.075], Material.LightHead, 8);
    }

    /// <summary>The jacks are down before anything goes up.</summary>
    private void MakeJacks()
    {
        foreach (var (end, z) in new[] { ('F', at.Front - 0.18), ('R', at.Back + 0.2) })
            foreach (int side in CarBuild.BothSides)
            {
                double x = side * (_half - 0.16), low = _foot + 0.02, down = 0.06 - low;
                string jack = car.AddNode(new($"Jack_{end}{CarBuild.Letter(side)}", Body, new(x, low, z)) { Part = "jack", Joint = new(Vec3.Up, -(low - 0.06), 0, Slides: true), Cycle = [0, .. Enumerable.Repeat(down, 10), 0] });
                _kit.Tube(jack, [new(x, low, z), new(x, at.Y - 0.02, z)], 0.05, Material.Chrome, 8);
                _kit.Box(jack, new(x, low - 0.03, z), 0.3, 0.06, 0.24, Material.Mechanical);
            }
    }
}
