namespace BadMotors.Core;

/// <summary>How finely a car is built.</summary>
/// <param name="Arch">Columns of the skin over each wheel.</param>
/// <param name="Corner">Columns round each corner of the body.</param>
/// <param name="Wheel">Segments of a wheel.</param>
/// <param name="Opens">True when doors and lids can open, and so there's something inside.</param>
/// <param name="Parts">2 all small parts, 1 the larger ones, 0 only the skin and the wheels.</param>
public sealed record DetailLevel(int Arch, int Corner, int Wheel, bool Opens, int Parts)
{
    private static readonly DetailLevel[] Levels = [new(10, 2, 18, true, 2), new(6, 2, 12, false, 1), new(4, 2, 8, false, 0)];

    public static DetailLevel For(CarDesign d, int lod) =>
        d.Fender is null ? Levels[lod] : Levels[lod] with { Arch = lod == 0 ? 4 : 2 }; // before the war fenders hid the openings, so those need few columns
}
