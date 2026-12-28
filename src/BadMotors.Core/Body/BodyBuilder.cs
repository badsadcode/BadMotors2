namespace BadMotors.Core;

/// <summary>Builds the body skin of a car. The steps are in order: columns, band, house, lids and roof, rounding, faces, underbody.</summary>
internal sealed partial class BodyBuilder
{
    private const int Rows = BodySkin.Rows, HouseRows = BodySkin.HouseRows;

    private readonly CarDesign _d;
    private readonly BodyShape _shape;
    private readonly DetailLevel _detail;
    private readonly Mesh _mesh = new();

    private BodyBuilder(CarDesign design, DetailLevel detail) => (_d, _shape, _detail) = (design, new BodyShape(design), detail);

    public static BodySkin Build(CarDesign design, DetailLevel detail) => new BodyBuilder(design, detail).Build();

    private BodySkin Build()
    {
        PlaceColumns();
        PinShoulder();
        MakeBand();
        TuckCorners();
        MakeHouse();
        MakeLids();
        RoundOff();
        if (_shape.Leans) Untangle();
        var faces = MakeFaces();
        int open = _mesh.Rim(faces).Count;
        var (floorHalfWidth, floorY) = MakeUnderbody();
        return new()
        {
            Mesh = _mesh, Faces = faces, OpenEdges = open, Columns = _columns,
            Places = new(_shape.HalfLength, -_shape.HalfLength, _shape.FrontAxle, _shape.RearAxle, _shape.ScreenFoot, _shape.RearFoot, _roofFront, _roofRear),
            Band = _band, House = _house, Hood = _hood, Deck = _deck, Roof = _roof,
            FloorHalfWidth = floorHalfWidth, FloorY = floorY, ShoulderZ = ShoulderZ, RoofY = RoofY, RoofX = RoofX, Outward = Outward,
        };
    }

    /// <summary>Roughly outwards: ahead on the nose, backwards on the tail, and sideways everywhere.</summary>
    private Vec3 Outward(Vec3 p) => new(p.X, 0, p.Z > _shape.Nose.SideZ ? 1 : p.Z < _shape.Tail.SideZ ? -1 : 0);
}
