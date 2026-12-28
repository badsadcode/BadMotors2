using System.IO.Compression;

namespace BadMotors.Core.Tests;

/// <summary>
/// The old version is the answer key. Its cars are kept in the folder Old, so these tests run without it. After a change to CaseList.Few, make them again:
/// badmotors cases few --out few.json, then node tools/dump-old.mjs cars --cases few.json --out tests/BadMotors.Core.Tests/Old --gzip
/// </summary>
public class OldVersionTests
{
    public static TheoryData<string> Names => [.. CaseList.Few().Select(c => c.Name)];

    [Theory, MemberData(nameof(Names))]
    public void Car_is_the_same_as_in_the_old_version(string name)
    {
        var car = CarBuilder.Build(CaseList.Few().First(c => c.Name == name).Recipe);
        Assert.Equal([], GlbCheck.Compare(Old(name), new(GlbWriter.Write(car, name))).Problems);
        Assert.Equal(0, car.OpenEdges);
    }

    // A check that never fails proves nothing, so here are cars that really differ.

    [Fact]
    public void Check_notices_one_millimetre() => AssertDifferent(r => r.With("length", 4.501), "positions");

    [Fact]
    public void Check_notices_another_paint() => AssertDifferent(r => r with { Paint = "#8f1d20" }, "material Paint");

    [Fact]
    public void Check_notices_a_little_more_dirt()
    {
        var car = CarBuilder.Build(CaseList.Few().First(c => c.Name == "rally").Recipe.With("dirt", 71.0));
        Assert.Contains(GlbCheck.Compare(Old("rally"), new(GlbWriter.Write(car, "rally"))).Problems, p => p.Contains("Paint colour") && p.Contains("texels differ"));
    }

    [Fact]
    public void Check_notices_a_missing_part() => AssertDifferent(r => r.With("mirror", "none"), "Mirror_L");

    [Fact]
    public void Check_notices_another_hinge() => AssertDifferent(r => r.With("clearance", 0.21), "pivot");

    [Fact]
    public void Check_notices_one_moved_point()
    {
        byte[] file = GlbWriter.Write(CarBuilder.Build(Plain), "80s_plain");
        int data = 28 + BitConverter.ToInt32(file, 12); // the first number of the first mesh
        BitConverter.GetBytes(BitConverter.ToSingle(file, data) + 0.0001f).CopyTo(file, data);
        Assert.Contains(GlbCheck.Compare(Old("80s_plain"), new(file)).Problems, p => p.Contains("1 of"));
    }

    private static CarRecipe Plain => CaseList.Few().First(c => c.Name == "80s_plain").Recipe;

    private static void AssertDifferent(Func<CarRecipe, CarRecipe> change, string expected)
    {
        var car = CarBuilder.Build(change(Plain));
        Assert.Contains(GlbCheck.Compare(Old("80s_plain"), new(GlbWriter.Write(car, "80s_plain"))).Problems, p => p.Contains(expected));
    }

    private static GlbFile Old(string name)
    {
        using var zip = new GZipStream(File.OpenRead(Path.Combine(AppContext.BaseDirectory, "Old", name + ".glb.gz")), CompressionMode.Decompress);
        using var file = new MemoryStream();
        zip.CopyTo(file);
        return new(file.ToArray());
    }
}
