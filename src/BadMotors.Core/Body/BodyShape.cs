namespace BadMotors.Core;

/// <summary>
/// The formulas behind the body: how wide it is, how high each design line runs, and how far each line sits inside the outline.
/// Everything here is a pure function of the design; <see cref="BodyBuilder"/> puts columns and patches on it.
/// </summary>
internal sealed class BodyShape
{
    private const int Rows = BodySkin.Rows;

    /// <summary>One end of the car seen from above: a slightly bowed face, then a corner.</summary>
    /// <param name="Way">1 for the nose, -1 for the tail.</param>
    /// <param name="Bow">How far the middle stands out.</param>
    /// <param name="SideX">Half width where the corner ends.</param>
    /// <param name="SideZ">Place along the car where the corner ends.</param>
    /// <param name="FaceX">Half width where the corner begins.</param>
    public sealed record End(int Way, double Bow, double SideX, double SideZ, double FaceX);

    public readonly CarDesign D;
    /// <summary>A body of flat plates that meet in hard edges. Every curve has a straight twin for it.</summary>
    public readonly bool Folded;
    /// <summary>On round and folded cars the lean of nose and tail goes on round the corner.</summary>
    public readonly bool Leans;
    public readonly double HalfLength, FrontAxle, RearAxle;
    /// <summary>Radius of the wheel openings, and the width of the lip round them.</summary>
    public readonly double FrontArch, RearArch, Lip;
    public readonly End Nose, Tail;
    /// <summary>Foot of the windscreen and of the rear pillar.</summary>
    public readonly double ScreenFoot, RearFoot;
    /// <summary>How far the upper edge starts behind the nose corner, and ends before the tail corner.</summary>
    public readonly double NosePull, TailPull;
    private readonly double _narrowFrom, _narrowTo;
    private readonly Func<double, double>[] _lines = new Func<double, double>[Rows];

    public BodyShape(CarDesign d)
    {
        D = d;
        Folded = d.Facet;
        Leans = d.Round != 0 || Folded;
        HalfLength = d.Length / 2;
        FrontAxle = HalfLength - d.FrontOverhang;
        RearAxle = FrontAxle - d.Wheelbase;
        FrontArch = d.BodyArch ?? d.WheelRadius + d.ArchGap;
        RearArch = d.ArchR ?? FrontArch;
        Lip = d.ArchLip;
        _narrowFrom = FrontAxle - d.ScreenBase;
        _narrowTo = RearAxle + 0.1;
        Nose = MakeEnd(true);
        Tail = MakeEnd(false);

        // The rear pillar can never run past the start of the tail corner, and there is always room for people.
        double noseLean = d.NoseLean + d.NoseRound, tailLean = d.TailLean + d.TailRound;
        TailPull = Pull(tailLean);
        double behind = Math.Max(Math.Max(RearAxle - d.RearBase, Tail.SideZ + TailPull + (d.ShortDeck ? 0.03 : 0.12)), -HalfLength + d.TailLean + d.TailRound + d.TailBow + (d.ShortDeck ? 0.06 : 0.2));
        double limit = Leans || d.Snub ? Math.Min(Nose.SideZ - Math.Max(0.09, 0.7 * noseLean), HalfLength - d.NoseLean - d.NoseRound - d.ScreenBow - 0.12) : double.PositiveInfinity;
        double foot = d.IsPickup ? FrontAxle - d.ScreenBase
            : Math.Max(FrontAxle - (d.Fender is not null ? d.ScreenBase : Math.Min(d.ScreenBase, FrontArch + Lip + 0.37)), behind + 1.35);
        ScreenFoot = Math.Min(limit, foot);
        RearFoot = d.Cab is { } cab ? ScreenFoot - cab : behind;
        NosePull = Math.Min(Pull(noseLean), Math.Max(0, Nose.SideZ - ScreenFoot) * 0.4);
        DrawLines();
    }

    private double Pull(double lean) => Leans ? Math.Min(0.85 * lean, Folded ? 0.03 : 0.07) : 0;

    /// <summary>Which part of an end's lean is left where the corner meets the side.</summary>
    public double LeanLeft(bool front)
    {
        double all = front ? D.NoseLean + D.NoseRound : D.TailLean + D.TailRound;
        return Math.Abs(all) < 0.001 ? 0 : (front ? NosePull : TailPull) / all;
    }

    // ---------------------------------------------------------------- seen from above

    /// <summary>Half the width of the body at a place along the car.</summary>
    public double HalfWidth(double z)
    {
        double away = Math.Abs(z) / HalfLength, taper = z > 0 ? D.FrontTaper : D.RearTaper;
        double wide = D.Width / 2 * (1 - taper * (Folded ? Math.Max(0, away - 0.3) / 0.7 : Math.Pow(away, 2.4)));
        if (D.Fender is null) return wide;
        // Before the war the hood ran straight in from the cabin to a narrow radiator.
        if (z > _narrowFrom) return wide * Maths.Lerp(1, D.Prow, Math.Pow((z - _narrowFrom) / (HalfLength - _narrowFrom), 1.12));
        if (z < _narrowTo) return wide * Maths.Lerp(1, D.Stern, Math.Pow(Math.Min(1, (_narrowTo - z) / (_narrowTo + HalfLength)), 1.8));
        return wide;
    }

    private End MakeEnd(bool front)
    {
        int way = front ? 1 : -1;
        double overhang = front ? D.FrontOverhang : D.Length - D.Wheelbase - D.FrontOverhang;
        double bow = front ? D.NoseBow : D.TailBow, size = front ? D.NoseCorner : D.TailCorner;
        double depth = Maths.Clamp(size, 0.04, Math.Max(0.05, overhang - bow - (front ? FrontArch : RearArch) - Lip - 0.08));
        double sideZ = way * (HalfLength - bow - depth), sideX = HalfWidth(sideZ);
        double corner = size * (front && D.BodyArch is not null ? 0.55 : 1.15); // an old radiator shell is flat almost to its edges
        return new(way, bow, sideX, sideZ, sideX - Maths.Clamp(corner, 0.05, sideX * 0.5));
    }

    /// <summary>A point on the outline of an end: t runs from 0 to 1 along the face and from 1 to 2 round the corner.</summary>
    private (double X, double Z) OnOutline(End e, double t)
    {
        if (t <= 1) return (e.FaceX * t, e.Way * (HalfLength - e.Bow * (Folded ? t : t * t)));
        double q = t - 1, startZ = e.Way * (HalfLength - e.Bow);
        var (middleX, middleZ) = Folded ? ((e.FaceX + e.SideX) / 2, (startZ + e.SideZ) / 2) : (e.SideX, e.Way * (HalfLength - e.Bow * 1.25));
        double a = Math.Pow(1 - q, 2), b = 2 * q * (1 - q), c = q * q;
        return (e.FaceX * a + middleX * b + e.SideX * c, startZ * a + middleZ * b + e.SideZ * c);
    }

    /// <summary>The same point with the direction that leads straight out, both seen from above.</summary>
    public (double X, double Z, double OutX, double OutZ) Outline(End e, double t)
    {
        var (x, z) = OnOutline(e, t);
        if (t < 1e-6) return (x, z, 0, e.Way);
        var a = OnOutline(e, Math.Max(0, t - 0.02));
        var b = OnOutline(e, Math.Min(2, t + 0.02));
        double alongX = b.X - a.X, alongZ = b.Z - a.Z, length = Maths.Hypot(alongX, alongZ);
        return (x, z, Math.Abs(alongZ) / length, e.Way * Math.Abs(alongX) / length);
    }

    // ---------------------------------------------------------------- seen from the side

    private void DrawLines()
    {
        var d = D;
        Func<(double, double)[], Func<double, double>> draw = Folded ? Curves.Folded : Curves.Flowing;
        double low = d.Clearance, front = HalfLength - 0.12, back = -HalfLength + 0.12;
        double Up(double y, double t) => Maths.Lerp(low, y, t);
        // The crease of a folded car runs clear over the wheels, or it would have to climb round them.
        double crease = Folded ? Math.Max(d.CharY, d.WheelRadius + Math.Max(FrontArch, RearArch) + Lip + 0.02) : d.CharY;

        _lines[6] = draw([(HalfLength, d.NoseY), (Maths.Lerp(front, ScreenFoot, 0.45), Maths.Lerp(d.NoseY, d.CowlY, 0.45 + d.HoodArc)), (ScreenFoot, d.CowlY),
            (Maths.Lerp(ScreenFoot, RearFoot, 0.5), Maths.Lerp(d.CowlY, d.BeltRearY, 0.5) - d.BeltDip), (RearFoot, d.BeltRearY), (-HalfLength, d.TailY)]);
        (double, double)[] overWheel = Folded ? [(Math.Min(FrontAxle + FrontArch * 0.55, front - 0.1), crease)] : [];
        _lines[4] = draw([(front, d.LampTop), .. overWheel, (FrontAxle, crease), (RearAxle, crease + d.CharRise), (back, d.TailLampTop)]);
        _lines[3] = draw([(front, d.LampBottom), (FrontAxle, Up(d.CharY, 0.68)), (RearAxle, Up(d.CharY + d.CharRise, 0.68)), (back, d.TailLampBottom)]);
        _lines[2] = draw([(front, d.BumperTop), (FrontAxle, Up(d.CharY, 0.36)), (RearAxle, Up(d.CharY, 0.38)), (back, d.RearBumperTop)]);
        _lines[1] = draw([(front, Up(d.BumperTop, 0.42)), (FrontAxle, low + d.Sill), (RearAxle, low + d.Sill), (back, Up(d.RearBumperTop, 0.42))]);
    }

    /// <summary>Height of the upper edge of the band.</summary>
    public double UpperEdge(double z) => _lines[6](z);

    /// <summary>The height of all seven rows at a place along the car, kept in order and apart.</summary>
    public double[] RowHeights(double z)
    {
        var y = new double[Rows];
        y[0] = D.Clearance + D.EndLift * Maths.Smooth(HalfLength * 0.82, HalfLength, Math.Abs(z));
        y[6] = _lines[6](z);
        for (int r = 1; r <= 4; r++) y[r] = _lines[r](z);
        y[4] = Math.Min(y[4], y[6] - 0.035);
        y[5] = Math.Max(y[6] - D.ShoulderH, Maths.Lerp(y[4], y[6], 0.35));
        for (int r = 3; r > 0; r--) y[r] = Math.Min(y[r], y[r + 1] - 0.03);
        return y;
    }

    // ---------------------------------------------------------------- cross sections

    /// <summary>How far each row sits inside the outline along the sides.</summary>
    public double[] SideDepths(double[] y) => Folded
        ? [.. y.Select((v, r) => r < 4 ? D.SillTuck * (y[4] - v) / (y[4] - y[0]) : D.ShoulderIn * (v - y[4]) / (y[6] - y[4]))]
        : [D.SillTuck, D.SillTuck * 0.35, 0.004, D.Scallop, 0, D.ShoulderIn * 0.32, D.ShoulderIn];

    /// <summary>How far each row sits inside the outline at the nose or the tail.</summary>
    public double[] FaceDepths(bool front, double[] y)
    {
        double lean = front ? D.NoseLean : D.TailLean, round = front ? D.NoseRound : D.TailRound;
        return [.. y.Select((v, r) =>
        {
            if (Folded && r < 2) return (!front && D.ShortDeck ? 0.07 : 0.16) * (y[2] - v) / (y[2] - y[0]);
            if (r < 3) return r switch { 0 => 0.07, 1 => 0.012, _ => 0 };
            double t = (v - y[2]) / (y[6] - y[2]);
            return lean * t + round * Math.Pow(t, 3);
        })];
    }

    /// <summary>How far the metal swells out round the wheels.</summary>
    public double Flare(double z, double y)
    {
        double One(double axle, double amount, double arch) =>
            amount * (1 - Maths.Smooth(arch + Lip * 0.8, arch + Lip + 0.3, Maths.Hypot(z - axle, y - D.WheelRadius)));
        return Math.Max(0, Math.Max(One(FrontAxle, D.FlareFront, FrontArch), One(RearAxle, D.FlareRear, RearArch)));
    }

    /// <summary>The point on the left side of the car at a place and height.</summary>
    public Vec3 OnSide(double z, double y)
    {
        var rows = RowHeights(z);
        return new(HalfWidth(z) - Maths.AlongLine(rows, SideDepths(rows), y) + Flare(z, y), y, z);
    }

    // ---------------------------------------------------------------- wheel openings

    /// <summary>Radius of the opening at an angle, compared with a circle: the squarer the arch, the further its corners.</summary>
    private double Squareness(double angle)
    {
        if (Folded) return 1 / Enumerable.Range(0, 5).Max(q => Math.Cos(angle - q * Math.PI / 4));
        double p = D.ArchSquare;
        return Math.Pow(Math.Pow(Math.Abs(Math.Cos(angle)), p) + Math.Pow(Math.Abs(Math.Sin(angle)), p), -1 / p);
    }

    /// <summary>The angle at which a ring round the wheel reaches a height.</summary>
    public double AngleAt(double radius, double y) => Math.Asin(Maths.Clamp((y - D.WheelRadius) / radius, -0.95, 0.5));

    /// <summary>With a folded body there is a column on every corner of the opening.</summary>
    private static double[] FoldedAngles(int columns)
    {
        double[] degrees = columns switch { 10 => [0, 22.5, 37.5, 52.5, 67.5, 90], 6 => [0, 22.5, 67.5, 90], 4 => [0, 45, 90], _ => [.. Enumerable.Range(0, columns / 2 + 1).Select(i => i * 180.0 / columns)] };
        return [.. degrees.Select(a => a * Math.PI / 180)];
    }

    /// <summary>Column i of a ring round a wheel. Both rings of an arch share the angles of the inner one, so the strip between them is never skewed.</summary>
    public (double Z, double Y) OnArch(double axle, double radius, double endY, int i, int columns, double innerAngle)
    {
        double hub = D.WheelRadius, start = AngleAt(radius, endY);
        int low = Math.Min(i, columns - i);
        double even = Folded ? FoldedAngles(columns)[low] : Maths.Lerp(innerAngle, Math.PI / 2, 2.0 * low / columns);
        double angle = low == 0 ? start : Math.Max(even, start + 0.04 * low);
        if (i > columns / 2) angle = Math.PI - angle;
        if (angle < 0 || angle > Math.PI) return (axle + radius * Math.Sign(Math.Cos(angle)), hub + radius * Math.Sin(angle)); // straight down under the hub
        double k = Squareness(angle);
        return (axle + radius * k * Math.Cos(angle), hub + Math.Min(radius * k * Math.Sin(angle), radius));
    }

    /// <summary>Keeps a point clear of the opening: nothing above a wheel may lean in before it has passed the lip. `way` is the side of the wheel it's on.</summary>
    public double ClearOf(double axle, int way, double z, double y, double gap)
    {
        double radius = (axle == FrontAxle ? FrontArch : RearArch) + Lip, q = (y - D.WheelRadius) / radius;
        if (q >= 1) return z;
        double edge = axle + way * (radius * (q <= 0 ? 1 : Math.Pow(1 - Math.Pow(q, D.ArchSquare), 1 / D.ArchSquare)) + gap);
        return way > 0 ? Math.Max(z, edge) : Math.Min(z, edge);
    }

    // Lines stay upright until almost the top of the arch, then lean. Lower either of these and the skin folds above the wheels.
    private const double LeanFrom = 0.95, LeanPower = 2.5;

    /// <summary>How far a line has moved from its foot to its place at the shoulder, by height alone. All columns share this, so no two can cross.</summary>
    public double Lean(double y, double top, double from = 0)
    {
        double foot = D.WheelRadius + LeanFrom * (RearArch + Lip);
        double At(double v) => Math.Pow(Maths.Clamp((v - foot) / Math.Max(0.05, top - D.WheelRadius - LeanFrom * (RearArch + Lip)), 0, 1), Folded ? 4 : LeanPower);
        double start = At(from);
        return Maths.Clamp((At(y) - start) / Math.Max(0.02, 1 - start), 0, 1);
    }
}
