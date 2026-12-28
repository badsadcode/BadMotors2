namespace BadMotors.Core.Tests;

public class DoorTests
{
    private static IEnumerable<CarType> Cars => CarType.All.Where(t => t.Shape is null);

    private static CarRecipe Plain(CarType type) => new() { Type = type.Id, Era = type.Home ?? "80s" };

    /// <summary>Moves every slider a little, the way "Surprise me" does.</summary>
    private static CarRecipe Shaken(CarType type, Random random)
    {
        var recipe = Plain(type) with { Seed = random.Next(1, 99999) };
        var usual = Designer.Design(recipe);
        foreach (var slider in CarControl.All.Where(c => !c.Fixed && !c.IsNew))
            if (usual.Number(slider.Key) is { } value)
                recipe = recipe.With(slider.Key, value + Math.Min((slider.Max - slider.Min) * 0.2, Math.Max(Math.Abs(value) * 0.1, slider.Step * 2)) * (random.NextDouble() + random.NextDouble() - 1));
        return recipe;
    }

    [Fact]
    public void PeopleFitThroughEveryDoor()
    {
        var random = new Random(5);
        List<string> narrow = [];
        foreach (var type in Cars)
            foreach (var recipe in Enumerable.Range(0, 20).Select(_ => Shaken(type, random)).Prepend(Plain(type)))
            {
                var d = Designer.Design(recipe);
                if (d.FrontDoor < 0.84 || d.RearDoor < 0.64) narrow.Add($"{d.FrontDoor} and {d.RearDoor}: {recipe.ToJson(false)}");
            }
        Assert.Empty(narrow);
    }

    [Fact]
    public void ASliderGivesTheWidthItSays()
    {
        List<string> wrong = [];
        foreach (var type in Cars)
            foreach (double front in new[] { 0.8, 1.4 })
            {
                var recipe = Plain(type).With("frontDoor", front);
                var d = Designer.Design(recipe);
                if (d.DoorsOverWheels && d.FrontDoor > front) continue; // it has to reach from the wheel to where you sit
                if (d.FrontDoor is { } got && Math.Abs(got - front) > 0.02) wrong.Add($"{type.Id}: front {got} instead of {front}");
                if (d.RearDoor is null) continue;
                d = Designer.Design(recipe.With("rearDoor", 1.1));
                if (Math.Abs(d.FrontDoor!.Value - front) > 0.02 || Math.Abs(d.RearDoor!.Value - 1.1) > 0.02) wrong.Add($"{type.Id}: {d.FrontDoor} and {d.RearDoor} instead of {front} and 1.1");
            }
        Assert.Empty(wrong);
    }

    [Fact]
    public void NoCarGapesWithOtherDoors()
    {
        var gaping = Cars.SelectMany(t => new[] { Plain(t), Plain(t).With("frontDoor", 1.0), Plain(t).With("frontDoor", 1.5).With("rearDoor", 1.2) })
            .Where(r => CarBuilder.Build(r with { Lod = 1 }).OpenEdges != 0).Select(r => r.ToJson(false));
        Assert.Empty(gaping);
    }

    [Theory]
    [InlineData("sedan"), InlineData("coupe"), InlineData("pickup"), InlineData("van"), InlineData("eurotractor"), InlineData("jajko"), InlineData("traper"), InlineData("minibus")]
    public void WideDoorsLeaveNoGaps(string type)
    {
        var car = CarBuilder.Build(Plain(CarType.Get(type)).With("frontDoor", 1.5).With("rearDoor", 1.2));
        Assert.Equal(0, car.OpenEdges);
        Assert.Contains(car.Parts, p => p.Node.Name == "Door_FL" && p.Primitives.Count > 0);
    }

    [Fact]
    public void DoorsAsFirstDrawnStayAsTheyWere()
    {
        var before = Designer.Design(Plain(CarType.Get("bulka")).With("doorFit", "drawn"));
        Assert.Equal(0.434, before.RearDoor!.Value, 0.001);
    }
}
