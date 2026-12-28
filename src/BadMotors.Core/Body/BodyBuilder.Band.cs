namespace BadMotors.Core;

/// <summary>The band: where its columns stand, and the seven points of each of them.</summary>
internal sealed partial class BodyBuilder
{
    /// <summary>
    /// A column of the band: on the nose or tail (`End` with `T` along its outline), over a wheel (`Axle` with its number `I`), or on the side (`Z` at the foot, `Top` at the shoulder).
    /// </summary>
    private readonly record struct Column(BodyShape.End? End = null, double T = 0, double? Axle = null, int I = 0, double Z = 0, double Top = 0);

    private readonly List<Column> _places = [];
    private BandColumns _columns = null!;
    private double[] _pinColumns = [], _pinZ = [];
    private Vec3[][] _band = [];

    private const double DoorGap = 0.06; // metal between a wheel opening and a door

    private void PlaceColumns()
    {
        int corner = _detail.Corner;
        double front = _shape.FrontAxle, rear = _shape.RearAxle, lip = _shape.Lip, screen = _shape.ScreenFoot;

        double[] Face(double lamp) => [0, lamp * 0.5, lamp, (lamp + 1) / 2, 1];
        foreach (double t in Face(_d.LampInner)) _places.Add(new(_shape.Nose, t));
        for (int i = 1; i <= corner; i++) _places.Add(new(_shape.Nose, 1 + (double)i / corner));
        int noseEnd = _places.Count - 1;

        int Arch(double axle)
        {
            for (int i = 0; i <= _detail.Arch; i++) _places.Add(new(Axle: axle, I: i));
            return _places.Count - _detail.Arch - 1;
        }
        int Side(double z, double? top = null)
        {
            _places.Add(new(Z: z, Top: top ?? z));
            return _places.Count - 1;
        }

        int frontArch = Arch(front), screenColumn = _places.Count - 1;
        double doorStart = Math.Min(front - _shape.FrontArch - lip - 0.07, screen + 0.1);
        double beforeRearWheel = rear + _shape.RearArch + lip + (_d.IsPickup ? 0 : 0.06);
        double doorEnd = _d.IsPickup ? _shape.RearFoot + 0.13 : beforeRearWheel;
        double pillar =
            _d.Doors == 0 ? Maths.Lerp(doorStart, doorEnd, 0.5)
            : _d.IsPickup ? _d.Doors == 4 ? Maths.Lerp(doorStart, doorEnd, 0.53) : doorEnd + 0.07
            : Maths.Clamp(_d.PillarB, doorEnd + 0.25, doorStart - (_d.Forward ? 0.24 : 0.72));

        int frontDoor = Side(doorStart, Math.Min(doorStart + 0.02, screen - 0.05));
        Side(Maths.Lerp(doorStart, pillar, 0.5));
        int middle = Side(pillar);
        double doorTop = Math.Max(doorEnd - _d.DoorLean, _shape.RearFoot + 0.09);
        Side(Maths.Lerp(pillar, doorEnd, 0.5), Maths.Lerp(pillar, doorTop, 0.5));
        int doorEndColumn = Side(doorEnd, doorTop);
        int? cabEnd = null;
        if (_d.IsPickup)
        {
            cabEnd = Side(_shape.RearFoot);
            Side(Maths.Lerp(_shape.RearFoot, rear + _shape.RearArch + lip, 0.6));
        }

        int rearArch = Arch(rear), archEnd = _places.Count - 1;
        int rearPillar = cabEnd ?? (_d.ShortDeck ? archEnd : rearArch + (_detail.Arch + 1) / 2);
        int tailEnd = _places.Count;
        for (int i = corner; i >= 1; i--) _places.Add(new(_shape.Tail, 1 + (double)i / corner));
        foreach (double t in Face(_d.TailLampInner).Reverse()) _places.Add(new(_shape.Tail, t));
        _columns = new(4 + corner / 2, noseEnd, frontArch, screenColumn, frontDoor, middle, doorEndColumn, rearArch, rearPillar, tailEnd, tailEnd + corner / 2, _places.Count - 1);
    }

    /// <summary>Fixes where the columns meet the shoulder: exactly at the pillars, evenly shared in between.</summary>
    private void PinShoulder()
    {
        var c = _columns;
        var pins = new List<(int Column, double Z)> { (c.NoseEnd, _shape.Nose.SideZ - _shape.NosePull), (c.Screen, _shape.ScreenFoot) };
        for (int i = c.FrontDoor; i <= c.DoorEnd; i++) pins.Add((i, _places[i].Top));
        pins.Add((c.RearPillar, Math.Min(_shape.RearFoot, _places[c.DoorEnd].Top - 0.03)));
        if (_d.IsPickup) pins.Add((c.RearPillar + 1, _places[c.RearPillar + 1].Z));
        pins.Add((c.TailEnd, _shape.Tail.SideZ + _shape.TailPull));
        var sorted = pins.OrderBy(p => p.Column).ToArray();
        _pinColumns = [.. sorted.Select(p => (double)p.Column)];
        _pinZ = [.. sorted.Select(p => p.Z)];
    }

    private double ShoulderZ(double column) => Maths.AlongLine(_pinColumns, _pinZ, column);

    private void MakeBand() => _band = [.. _places.Select((c, i) =>
        c.End is not null ? EndColumn(c) : c.Axle is not null ? ArchColumn(c, ShoulderZ(i)) : SideColumn(c, ShoulderZ(i)))];

    /// <summary>A column on the nose, the tail or one of the corners.</summary>
    private Vec3[] EndColumn(Column c)
    {
        var end = c.End!;
        bool front = end.Way > 0;
        var (x, z, outX, outZ) = _shape.Outline(end, c.T);
        var y = _shape.RowHeights(z);
        // Lower in the middle: the fenders stand up as brows in front, as fins at the back.
        double dip = Math.Min(front ? _d.NoseDip : _d.TailDip, Math.Max(0, y[5] - y[4] - 0.012)) * (1 - Maths.Smooth(0.6, 1.25, c.T));
        y[5] -= dip;
        y[6] -= dip;
        double sideways = outX * outX, round = Maths.Clamp(c.T - 1, 0, 1);
        double[] face = _shape.FaceDepths(front, y), side = _shape.SideDepths(y);
        if (_d.Fender is not null && !front) outZ = Math.Sign(outZ) * Math.Pow(Math.Abs(outZ), 0.45); // a tail that leans a lot takes its corners with it

        var points = new Vec3[Rows];
        for (int r = 0; r < Rows; r++)
        {
            double inSide = side[r] - _shape.Flare(z, y[r]);
            double inBoth = sideways * inSide + (1 - sideways) * face[r];
            if (_shape.Folded) // the corner leans in as far as the side behind it, or it stands out like a horn
                points[r] = new(Math.Max(x * 0.3, x - inSide * Math.Min(1, c.T)), y[r], z - end.Way * face[r] * Maths.Lerp(1, r < 2 ? 1 : _shape.LeanLeft(front), round));
            else if (_shape.Leans)
                points[r] = new(Math.Max(x * 0.3, x - outX * inBoth), y[r], z - end.Way * face[r] * Maths.Lerp(1, r < 2 ? 0 : _shape.LeanLeft(front), round));
            else
                points[r] = new(Math.Max(0, x - outX * inBoth), y[r], z - outZ * inBoth);
            if (c.T == 0) points[r] = points[r] with { X = 0 };
        }
        return points;
    }

    /// <summary>A column on the side, between the wheels. It starts upright and leans towards its place at the shoulder.</summary>
    private Vec3[] SideColumn(Column c, double topZ)
    {
        var foot = _shape.RowHeights(c.Z);
        double top = _shape.UpperEdge(topZ);
        var points = new Vec3[Rows];
        for (int r = 0; r < Rows - 1; r++)
        {
            double leaning = Maths.Lerp(c.Z, topZ, _shape.Lean(foot[r], top)), y = _shape.RowHeights(leaning)[r];
            double z = _shape.ClearOf(_shape.FrontAxle, -1, _shape.ClearOf(_shape.RearAxle, 1, leaning, y, DoorGap), y, DoorGap);
            points[r] = _shape.OnSide(z, _shape.RowHeights(z)[r]);
        }
        points[6] = _shape.OnSide(Maths.Lerp(c.Z, topZ, 1), top);
        return points;
    }

    /// <summary>A column over a wheel. Its two lowest points are the opening and the lip round it.</summary>
    private Vec3[] ArchColumn(Column c, double topZ)
    {
        double axle = c.Axle!.Value, radius = axle == _shape.FrontAxle ? _shape.FrontArch : _shape.RearArch, lip = _shape.Lip;
        int n = _detail.Arch;
        double inner = _shape.AngleAt(radius, _d.Clearance), top = _shape.UpperEdge(topZ), sill = Math.Max(_shape.RowHeights(axle)[1], _d.Clearance + 0.02);
        var opening = _shape.OnArch(axle, radius, _d.Clearance, c.I, n, inner);
        var edge = _shape.OnArch(axle, radius + lip, sill, c.I, n, inner);
        double foot = c.I == 0 || c.I == n ? axle + (c.I == 0 ? 1 : -1) * (radius + lip + 0.025) : edge.Z;

        var points = new Vec3[Rows];
        points[0] = _shape.OnSide(opening.Z, opening.Y);
        points[1] = _shape.OnSide(edge.Z, edge.Y);
        for (int r = 2; r < Rows - 1; r++)
        {
            // Height depends on the place, and the place on the height: three rounds are enough.
            double z = foot, y = 0;
            for (int round = 0; round < 3; round++)
            {
                var line = _shape.RowHeights(z);
                double crease = Math.Max(line[4], Math.Min(edge.Y + (_shape.Folded ? 0.012 : 0.05), line[6] - 0.05));
                y = r switch
                {
                    5 => Math.Max(line[5], Maths.Lerp(crease, line[6], 0.4)),
                    4 => crease,
                    _ => edge.Y + (crease - edge.Y) * Maths.Clamp((line[r] - line[1]) / (line[4] - line[1]), 0, 1),
                };
                z = Maths.Lerp(foot, topZ, _shape.Lean(y, top, edge.Y));
                z = _shape.ClearOf(axle, c.I < n / 2 ? 1 : -1, z, y, 0.025 * Math.Abs(1 - 2.0 * c.I / n));
            }
            points[r] = _shape.OnSide(z, y);
        }
        points[6] = _shape.OnSide(topZ, top);
        return points;
    }

    /// <summary>Keeps the corners from folding over the sides behind them, or from standing out like horns.</summary>
    private void TuckCorners()
    {
        int corner = _detail.Corner;
        (int End, int Step)[] corners = [(_columns.NoseEnd, 1), (_columns.TailEnd, -1)];
        if (_shape.Leans)
            foreach (var (end, step) in corners)
                for (int r = _shape.Folded ? 0 : 1; r < 6; r++)
                {
                    double more = step * (_band[end + step][r].Z - _band[end][r].Z) + 0.02;
                    if (more <= 0) continue;
                    for (int i = 0; i < corner; i++) _band[end - step * i][r] += new Vec3(0, 0, step * more * (1 - (double)i / corner));
                }
        if (_d.Fender is not null) return;
        foreach (var (end, step) in corners)
            foreach (int r in new[] { 5, 6 })
                for (int i = 0; i <= corner; i++)
                {
                    var p = _band[end - step * i][r];
                    _band[end - step * i][r] = p with { X = Math.Min(p.X, _band[end + step][r].X) };
                }
    }
}
