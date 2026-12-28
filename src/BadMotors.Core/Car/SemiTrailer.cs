namespace BadMotors.Core;

/// <summary>What a semi-trailer looks like and where it hangs.</summary>
internal sealed record SemiPlan
{
    /// <summary>box, curtain, flat, tank, dump, low or cars.</summary>
    public required string Kind { get; init; }
    public required double Length { get; init; }
    public required double Width { get; init; }
    public required double Height { get; init; }
    public required double WheelRadius { get; init; }
    /// <summary>Where the kingpin is: its height, and its place along the vehicle.</summary>
    public required double CoupleY { get; init; }
    public required double Kingpin { get; init; }
    /// <summary>Two axles with twin tyres at the very back, instead of three with wide ones under the middle.</summary>
    public required bool IsAmerican { get; init; }
    public required string Cargo { get; init; }
    /// <summary>Behind a tractor: its legs are wound up, nothing on it works, and it does without the smallest parts.</summary>
    public bool OnTheRoad { get; init; }
}

/// <summary>What a car carrier or low loader offers to the cars on it, for a game: heights and places in metres.</summary>
public sealed record CarDeck(double Floor, double Width, double Front, double Rear)
{
    /// <summary>Room between the two decks, and the height of the upper one.</summary>
    public double? Height { get; init; }
    public double? Upper { get; init; }
}

/// <summary>
/// Semi-trailers, drawn from the coupling back, so that the same trailer stands by itself on its legs or hangs on a tractor.
/// Every one couples at the same height, unless its wheels need more room.
/// </summary>
internal sealed class SemiTrailer
{
    private const string Body = "Body";
    /// <summary>Distance from the kingpin to the front wall.</summary>
    public const double Nose = 1.05;
    /// <summary>Thickness of the walls of a box, and of its doors.</summary>
    private const double Wall = 0.035, DoorThickness = 0.04;

    public static double CoupleHeight(double wheelRadius) => Math.Max(1.16, wheelRadius * 2 + 0.14);

    private readonly BodyKit _kit;
    private readonly SemiPlan _plan;
    private readonly bool _near, _fine, _standsAlone;
    private readonly double _front, _back, _half, _tyre;

    /// <summary>The axles, as Z, from the front.</summary>
    public double[] Axles { get; }
    /// <summary>Set by the trailers that carry cars.</summary>
    public CarDeck? Deck { get; private set; }

    public SemiTrailer(BodyKit kit, SemiPlan plan)
    {
        (_kit, _plan, _near, _fine, _standsAlone) = (kit, plan, kit.Detail > 0, kit.Fine, !plan.OnTheRoad);
        double r = plan.WheelRadius, length = plan.Length, gap = 2 * r + 0.28;
        _front = plan.Kingpin + Nose;
        _back = _front - length;
        _half = plan.Width / 2;
        _tyre = plan.IsAmerican ? 0.26 : 0.36;
        int n = plan.IsAmerican ? 2 : 3;
        double stern = plan.Kind is "low" or "cars" or "dump" ? r + 0.55
            : plan.IsAmerican ? r + 0.62 : Math.Min(Math.Max(r + 0.7, length * 0.24 - gap / 2), length - 2 * gap - r - 5.2);
        Axles = [.. Enumerable.Range(0, n).Select(i => _back + Math.Max(r + 0.5, stern) + (n - 1 - i) * gap)];
    }

    /// <summary>A trailer by itself, on its legs.</summary>
    public static Drawn Alone(BodyKit kit)
    {
        var d = kit.Car.Design;
        double radius = Math.Min(0.56, d.WheelRadius), y = CoupleHeight(radius), pin = d.Length / 2 - Nose;
        var trailer = new SemiTrailer(kit, new()
        {
            Kind = d.Carries!, Length = d.Length, Width = d.Width, Height = Math.Max(d.Height, y + 1), WheelRadius = radius, CoupleY = y, Kingpin = pin, IsAmerican = d.Us, Cargo = d.Cargo,
        });
        trailer.Build();
        double perMetre = d.Carries switch { "box" => 460, "curtain" => 480, "flat" => 380, "tank" => 520, "dump" => 480, "low" => 640, _ => 620 };
        return new(new("road", Maths.Round(d.Length * perMetre / 10) * 10) { Wheelbase = pin - (trailer.Axles[0] + trailer.Axles[^1]) / 2, Hold = trailer.Deck },
            new("kingpin", new(0, Maths.Fixed(y, 3), Maths.Fixed(pin, 3))));
    }

    public void Build()
    {
        switch (_plan.Kind)
        {
            case "box": ClosedBox(Chassis(), soft: false); break;
            case "curtain": ClosedBox(Chassis(), soft: true); break;
            case "flat": Flatbed(Chassis()); break;
            case "tank": Tank(Chassis()); break;
            case "dump": Tipper(Chassis()); break;
            case "low": LowLoader(); break;
            case "cars": CarCarrier(); break;
            default: throw new InvalidOperationException($"There's no semi-trailer of the kind \"{_plan.Kind}\".");
        }
    }

    private static BeamStation Station(double z, double top, double bottom, double halfWidth) => new(new(z, top), new(z, bottom), halfWidth);

    private static IEnumerable<double> Spread(double from, double to, int n) => BodyKit.Spread(from, to, n);

    // ---------------------------------------------------------------- what's under every body

    /// <summary>Kingpin plate, axles, wheels, legs, bumper and lamps. Returns the height of the deck.</summary>
    /// <param name="lowDeck">Its height when it lies lower than the coupling. Such a trailer has its own frame.</param>
    /// <param name="legsAt">Where the legs stand, if they can't stand in their usual place.</param>
    private double Chassis(double? lowDeck = null, double? legsAt = null)
    {
        double couple = _plan.CoupleY, deck = lowDeck ?? couple + 0.12, low = couple - 0.26, legs = legsAt ?? LegsAt;
        bool guards = !_plan.IsAmerican && lowDeck is null;
        if (lowDeck is null) Frame(deck, low);
        _kit.Slab(Body, (-0.62, 0.62), (couple - 0.004, couple + 0.03), (_plan.Kingpin - 0.75, _plan.Kingpin + 0.75), Material.Mechanical);
        if (_standsAlone)
        {
            string pin = _kit.AddNode(new("Kingpin", Body, new(0, couple, _plan.Kingpin)) { Part = "coupling", Couples = "kingpin" });
            _kit.Tube(pin, [new(0, couple - 0.09, _plan.Kingpin), new(0, couple + 0.01, _plan.Kingpin)], 0.038, Material.Mechanical, 10);
        }
        FitWheels(deck, low, guards);
        Legs(deck, legs);
        if (guards && _near) SideGuards(deck, legs - 0.25, Axles[0] + _plan.WheelRadius + 0.25);
        Stern(deck, low);
        return deck;
    }

    private double LegsAt => _plan.Kingpin - (_standsAlone ? 2.55 : 2.7);

    private void Frame(double deck, double low)
    {
        double sag = _plan.Kingpin - 2.2, couple = _plan.CoupleY;
        foreach (int side in Workshop.BothSides)
            _kit.Beam(Body, [Station(_front - 0.12, deck - 0.02, couple, 0.05), Station(sag + 0.5, deck - 0.02, couple, 0.05), Station(sag, deck - 0.02, low, 0.05), Station(_back + 0.08, deck - 0.02, low + 0.06, 0.05)], Material.Trim, side * 0.46);
    }

    private void FitWheels(double deck, double low, bool guards)
    {
        double r = _plan.WheelRadius, x = _half - 0.05 - _tyre / 2;
        bool twin = _plan.IsAmerican;
        foreach (var (i, z) in Axles.Index())
        {
            _kit.Box(Body, new(0, r, z), _plan.Width - 0.7, 0.13, 0.13, Material.Mechanical);
            if (_fine) foreach (int side in Workshop.BothSides) _kit.Beam(Body, [Station(z + 0.42, low + 0.04, low - 0.08, 0.05) with { Bottom = new(z + 0.5, low - 0.08) }, Station(z, r + 0.08, r - 0.08, 0.05)], Material.Trim, side * 0.46);
            foreach (int side in Workshop.BothSides)
            {
                var hub = new Vec3(side * x, r, z);
                string part = _kit.AddNode(new($"Wheel_{(_standsAlone ? "" : "T")}{i + 1}{Workshop.Letter(side)}", Body, hub)
                {
                    Part = "wheel", Wheel = new(Maths.Fixed(r, 3), Maths.Fixed(twin ? _tyre * 2 + 0.03 : _tyre, 3), side, i, 0),
                });
                LorryWheel.Draw(_kit.Car, part, hub, side, r, _tyre, twin, many: !_standsAlone);
            }
        }
        if (_fine && guards)
            foreach (int side in Workshop.BothSides)
                foreach (double z in Axles) _kit.Mudguard(Body, new(z, r), Math.Min(r + 0.055, deck - 0.05 - r), 0.018, [0.35, 0.95, 1.57, 2.19, 2.79], _tyre / 2 + 0.03, Material.Plastic, side * x);
        if (_near) foreach (int side in Workshop.BothSides) _kit.Box(Body, new(side * x, Maths.Lerp(r * 0.45, deck, 0.4), Axles[^1] - r - 0.12), _tyre * (twin ? 2 : 1) + 0.05, (deck - r * 0.45) * 0.72, 0.012, Material.Rubber); // mud flaps
    }

    /// <summary>Two legs to stand on, wound up while a tractor carries the front.</summary>
    private void Legs(double deck, double z)
    {
        double couple = _plan.CoupleY, up = _standsAlone ? 0 : 0.42;
        foreach (int side in Workshop.BothSides)
        {
            double x = side * 0.72;
            _kit.Box(Body, new(x, Maths.Lerp(couple - 0.62, deck, 0.5), z), 0.13, deck - couple + 0.62, 0.13, Material.Mechanical);
            string leg = _standsAlone ? _kit.AddNode(new($"Leg_{Workshop.Letter(side)}", Body, new(x, 0, z)) { Part = "leg", Joint = new(Vec3.Up, 0, 0.42, Slides: true), Cycle = [0, 0.42, 0.42, 0] }) : Body;
            _kit.Box(leg, new(x, up + (couple - 0.6 - up) / 2 + 0.05, z), 0.095, couple - 0.5 - up, 0.095, Material.Mechanical);
            _kit.Box(leg, new(x, up + 0.02, z), 0.26, 0.04, 0.26, Material.Trim);
        }
        if (!_near) return;
        _kit.Box(Body, new(0, couple - 0.34, z), 1.4, 0.06, 0.06, Material.Mechanical);
        if (_fine && _standsAlone) // the crank
            _kit.Tube(Body, [new(0.78, couple - 0.3, z + 0.02), new(_half - 0.06, couple - 0.3, z + 0.02), new(_half - 0.06, couple - 0.5, z + 0.02)], 0.014, Material.Mechanical, 5);
    }

    /// <summary>Rails between the legs and the wheels, so that nobody gets under there.</summary>
    private void SideGuards(double deck, double from, double to)
    {
        if (from - to <= 0.8) return;
        foreach (int side in Workshop.BothSides)
        {
            foreach (double y in new[] { 0.5, 0.82 }) _kit.Box(Body, new(side * (_half - 0.04), y, (from + to) / 2), 0.03, 0.12, from - to, Material.Rim);
            foreach (double z in Spread(from - 0.2, to + 0.2, 3)) _kit.Box(Body, new(side * (_half - 0.075), Maths.Lerp(0.44, deck, 0.5), z), 0.04, deck - 0.44, 0.06, Material.Trim);
        }
    }

    private void Stern(double deck, double low)
    {
        const double height = 0.56;
        string bumper = _kit.AddNode(new(_standsAlone ? "Bumper_Rear" : "Bumper_Trailer", Body, Vec3.Zero) { Part = "bumper" });
        _kit.Box(bumper, new(0, height, _back + 0.1), _plan.Width - 0.12, 0.12, 0.08, _plan.IsAmerican ? Material.Trim : Material.Rim);
        foreach (int side in Workshop.BothSides) _kit.Box(bumper, new(side * 0.46, Maths.Lerp(height, low + 0.1, 0.5), _back + 0.12), 0.08, low + 0.16 - height, 0.08, Material.Trim);
        foreach (int side in Workshop.BothSides)
        {
            string lamp = _kit.AddNode(new($"Taillight_{(_standsAlone ? "" : "T")}{Workshop.Letter(side)}", Body, Vec3.Zero) { Light = "tail" });
            double x = side * (_half - 0.27), y = Math.Min(deck - 0.12, 0.98);
            _kit.Box(lamp, new(x, y, _back + 0.05), 0.44, 0.15, 0.06, Material.Trim);
            _kit.Box(lamp, new(x + side * 0.1, y, _back + 0.015), 0.2, 0.1, 0.02, Material.LightTail);
            _kit.Box(lamp, new(x - side * 0.1, y, _back + 0.015), 0.12, 0.1, 0.02, Material.LightIndicator);
            if (!_fine) continue;
            _kit.Box(Body, new(x - side * 0.02, Maths.Lerp(y, deck, 0.6), _back + 0.09), 0.05, 0.1, 0.05, Material.Trim);
            if (_plan.Kind is not ("box" or "curtain" or "flat")) continue;
            foreach (double z in Spread(_front - 0.8, _back + 0.8, 4)) _kit.Box(lamp, new(side * (_half - 0.012), deck - 0.07, z), 0.03, 0.05, 0.1, Material.LightIndicator); // marker lamps along the side
        }
        if (_fine) _kit.Box(Body, new(0, 0.78, _back + 0.05), 0.52, 0.11, 0.012, Material.Plate);
        if (_near) _kit.Box(Body, new(0, 0.86, _back + 0.08), _plan.Width - 1, 0.05, 0.04, Material.Trim);
    }

    // ---------------------------------------------------------------- box and curtains

    /// <summary>Four walls, a roof and two doors at the back. Close up it's hollow; from afar it's one block.</summary>
    private void ClosedBox(double floor, bool soft)
    {
        double roof = _plan.Height, back = _back + 0.07, length = _front - back, middle = (_front + back) / 2, half = _half;
        _kit.Slab(Body, (-half + 0.01, half - 0.01), (floor - 0.1, floor), (_back + 0.02, _front - 0.01), Material.Trim);
        _kit.AddSpace(new(Body, new(0, floor + 0.02, (back + _front - Wall) / 2), _plan.Width - Wall * 2, roof - Wall - floor - 0.02, _front - Wall - back));
        if (!_kit.Car.Detail.Opens) _kit.Slab(Body, (-half, half), (floor, roof), (back, _front), Material.Paint);
        else
        {
            _kit.Slab(Body, (-half + Wall, half - Wall), (floor, floor + 0.02), (back, _front - Wall), Material.Wood);
            foreach (int side in Workshop.BothSides) _kit.Slab(Body, (side * (half - Wall), side * half), (floor, roof - Wall), (back, _front - Wall), Material.Paint);
            _kit.Slab(Body, (-half, half), (floor, roof - Wall), (_front - Wall, _front), Material.Paint);
            _kit.Slab(Body, (-half, half), (roof - Wall, roof), (back, _front), soft ? Material.Canvas : Material.Paint);
        }
        if (_near)
            foreach (int side in Workshop.BothSides) // rails and corner posts
            {
                var metal = _plan.IsAmerican ? Material.Chrome : Material.Rim;
                _kit.Box(Body, new(side * (half - 0.01), floor - 0.02, middle), 0.05, 0.13, length, metal);
                _kit.Box(Body, new(side * (half - 0.01), roof - 0.035, middle), 0.045, 0.085, length + 0.01, metal);
                _kit.Box(Body, new(side * (half - 0.03), (floor + roof) / 2, _front - 0.02), 0.08, roof - floor, 0.06, metal);
            }
        if (_fine && (soft || _standsAlone)) Flanks(floor, roof, length, soft);
        Doors(floor, roof, back);
        _kit.Slab(Body, (-half + 0.07, half - 0.07), (roof - 0.09, roof), (back - 0.065, back), Material.Trim);
        _kit.Slab(Body, (-half + 0.07, half - 0.07), (floor - 0.06, floor + 0.03), (back - 0.065, back), Material.Trim);
    }

    /// <summary>Straps and buckles on a curtain, or the seams of a box.</summary>
    private void Flanks(double floor, double roof, double length, bool soft)
    {
        foreach (int side in Workshop.BothSides)
            if (soft)
                foreach (double z in Spread(_front - 0.4, _back + 0.45, (int)Maths.Round(length / 0.95)))
                {
                    _kit.Box(Body, new(side * (_half + 0.004), Maths.Lerp(floor, roof, 0.49), z), 0.014, (roof - floor) * 0.93, 0.045, Material.Trim);
                    if (_standsAlone) _kit.Box(Body, new(side * (_half + 0.012), floor + 0.1, z), 0.022, 0.1, 0.07, Material.Chrome);
                }
            else
                foreach (double z in Spread(_front - 0.62, _back + 0.68, (int)Maths.Round(length / 1.22)))
                    _kit.Box(Body, new(side * (_half + 0.002), (floor + roof) / 2, z), 0.012, roof - floor - 0.16, 0.035, Material.Paint);
    }

    private void Doors(double floor, double roof, double back)
    {
        double z = back - DoorThickness;
        foreach (int side in Workshop.BothSides)
        {
            _kit.Box(Body, new(side * (_half - 0.035), (floor + roof) / 2, back - 0.03), 0.07, roof - floor, 0.07, Material.Trim);
            string door = _kit.AddNode(new($"Door_{(_standsAlone ? "B" : "T")}{Workshop.Letter(side)}", Body, new(side * (_half - 0.07), floor, z)) { Hinge = new(Vec3.Up, -side * 1.9), Part = "door" });
            _kit.Slab(door, (side * 0.006, side * (_half - 0.075)), (floor + 0.03, roof - 0.09), (z, back), Material.Paint);
            if (!_near) continue;
            foreach (double q in _fine ? [0.3, 0.72] : new[] { 0.5 }) // the bars that lock it
            {
                double x = side * _half * q;
                _kit.Tube(door, [new(x, floor + 0.02, z - 0.022), new(x, roof - 0.07, z - 0.022)], 0.016, Material.Rim, 5);
                if (_fine) _kit.Box(door, new(x - side * 0.12, floor + 0.62 + q * 0.2, z - 0.03), 0.27, 0.035, 0.025, Material.Mechanical);
            }
            if (!_fine || !_standsAlone) continue;
            foreach (double q in new[] { 0.12, 0.38, 0.64, 0.9 }) _kit.Box(door, new(side * (_half - 0.13), Maths.Lerp(floor, roof, q), z - 0.008), 0.13, 0.05, 0.02, Material.Mechanical);
        }
    }

    // ---------------------------------------------------------------- flatbed and tank

    private void Flatbed(double y)
    {
        double middle = (_front + _back) / 2, length = _front - _back;
        bool container = _plan.Cargo == "container", logs = _plan.Cargo == "logs";
        _kit.Box(Body, new(0, y - 0.02, middle), _plan.Width - 0.08, 0.06, length, Material.Wood);
        foreach (int side in Workshop.BothSides) _kit.Box(Body, new(side * (_half - 0.02), y - 0.05, middle), 0.05, 0.15, length + 0.01, Material.Paint);
        foreach (double z in new[] { _front, _back }) _kit.Box(Body, new(0, y - 0.05, z), _plan.Width, 0.15, 0.05, Material.Paint);
        if (!container) // a headboard
        {
            _kit.Box(Body, new(0, y + 0.55, _front - 0.02), _plan.Width - 0.1, 1.1, 0.05, Material.Paint);
            if (_fine) foreach (double x in new[] { -0.8, 0, 0.8 }) _kit.Box(Body, new(x, y + 0.55, _front - 0.06), 0.07, 1.08, 0.05, Material.Trim);
        }
        if (logs) foreach (int side in Workshop.BothSides) foreach (double z in Spread(_front - 0.9, _back + 0.8, 5)) _kit.Box(Body, new(side * (_half - 0.05), y + 0.72, z), 0.07, 1.44, 0.09, Material.Mechanical);
        if (_fine) foreach (int side in Workshop.BothSides) foreach (double z in Spread(_front - 0.7, _back + 0.7, _standsAlone ? 9 : 5)) _kit.Box(Body, new(side * (_half + 0.012), y - 0.05, z), 0.03, 0.08, 0.09, Material.Mechanical);
        Cargo.Load(_kit.Car, _plan.Cargo, new(_plan.Width - (logs ? 0.22 : 0.12), length - (container ? 0.05 : 0.35), y + 0.012, middle - (container ? 0 : 0.06)), _kit.Root);
    }

    private void Tank(double deck)
    {
        int corners = _kit.Car.ByDetail(8, 12, 18);
        double ry = (_plan.Height - 0.16 - deck - 0.02) / 2, rx = Math.Min(_half - 0.02, ry * 1.32), y = deck + 0.02 + ry, length = _front - _back - 0.35, front = _front - 0.02, back = front - length, top = y + ry;
        _kit.AddSpace(new(Body, new(0, y - ry, (back + front) / 2), rx * 2, ry * 2, length) { Kind = "tank", Exact = true, Open = false, Fill = 0.76 });
        Vec3[] Ring(double z, double scale) => [.. Enumerable.Range(0, corners).Select(i =>
        {
            double a = (i + 0.5) / corners * Math.PI * 2;
            return new Vec3(Math.Cos(a) * rx * scale, y + Math.Sin(a) * ry * scale, z);
        })];
        void Shell(Material material, params (double Z, double Scale)[] rings) => _kit.Claim(Vintage.Loft(_kit.Car, [.. rings.Select(r => Ring(r.Z, r.Scale))], _ => material, 50), Body);

        Shell(Material.Paint, (front, 0.45), (front - 0.1, 0.84), (front - 0.26, 1), (back + 0.26, 1), (back + 0.1, 0.84), (back, 0.45));
        foreach (double z in new[] { front - 0.9, front - length * 0.5, back + 0.9 }) _kit.Box(Body, new(0, deck + 0.05, z), rx * 1.5, 0.3, 0.14, Material.Trim);
        if (!_near) return;
        foreach (double z in Spread(front - 0.4, back + 0.4, 5)) Shell(Material.Paint2, (z + 0.03, 1.006), (z + 0.025, 1.014), (z - 0.025, 1.014), (z - 0.03, 1.006));

        // a walkway with lids on top
        _kit.Box(Body, new(0, top + 0.01, front - length / 2), 0.62, 0.05, length - 1.3, Material.Mechanical);
        foreach (double z in Spread(front - 1.6, back + 1.6, 3)) _kit.Tube(Body, [new(0, top, z), new(0, top + 0.12, z), new(0, top + 0.14, z)], [0.27, 0.27, 0.2], Material.Rim, 12);
        if (_fine)
        {
            foreach (int side in Workshop.BothSides)
                _kit.Tube(Body, [new(side * 0.36, top, front - 0.95), new(side * 0.36, top + 0.3, front - 1.15), new(side * 0.36, top + 0.3, back + 1.1), new(side * 0.36, top, back + 0.9)], 0.018, Material.Rim, 5);
            TankFittings(deck, y, ry, back - 0.06);
        }
        foreach (int side in Workshop.BothSides) // a warning diamond
            _kit.Box(Body, new(side * (rx + 0.004), y, front - length * 0.5), 0.012, 0.34, 0.34, Material.LightIndicator, frame: new(new(side, 0, 0), new(0, 0.7071, 0.7071), new Vec3(0, -0.7071, 0.7071) * side));
    }

    /// <summary>A ladder, tubes for the hoses, and the box with the valves.</summary>
    private void TankFittings(double deck, double y, double ry, double z)
    {
        foreach (int side in Workshop.BothSides)
        {
            double x = side * 0.2 + 0.55;
            _kit.Tube(Body, [new(x, 0.72, z), new(x, y + ry * 0.7, z), new(x, y + ry + 0.02, z + 0.45)], 0.018, Material.Rim, 5);
        }
        foreach (double h in Spread(0.9, y + ry * 0.62, 7)) _kit.Box(Body, new(0.55, h, z), 0.4, 0.025, 0.03, Material.Rim);
        double axle = Axles[0] + _plan.WheelRadius;
        foreach (int side in Workshop.BothSides) _kit.Tube(Body, [new(side * (_half - 0.14), deck - 0.2, axle + 0.5), new(side * (_half - 0.14), deck - 0.2, LegsAt - 0.4)], 0.09, Material.Plastic, 9);
        _kit.Box(Body, new(_half - 0.3, deck - 0.36, axle + 0.9), 0.4, 0.36, 0.7, Material.Mechanical, 0.03);
    }

    // ---------------------------------------------------------------- tipper

    /// <summary>A long tub that tips over its tail.</summary>
    private void Tipper(double y)
    {
        const double wall = 0.05, tilt = 0.75;
        const Material paint = Material.Paint;
        double top = _plan.Height, high = top - y, hub = _back + 0.35, front = _front - 0.42, back = _back + 0.06, middle = (front + back) / 2;
        string tub = _kit.AddNode(new("Tub", Body, new(0, y, hub)) { Part = "tub", Joint = _standsAlone ? new(Vec3.Right, -tilt, 0) : null, Cycle = _standsAlone ? [0, -tilt, -tilt, 0] : null });
        _kit.Slab(tub, (-_half + 0.02, _half - 0.02), (y + 0.02, y + 0.09), (back, front), paint);
        foreach (int side in Workshop.BothSides)
        {
            _kit.Slab(tub, (side * (_half - wall), side * _half), (y + 0.02, top), (back, front), paint);
            _kit.Box(tub, new(side * (_half - 0.02), top, middle), 0.12, 0.09, front - back, paint);
            if (_near) foreach (double z in Spread(front - 0.25, back + 0.3, _fine ? 9 : 5)) _kit.Box(tub, new(side * (_half + 0.012), (y + top) / 2, z), 0.05, high - 0.1, 0.1, paint);
        }
        _kit.Slab(tub, (-_half, _half), (y + 0.02, top), (front - wall, front), paint);

        string gate = _kit.AddNode(new("Tailgate", tub, new(0, top - 0.05, back)) { Part = "tailgate", Joint = _standsAlone ? new(Vec3.Right, 0, tilt) : null, Cycle = _standsAlone ? [0, tilt, tilt, 0] : null });
        _kit.Slab(gate, (-_half + 0.01, _half - 0.01), (y + 0.04, top - 0.02), (back - 0.05, back - 0.005), paint);
        if (_fine) foreach (double x in new[] { -0.8, 0, 0.8 }) _kit.Box(gate, new(x, (y + top) / 2, back - 0.07), 0.09, high - 0.2, 0.05, paint);
        if (_standsAlone) _kit.Ram("Tub", Body, new(hub + 1.3, y - 0.42), tub, new(hub + 2.6, y - 0.02), new(hub, y), (-tilt, 0), 0, 0.1, Material.Mechanical);
        Cargo.Load(_kit.Car, _plan.Cargo, new(_plan.Width - 0.14, front - back - 0.12, y + 0.09, middle, high * 0.72), tub);
    }

    // ---------------------------------------------------------------- what carries vehicles

    private double LowDeck => 2 * _plan.WheelRadius + 0.1;

    /// <summary>How far a ramp folds down until its end lies on the road.</summary>
    private static Hinge RampHinge(double height) => new(Vec3.Right, -(Math.PI / 2 + Math.Asin(height / 1.95)));

    /// <summary>A gooseneck, a deck close to the ground, and ramps for whatever drives on.</summary>
    private void LowLoader()
    {
        double deck = LowDeck, couple = _plan.CoupleY, neck = _plan.Kingpin - 1.9, foot = neck - 0.75, end = _back + 0.25;
        Chassis(deck, neck - 1.05);
        foreach (int side in Workshop.BothSides)
            _kit.Beam(Body, [Station(_front - 0.05, couple + 0.22, couple, 0.09), Station(neck, couple + 0.24, couple, 0.09), new(new(foot, deck), new(foot + 0.12, deck - 0.34), 0.09), Station(end, deck, deck - 0.3, 0.09)], Material.Paint, side * 0.52);
        _kit.Slab(Body, (-_half + 0.12, _half - 0.12), (couple + 0.2, couple + 0.25), (neck + 0.1, _front), Material.Mechanical);
        _kit.Box(Body, new(0, couple + 0.5, _front - 0.4), 1.5, 0.5, 0.5, Material.Paint, 0.03);
        if (_fine) _kit.Tube(Body, [new(0.4, couple + 0.85, _front - 0.4), new(-0.4, couple + 0.85, _front - 0.4)], 0.11, Material.Mechanical, 9); // the winch

        _kit.Slab(Body, (-_half + 0.06, _half - 0.06), (deck - 0.01, deck + 0.05), (end, foot + 0.02), Material.Wood);
        foreach (int side in Workshop.BothSides)
        {
            _kit.Box(Body, new(side * (_half - 0.02), deck - 0.04, (end + foot) / 2), 0.1, 0.2, foot - end, Material.Paint);
            if (_fine) foreach (double z in Spread(foot - 0.4, end + 0.4, 8)) _kit.Box(Body, new(side * (_half + 0.035), deck - 0.05, z), 0.03, 0.08, 0.1, Material.Mechanical);
        }
        foreach (int side in Workshop.BothSides)
        {
            double x = side * (_half - 0.42);
            string ramp = _kit.AddNode(new($"Ramp_{Workshop.Letter(side)}", Body, new(x, deck, end)) { Part = "ramp", Hinge = RampHinge(deck - 0.01) });
            _kit.Box(ramp, new(x, deck + 0.97, end - 0.05), 0.7, 1.94, 0.09, Material.Paint);
            if (_fine) foreach (double h in Spread(0.2, 1.8, 9)) _kit.Box(ramp, new(x, deck + h, end - 0.002), 0.62, 0.05, 0.03, Material.Mechanical);
        }
        _kit.AddSpace(new(Body, new(0, deck + 0.05, (end + foot) / 2), _plan.Width - 0.12, 4 - deck, foot - end) { Kind = "deck" });
        if (_near) foreach (int side in Workshop.BothSides) _kit.Box(Body, new(side * (_half - 0.35), deck + 0.02, _back + 0.12), 0.5, 0.04, 0.3, Material.LightTail);
        Deck = new(Maths.Fixed(deck + 0.05, 3), Maths.Fixed(_plan.Width - 0.12, 3), Maths.Fixed(foot, 3), Maths.Fixed(end, 3));
    }

    /// <summary>Two decks for cars with posts between them, and ramps at the back.</summary>
    private void CarCarrier()
    {
        double deck = LowDeck, couple = _plan.CoupleY, neck = _plan.Kingpin - 1.75, foot = neck - 0.7, end = _back + 0.12, upper = Math.Max(deck + 1.72, couple + 1.75);
        Chassis(deck, neck - 1.0);
        foreach (int side in Workshop.BothSides)
        {
            double x = side * (_half - 0.06);
            _kit.Beam(Body, [Station(_front - 0.05, couple + 0.2, couple, 0.055), Station(neck, couple + 0.2, couple, 0.055), new(new(foot, deck), new(foot + 0.1, deck - 0.26), 0.055), Station(end, deck, deck - 0.22, 0.055)], Material.Paint, x);
            _kit.Box(Body, new(x, upper, (_front + end) / 2), 0.09, 0.2, _front - end, Material.Paint);
            foreach (double z in new[] { _front - 0.12, neck - 0.1, Maths.Lerp(neck, end, 0.38), Maths.Lerp(neck, end, 0.7), end + 0.12 })
            {
                double from = z > neck - 0.05 ? couple : z > foot ? couple - 0.1 : deck - 0.1;
                _kit.Box(Body, new(x, (from + upper) / 2, z), 0.09, upper - from, 0.13, Material.Paint);
            }
            if (_fine) _kit.Tube(Body, [new(x, upper + 0.08, _front - 0.1), new(x, upper + 0.42, _front - 0.1), new(x, upper + 0.42, end + 0.1), new(x, upper + 0.08, end + 0.1)], 0.016, Material.Rim, 5);
        }
        Tracks((_front - 0.1, upper + 0.06), (end + 0.05, upper + 0.06));
        Tracks((_front - 0.1, couple + 0.22), (neck, couple + 0.22), (foot, deck + 0.03), (end, deck + 0.03));
        foreach (double z in Spread(_front - 0.3, end + 0.3, 7)) _kit.Box(Body, new(0, upper, z), _plan.Width - 0.14, 0.07, 0.1, Material.Trim);
        foreach (double z in Spread(foot - 0.2, end + 0.2, 4)) _kit.Box(Body, new(0, deck - 0.06, z), _plan.Width - 0.14, 0.07, 0.1, Material.Trim);
        foreach (int side in Workshop.BothSides)
        {
            double x = side * 0.68;
            string ramp = _kit.AddNode(new($"Ramp_{Workshop.Letter(side)}", Body, new(x, deck + 0.03, end)) { Part = "ramp", Hinge = RampHinge(deck + 0.01) });
            _kit.Box(ramp, new(x, deck + 0.98, end - 0.05), 0.54, 1.9, 0.07, Material.Rim);
        }
        double width = _plan.Width - 0.2, room = upper - deck - 0.12;
        _kit.AddSpace(new(Body, new(0, deck + 0.05, (end + foot) / 2), width, room, foot - end) { Kind = "deck" });
        _kit.AddSpace(new(Body, new(0, upper + 0.08, (end + _front - 0.1) / 2), width, 1.7, _front - 0.1 - end) { Kind = "deck", Doors = [] });
        Deck = new(Maths.Fixed(deck + 0.05, 3), Maths.Fixed(_plan.Width - 0.24, 3), Maths.Fixed(foot, 3), Maths.Fixed(end, 3)) { Height = Maths.Fixed(room, 3), Upper = Maths.Fixed(upper + 0.08, 3) };
    }

    /// <summary>Two runways for the wheels of cars.</summary>
    private void Tracks(params (double Z, double Y)[] line)
    {
        foreach (int side in Workshop.BothSides) _kit.Beam(Body, [.. line.Select(p => Station(p.Z, p.Y + 0.02, p.Y - 0.06, 0.27))], Material.Rim, side * 0.68);
    }
}
