namespace BadMotors.Core.Tests;

/// <summary>People, cargo, controls and machinery.</summary>
public class UseTests
{
    private static readonly Car FireEngine = CarBuilder.Build(new CarRecipe { Type = "fireengine", Era = "80s", Seed = 0 });

    [Fact]
    public void Flat_tyres_lower_the_people_too()
    {
        static double Operator(Car car) => car.Places.First(p => p.Role == "operator").Position.Y;
        static double Turntable(Car car) => car.Parts.First(p => p.Node.Name == "Turntable").Node.Pivot.Y;
        var wreck = CarBuilder.Build(FireEngine.Recipe.With("condition", 0.0));
        Assert.True(Turntable(wreck) < Turntable(FireEngine) - 0.02);
        Assert.True(Operator(wreck) < Operator(FireEngine) - 0.02);
    }

    private static readonly string[] NobodyDrives =
    [
        "boxsemi", "curtainsemi", "flatsemi", "tanksemi", "dumpsemi", "lowsemi", "carsemi", "cartrailer", "caravan", "boattrailer", "carhauler", "farmtrailer", "haywagon",
        "coach", "boxcar", "gondola", "hopper", "tankcar", "flatcar", "minecart", "wheelbarrow", "handcart", "trolley", "barge", "strider", "drone",
    ];

    [Fact]
    public void Everybody_has_a_name_of_their_own_and_only_real_doors()
    {
        foreach (var type in CarType.All)
        {
            var car = CarBuilder.Build(new CarRecipe { Type = type.Id, Era = type.Home ?? "80s" });
            var parts = car.Parts.Select(p => p.Node.Name).ToHashSet();
            Assert.True(car.Places.Any(p => p.Role == "driver") != NobodyDrives.Contains(type.Id), type.Id);
            Assert.Equal(car.Places.Count, car.Places.Select(p => p.Name).Distinct().Count());
            Assert.All(car.Places, p => Assert.True(p.Door is null || parts.Contains(p.Door), $"{type.Id}: {p.Door}"));
            Assert.All(car.Spaces.SelectMany(s => s.Doors), d => Assert.Contains(d, parts));
            Assert.All(car.Controls.SelectMany(c => c.Parts), p => Assert.Contains(p.Node, parts));
        }
    }

    [Fact]
    public void Machinery_starts_the_way_it_was_built()
    {
        var pose = new Motion(FireEngine).Pose(new Dictionary<string, double>());
        Assert.NotEmpty(pose);
        Assert.All(pose.Values, p => Assert.Equal(0, Math.Abs(p.Turn) + Math.Abs(p.Move), 1e-9));
    }

    [Fact]
    public void Far_away_nobody_is_inside()
    {
        var far = CarBuilder.Build(FireEngine.Recipe with { Lod = 1 });
        Assert.Empty(far.Places);
        Assert.Empty(far.Spaces);
        Assert.NotEmpty(far.Controls);
    }

    // The comparison with the old version has to notice when any of this is wrong.

    [Fact]
    public void Check_notices_a_moved_place() => AssertNoticed(FireEngine with { Places = [.. FireEngine.Places.Select(p => p with { Position = p.Position + new Vec3(0, 0.001, 0) })] }, "Place_Driver");

    [Fact]
    public void Check_notices_another_exit() => AssertNoticed(FireEngine with { Places = [.. FireEngine.Places.Select(p => p with { Exit = p.Exit + new Vec3(0.01, 0, 0) })] }, "exit");

    [Fact]
    public void Check_notices_a_missing_control() => AssertNoticed(FireEngine with { Controls = [.. FireEngine.Controls.Skip(1)] }, "animations");

    [Fact]
    public void Check_notices_a_control_that_reaches_further() =>
        AssertNoticed(FireEngine with { Controls = [.. FireEngine.Controls.Select(c => c with { Parts = [.. c.Parts.Select(p => p with { High = p.High * 1.01 })] })] }, "animation Ladder");

    [Fact]
    public void Check_notices_a_smaller_cargo_space()
    {
        var car = CarBuilder.Build(new CarRecipe { Type = "sedan", Era = "80s", Seed = 0 });
        AssertNoticed(car, car with { Spaces = [.. car.Spaces.Select(s => s with { Size = s.Size - new Vec3(0.01, 0, 0) })] }, "Space_Trunk");
    }

    private static void AssertNoticed(Car wrong, string expected) => AssertNoticed(FireEngine, wrong, expected);

    private static void AssertNoticed(Car right, Car wrong, string expected)
    {
        GlbFile good = new(GlbWriter.Write(right, "car")), bad = new(GlbWriter.Write(wrong, "car"));
        Assert.Equal([], GlbCheck.Compare(good, new(GlbWriter.Write(right, "car"))).Problems);
        Assert.Contains(GlbCheck.Compare(good, bad).Problems, p => p.Contains(expected));
    }
}
