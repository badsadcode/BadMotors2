namespace BadMotors.Core;

/// <summary>
/// Important columns of the band, counted from the middle of the nose (0) round the side to the middle of the tail (Last).
/// </summary>
/// <param name="NoseCorner">The middle of the front corner.</param>
/// <param name="NoseEnd">Where the front corner ends and the side begins.</param>
/// <param name="FrontArch">The first column over the front wheel.</param>
/// <param name="Screen">The foot of the windscreen: the last column over the front wheel.</param>
/// <param name="FrontDoor">Front edge of the front door.</param>
/// <param name="MiddlePillar">Between the two doors.</param>
/// <param name="DoorEnd">Rear edge of the last door.</param>
/// <param name="RearArch">The first column over the rear wheel.</param>
/// <param name="RearPillar">Where the cabin ends.</param>
/// <param name="TailEnd">Where the side ends and the rear corner begins.</param>
/// <param name="TailCorner">The middle of the rear corner.</param>
public sealed record BandColumns(int NoseCorner, int NoseEnd, int FrontArch, int Screen, int FrontDoor, int MiddlePillar, int DoorEnd, int RearArch, int RearPillar, int TailEnd, int TailCorner, int Last);

/// <summary>Places along the car, as Z in metres. The nose is positive.</summary>
/// <param name="ScreenFoot">Foot of the windscreen.</param>
/// <param name="RearFoot">Foot of the rear pillar.</param>
/// <param name="RoofFront">Top of the windscreen.</param>
/// <param name="RoofRear">Top of the rear screen.</param>
public sealed record BodyPlaces(double Nose, double Tail, double FrontAxle, double RearAxle, double ScreenFoot, double RearFoot, double RoofFront, double RoofRear);

/// <summary>A point on the body with the direction that leads straight out of it.</summary>
public readonly record struct SurfacePoint(Vec3 Point, Vec3 Normal);

/// <summary>
/// The finished body skin.
///
/// Think of a car as three things that share edges:
///   band   the lower body: one strip from the middle of the nose, round the corner, along the side and round to the middle of the tail.
///          Its rows ARE the design lines, so a line that starts at a headlamp really does end at a tail lamp.
///   lids   hood and deck: patches filling the top of the band.
///   house  windscreen, side glass, rear screen and roof: patches standing on the shoulder of the band.
/// Neighbouring patches use the same edge points, so the skin is watertight whatever the sliders say.
/// Doors, glass and lamps are cut out of it afterwards (see the Car folder); they never have to be fitted to it.
///
/// The grids hold the left half only. The first index runs across a patch, or along the car for the band and the house.
/// </summary>
public sealed class BodySkin
{
    /// <summary>Rows of the band: 0 bottom, 1 top of the sill, 2 top of the bumper, 3 bottom of the lamps, 4 character line, 5 shoulder, 6 upper edge.</summary>
    public const int Rows = 7;
    /// <summary>Rows of the house: 0 shoulder, 1 bottom of the glass, 2 middle, 3 top of the glass, 4 edge of the roof.</summary>
    public const int HouseRows = 5;

    public required Mesh Mesh { get; init; }
    /// <summary>All faces of the skin. Strips made by cutting glass and lamps are added to it.</summary>
    public required List<Face> Faces { get; init; }
    /// <summary>Number of edges that only one face has. Only the bottom of the band may be open.</summary>
    public required int OpenEdges { get; init; }
    public required BandColumns Columns { get; init; }
    public required BodyPlaces Places { get; init; }

    public required Vec3[][] Band { get; init; }
    /// <summary>Side windows and pillars. Column 0 is column Screen of the band.</summary>
    public required Vec3[][] House { get; init; }
    public required Vec3[][] Hood { get; init; }
    public required Vec3[][] Deck { get; init; }
    public required Vec3[][] Roof { get; init; }

    /// <summary>Half the width of the floor between the wheel wells.</summary>
    public required double FloorHalfWidth { get; init; }
    public required double FloorY { get; init; }
    /// <summary>Where a column of the band meets the shoulder, as Z.</summary>
    public required Func<double, double> ShoulderZ { get; init; }
    /// <summary>Height of the roof in the middle, and half its width, at a place along the car.</summary>
    public required Func<double, double> RoofY { get; init; }
    public required Func<double, double> RoofX { get; init; }

    /// <summary>A point on the band between columns and rows. `side` is 1 for the left of the car, -1 for the right.</summary>
    public SurfacePoint BandAt(double column, double row, int side = 1)
    {
        int last = Columns.Last;
        int i = (int)Maths.Clamp(Math.Floor(column), 0, last - 1), j = (int)Maths.Clamp(Math.Floor(row), 0, Rows - 2);
        double u = column - i, v = row - j;
        Vec3[] a = Band[i], b = Band[i + 1];
        Vec3 low = Vec3.Mix(a[j], b[j], u), high = Vec3.Mix(a[j + 1], b[j + 1], u);
        var point = Vec3.Mix(low, high, v);
        var normal = Vec3.Cross(Vec3.Mix(b[j], b[j + 1], v) - Vec3.Mix(a[j], a[j + 1], v), high - low).Unit();
        if (Vec3.Dot(normal, Outward(point)) < 0) normal = -normal;
        if (column < 1e-6 || column > last - 1e-6) normal = (normal with { X = 0 }).Unit(); // in the middle it looks straight ahead
        return new(point.OnSide(side), normal.OnSide(side));
    }

    /// <summary>Roughly outwards at a point of the band. Good enough to tell the inside from the outside.</summary>
    public required Func<Vec3, Vec3> Outward { get; init; }

    /// <summary>The slope of a lid (hood or deck) at `across` columns from the middle and `along` from 0 to 1.</summary>
    public static (Vec3 Point, Frame Frame) OnLid(Vec3[][] lid, double across, double along)
    {
        int n = lid[0].Length - 1, j = Math.Min(n - 1, (int)Math.Floor(along * n)), i = Math.Min(lid.Length - 2, (int)Math.Floor(across));
        Vec3 front = Vec3.Mix(lid[i][j], lid[i + 1][j], across - i), back = Vec3.Mix(lid[i][j + 1], lid[i + 1][j + 1], across - i);
        var ahead = (front - back).Unit();
        if (ahead.Z < 0) ahead = -ahead;
        var z = (ahead with { X = 0 }).Unit();
        return (Vec3.Mix(front, back, along * n - j), new(Vec3.Right, new(0, z.Z, -z.Y), z));
    }
}
