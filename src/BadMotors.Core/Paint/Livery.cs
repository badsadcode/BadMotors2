using static System.FormattableString;

namespace BadMotors.Core;

/// <summary>Decides what's painted on a car: company names, stripes, race numbers, and what the job or the railway wants. Liveries of aircraft and boats come with those.</summary>
internal sealed class Livery
{
    private const string Black = "#17181a", Cream = "#eceae2", Ivory = "#efede4";
    /// <summary>Flank stripes of each era, from the top down.</summary>
    private static readonly Dictionary<string, string[]> Stripes = new()
    {
        ["20s"] = ["#e2d6b4", "#7a2a1c"], ["30s"] = ["#e2d6b4", "#24476e"], ["40s"] = ["#e2d6b4", "#7a2a1c"], ["50s"] = ["#efe6cf", "#2f8f8c"], ["60s"] = ["#e9e3d2", "#b3321f"],
        ["70s"] = ["#e9d9a8", "#d98a1f", "#8c3a1c"], ["80s"] = ["#1d1f22", "#c4252a", "#d98a1f"], ["90s"] = ["#2fa3a0", "#d8406a", "#e4c23a"], ["2000s"] = ["#c9ccce", "#1d1f22"], ["modern"] = ["#1d1f22", "#d5d8d9"],
    };

    private readonly Car _car;
    private readonly CarDesign _design;
    private readonly FreeMetal _metal;
    private readonly Rng _random;
    private readonly List<Marking> _markings = [];
    private readonly string _text, _number, _ink;
    private readonly bool _isCar;
    /// <summary>Limits of the driver's door, or null if there isn't one.</summary>
    private readonly (Vec3 Min, Vec3 Max)? _door;
    /// <summary>Where a car carries its signs: on the front door. Vans have them across the side, box trucks on the box.</summary>
    private readonly Wish _usualPlace;
    /// <summary>Height of the line that stripes follow, and how much it rises over the length of the car.</summary>
    private readonly double _belt, _rise;
    /// <summary>False for a vehicle without enough free metal at its sides for a stripe.</summary>
    private readonly bool _hasBelt = true;
    /// <summary>The middle of a sign on the roof.</summary>
    private readonly double _roof;

    private Livery(Car car, FreeMetal metal)
    {
        (_car, _design, _metal) = (car, car.Design, metal);
        var d = _design;
        _random = new((car.Recipe.Seed ?? 0) + 401);
        (_text, _number, _ink) = (Lettering.Legible(car.Recipe.Text), Lettering.Legible(car.Recipe.Number, 6), car.Recipe.Ink ?? "auto");
        _isCar = car.Data is null;
        _door = _isCar ? LimitsOf("Door_FL") : null;
        if (_isCar) (_belt, _rise) = (Math.Min(d.CharY, d.CowlY - 0.1), d.CharRise);
        else if (metal.Find(Chart.Side, 6, 1.2, new()) is { } flank) _belt = flank.B + flank.Height * 0.1;
        else _hasBelt = false;
        _roof = LimitsOf("Windshield")?.Min.Z ?? 0;
        _usualPlace = d.IsTruck && LimitsOf("Box") is { } box
            ? new() { Range = (box.Min.Z, box.Max.Z), Bias = (box.Min.Z + box.Max.Z) / 2 / d.Length, Middle = (box.Min.Y + box.Max.Y) / 2 + 0.1 }
            : _door is { } door && !d.PanelVan && !d.IsTruck ? new() { OnOnePart = true, Range = (door.Min.Z, door.Max.Z), Bias = (door.Min.Z + door.Max.Z) / 2 / d.Length }
            : new();
    }

    /// <summary>What "From the job" means for this car.</summary>
    public static string SchemeOf(Car car)
    {
        if (car.Design.Livery != "auto") return car.Design.Livery;
        bool hasText = Lettering.Legible(car.Recipe.Text) != "", hasNumber = Lettering.Legible(car.Recipe.Number, 6) != "";
        if (car.Data is { } vehicle) return vehicle.On == "water" ? "boat" : hasText || car.Design.Sign is not null ? "company" : vehicle.On == "rail" ? "railway" : vehicle.On == "air" ? "registration" : hasNumber ? "number" : "plain";
        return car.Design.Purpose switch
        {
            "taxi" => "checks", "police" => "police", "rescue" => "rescue", "rally" => "racing", "military" => "army",
            _ => hasText ? "company" : hasNumber ? "number" : "plain",
        };
    }

    public static List<Marking> Of(Car car, FreeMetal metal)
    {
        var livery = new Livery(car, metal);
        switch (SchemeOf(car))
        {
            case "company": livery.Company(); break;
            case "stripes": livery.FlankStripes(); break;
            case "checks": livery.Taxi(); break;
            case "blocks": livery.HighVisibility(); break;
            case "police": livery.Police(); break;
            case "rescue": livery.Rescue(); break;
            case "racing": livery.Racing(); break;
            case "army": livery.Army(); break;
            case "number": livery.FleetNumber(); break;
            case "railway": livery.Railway(); break;
            case "registration": livery.Registration(); break;
            case "boat": livery.Boat(); break;
        }
        return livery._markings;
    }

    // ---------------------------------------------------------------- schemes

    private void Company()
    {
        string name = _text != "" ? _text : _design.Sign ?? "TRANSPORT";
        (double, double)? range = _design.Shape == "school" ? (-0.42 * _design.Length, 0.1 * _design.Length) : null; // clear of the STOP sign
        if (Place(name, !_isCar || _design.IsTruck || _design.PanelVan ? 0.62 : 0.24, range: range) is not { } p) return;
        double width = new Lettering(name).Width * p.Height / Room;
        _markings.Add(Marking.Rectangle(Chart.Side, p.A - width / 2, p.A + width / 2, p.B - p.Height * 0.62, p.B - p.Height * 0.54, _ink));
        if (_number != "" && Free(Chart.Rear, _number, 0.4, 0.3) is { } q) Sign(Chart.Rear, _number, q.A, q.B, q.Height * 0.75);
    }

    private void FlankStripes()
    {
        if (!_hasBelt) return;
        double height = _isCar ? 0.045 : 0.09;
        string[] colours = _car.Recipe.Ink is { } own ? [own] : Stripes[_design.Era];
        for (int i = 0; i < colours.Length; i++) _markings.Add(Line(_belt - (i + 1) * height * 1.25, _belt - i * height * 1.25 - height * 0.25, colours[i]));
        if (_text != "") Place(_text, 0.2);
    }

    private void Taxi()
    {
        const double size = 0.075;
        double y = _isCar ? _belt - 0.06 : _belt;
        if (_hasBelt)
        {
            _markings.Add(Line(y - size, y + size, Cream));
            _markings.Add(Checks(y, size, size, 1.5, 1.5, Black));
        }
        string name = _text != "" || !_isCar ? _text : "TAXI";
        if (name != "") Place(name, _isCar ? 0.2 : 0.4, _hasBelt ? (_belt - 0.22, _belt + 0.1) : null);
        if (_number != "") Sign(Chart.Top, _number, 0, 0, 0.5);
    }

    private void HighVisibility()
    {
        if (!_hasBelt) return;
        double height = _isCar ? 0.15 : 0.3;
        _markings.Add(Line(_belt - height * 2, _belt, "#e8e337"));
        _markings.Add(Checks(_belt - height, height, height * 1.7, 1.6, 1.6, _car.Recipe.Ink ?? "#1c4fa0"));
    }

    private void Police()
    {
        var d = _design;
        bool blackAndWhite = d.Kind == "fullsize" && CarEra.IsBefore1980(d.Era);
        if (!blackAndWhite && d.Era is "90s" or "2000s" or "modern") _markings.Add(Line(_belt - 0.27, _belt - 0.21, _car.Recipe.Ink ?? "#2c5fb0"));
        if (_door is { } door)
        {
            string text = _text != "" ? _text : "POLICE";
            double height = Math.Min(0.17, (door.Max.Z - door.Min.Z) * 0.8 / new Lettering(text).Width);
            Sign(Chart.Side, text, (door.Min.Z + door.Max.Z) / 2 - 0.02, Math.Min(_belt - 0.02, d.CowlY - 0.24), height);
        }
        Sign(Chart.Top, NumberOr(2), _roof - 0.3, 0, 0.42);
    }

    private void Rescue()
    {
        Place(_text != "" ? _text : "RESCUE", _design.PanelVan || _design.IsTruck ? 0.36 : 0.2);
        Sign(Chart.Top, NumberOr(2), _roof - 0.35, 0, 0.42);
    }

    /// <summary>White discs with a number on both sides and on the roof.</summary>
    private void Racing()
    {
        string number = NumberOr(2);
        double width = new Lettering(number).Width;
        Spot? spot = null;
        if (_door is { } door)
        {
            double half = Math.Min(0.24, (door.Max.Z - door.Min.Z) * 0.36);
            spot = new((door.Min.Z + door.Max.Z) / 2 + 0.03, _design.CowlY - 0.05 - half, 0, half / 0.48);
        }
        else spot = _metal.Find(Chart.Side, 1.05, 0.9, new());
        if (spot is { } q)
        {
            double radius = q.Height * 0.48;
            _markings.Add(Marking.Disc(Chart.Side, q.A, q.B, radius, Black));
            _markings.Add(Marking.Disc(Chart.Side, q.A, q.B, radius * 0.93, Ivory));
            _markings.Add(Marking.Sign(Chart.Side, number, q.A, q.B, Math.Min(radius * 1.05, radius * 1.5 / width), Black));
        }
        if (_isCar)
        {
            _markings.Add(Marking.Disc(Chart.Top, _roof - 0.35, 0, 0.36, Ivory));
            _markings.Add(Marking.Sign(Chart.Top, number, _roof - 0.35, 0, Math.Min(0.4, 0.5 / width), Black));
        }
        if (_text != "") Place(_text, 0.13, spot is { } r ? (r.B - r.Height / 2, r.B + r.Height / 2) : null);
    }

    private void Army()
    {
        if (_door is { } door) Sign(Chart.Side, NumberOr(5), (door.Min.Z + door.Max.Z) / 2, Math.Min(_design.CowlY - 0.2, _design.CharY + 0.02), 0.1);
    }

    private void FleetNumber()
    {
        string number = NumberOr(3);
        Place(number, 0.42);
        OnBothEnds(number, 0.5, 0.3);
    }

    /// <summary>Numbers of trams and engines, and the papers that a wagon carries on its side.</summary>
    private void Railway()
    {
        switch (_design.Shape)
        {
            case "tram" or "oldtram" or "railbus":
                string fleet = NumberOr(3);
                Place(fleet, 0.26);
                OnBothEnds(fleet, 0.4, 0.3);
                break;
            case "electric" or "diesel" or "steam" or "coach":
                bool coach = _design.Shape == "coach";
                string number = _number != "" ? _number : $"{_design.Shape switch { "electric" => 'E', "diesel" => 'D', "steam" => 'T', _ => 'B' }} {NumberOr(3)}";
                Place(number, coach ? 0.22 : 0.34);
                if (!coach) OnBothEnds(number, 0.4, 0.22);
                break;
            case "handcar" or "minecart":
                if (_number != "") Place(_number, 0.3);
                break;
            default: WagonPapers(); break;
        }
    }

    /// <summary>Three lines that start at the same edge: number, load and length.</summary>
    private void WagonPapers()
    {
        if (_metal.Find(Chart.Side, 2.6, 0.62, new() { Bias = 0.3 }) is not { } q) return;
        string number = _number != "" ? _number : $"{NumberOr(2)} {NumberOr(4)}-{NumberOr(1)}";
        double line = q.Height / 4, height = line * 0.8, step = line * 1.25;
        string[] rows = [number, Invariant($"{Maths.Fixed(_design.Length * 1.15, 1):F1} T"), Invariant($"{Maths.Fixed(_design.Length, 1):F1} M")];
        foreach (var (i, text) in rows.Index())
        {
            double off = q.Width * 0.46 - new Lettering(text).Width * height / 2, y = q.B + (1 - i) * step;
            var sign = Marking.Sign(Chart.Side, text, 0, 0, height, _ink);
            _markings.Add(sign with { Box = (q.A - q.Width / 2, q.A + q.Width / 2, y - line, y + line), At = (a, b, side) => sign.At(a - q.A - side * off, b - y, side) });
        }
    }

    /// <summary>An aircraft's name in the middle, and its letters behind the cabin. They follow the body, even when the tail rests on the ground.</summary>
    private void Registration()
    {
        double length = _design.Length, tilt = _design.Tilt;
        int first = _markings.Count;
        if (_design.Sign is { } name) Place(name, 0.42, range: (-0.3 * length, 0.3 * length));
        if (_number != "" || _design.Numbered)
        {
            string number = _number != "" ? _number : _design.Matte ? NumberOr(3) : $"BIW-{NumberOr(3)}"; // nobody's real letters: Bad Ideas Works
            Place(number, 0.045 * length, range: _design.Shape == "shuttle" ? (-0.17 * length, 0.02 * length) : (-0.62 * length, -0.12 * length)); // a shuttle has its engines there
        }
        if (tilt == 0) return;
        double c = Math.Cos(tilt), s = Math.Sin(tilt);
        for (int i = first; i < _markings.Count; i++)
        {
            var level = _markings[i];
            var (a0, a1, b0, b1) = level.Box;
            double a = (a0 + a1) / 2, b = (b0 + b1) / 2, more = (a1 - a0) / 2 * s;
            _markings[i] = level with { Box = (a0, a1, b0 - more, b1 + more), At = (x, y, side) => level.At(a + (x - a) * c + (y - b) * s, b - (x - a) * s + (y - b) * c, side) };
        }
    }

    /// <summary>A boat's number on both bows, and its name on the stern, or beside it where the stern is round.</summary>
    private void Boat()
    {
        var (length, height) = (_design.Length, _design.Height);
        const double step = 0.35, anywhere = 99;
        string number = _number != "" ? _number : _design.Numbered ? $"BIW-{NumberOr(2)}" : "", name = _text != "" ? _text : _design.Sign ?? "";
        if (number != "") Put(number, Maths.Clamp(0.036 * length, 0.2, 0.7), new() { Range = (0.08 * length, 0.47 * length), Clear = (height * 0.3, anywhere), Step = step, Bias = 0.3, Middle = height * 0.16 });
        if (name == "") return;
        if (_design.Tower) Put(name, 0.6, new() { Range = (-0.045 * length, 0.125 * length), Clear = (0, height * 0.24), Step = step, Bias = 0.04, Middle = height * 0.38 });
        else if (_design.Banner) Put(name, 0.021 * length, new() { Range = (-0.3 * length, 0.24 * length), Clear = (-anywhere, 0.02 * height), Step = step, Bias = -0.02, Middle = height * 0.09 });
        else if (_design.Broadside) Put(name, 0.026 * length, new() { Range = (-0.18 * length, 0.18 * length), Clear = (0, height * 0.2), Middle = height * 0.34 }, _design.Paint);
        else if (_metal.Find(Chart.Rear, new Lettering(name).Width + 0.5, 0.026 * length, new() { Middle = height * 0.1 }) is { } q) Sign(Chart.Rear, name, q.A, q.B, q.Height * 0.75);
        else Put(name, 0.026 * length, new() { Range = (-0.47 * length, -0.12 * length), Clear = (height * 0.3, anywhere), Step = step, Bias = -0.32, Middle = height * 0.08 });
    }

    private void OnBothEnds(string text, double margin, double highest)
    {
        foreach (var end in new[] { Chart.Front, Chart.Rear })
            if (Free(end, text, margin, highest) is { } q) Sign(end, text, q.A, q.B, q.Height * 0.72);
    }

    // ---------------------------------------------------------------- tools

    /// <summary>Air round a sign: the metal has to be this many times as high as the letters.</summary>
    private const double Room = 1.28;

    private void Sign(Chart chart, string text, double a, double b, double height) => _markings.Add(Marking.Sign(chart, text, a, b, height, _ink));

    private Spot? Free(Chart chart, string text, double margin, double highest) => _metal.Find(chart, new Lettering(text).Width + margin, highest, new());

    /// <summary>Puts a sign on the usual place, or on the largest free metal if it doesn't fit there. Returns where it went.</summary>
    private Spot? Place(string text, double highest, (double, double)? keepClear = null, (double, double)? range = null)
    {
        Wish Limited(Wish wish) => wish with { Clear = keepClear, Range = range ?? wish.Range };
        var q = Look(text, highest, Limited(_usualPlace));
        if (q is null || q.Height < 0.1) q = Look(text, highest, Limited(new())) ?? q;
        if (q is not null) Sign(Chart.Side, text, q.A, q.B, q.Height / Room);
        return q;
    }

    private Spot? Look(string text, double highest, Wish wish) => new Lettering(text).Width is not 0 and var width ? _metal.Find(Chart.Side, width + 0.35, highest * Room, wish) : null;

    /// <summary>Puts a sign on the side, just where the wish says.</summary>
    private void Put(string text, double highest, Wish wish, string? ink = null)
    {
        if (Look(text, highest, wish) is { } q) _markings.Add(Marking.Sign(Chart.Side, text, q.A, q.B, q.Height / Room, ink ?? _ink));
    }

    /// <summary>The number from the recipe, or one that the seed makes up.</summary>
    private string NumberOr(int digits)
    {
        if (_number != "") return _number;
        double least = Math.Pow(10, digits - 1);
        return ((long)Math.Floor(least + _random.Next() * 9 * least)).ToString();
    }

    /// <summary>How far a place is above the belt line's zero, once the rise of the line is taken out.</summary>
    private double Level(double a, double b) => b - _rise * (a / _design.Length);

    /// <summary>A band along the whole flank, that rises with the car's own lines.</summary>
    private Marking Line(double low, double high, string ink) =>
        new(Chart.Side, (-_design.Length, _design.Length, low - 0.15, high + 0.15), ink, (a, b, _) => Math.Max(low - Level(a, b), Level(a, b) - high));

    /// <summary>Two rows of fields that take turns, `y` being the line between them.</summary>
    private Marking Checks(double y, double height, double width, double below, double above, string ink) =>
        new(Chart.Side, (-_design.Length, _design.Length, y - height * below, y + height * above), ink, (a, b, _) =>
        {
            double off = Level(a, b) - y, u = a / width, column = Math.Floor(u);
            bool other = (((int)column + (off > 0 ? 1 : 0)) & 1) != 0;
            double edge = Math.Min(u - column, 1 - u + column) * width, inside = Math.Min(edge, Math.Abs(off));
            return Math.Max(Math.Abs(off) - height, other ? -inside : inside);
        });

    /// <summary>The limits of a part, with the wheels on the ground of a car that isn't lifted.</summary>
    private (Vec3 Min, Vec3 Max)? LimitsOf(string name)
    {
        if (_car.Parts.FirstOrDefault(p => p.Node.Name == name) is not { } part) return null;
        double[] low = [double.PositiveInfinity, double.PositiveInfinity, double.PositiveInfinity], high = [double.NegativeInfinity, double.NegativeInfinity, double.NegativeInfinity];
        var origin = part.Node.Pivot - Vec3.Up * _design.Lift;
        foreach (var primitive in part.Primitives)
            for (int i = 0; i < primitive.Positions.Length; i++)
            {
                int axis = i % 3;
                double value = primitive.Positions[i] + origin[axis];
                (low[axis], high[axis]) = (Math.Min(low[axis], value), Math.Max(high[axis], value));
            }
        return (new(low[0], low[1], low[2]), new(high[0], high[1], high[2]));
    }
}
