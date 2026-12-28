namespace BadMotors.Core.Tests;

/// <summary>What the vehicles that aren't cars can be changed into, and the ones from the future.</summary>
public class ProportionTests
{
    private static IEnumerable<CarType> Others => CarType.All.Where(t => t.Shape is not null);
    private static CarControl[] SlidersOf(CarType type) => [.. CarControl.All.Where(c => c.Group == "Proportions" && type.Bones.ContainsKey(c.Key))];

    /// <summary>Far away is enough: the same points move, there are fewer of them.</summary>
    private static Car Build(CarRecipe recipe) => CarBuilder.Build(recipe with { Lod = 1 });
    private static CarRecipe Plain(CarType type) => new() { Type = type.Id, Era = type.Home ?? "80s" };
    private static float[] Points(Car car) => [.. car.Parts.SelectMany(p => p.Primitives).SelectMany(p => p.Positions)];

    [Fact]
    public void EverySliderChangesSomethingAndBreaksNothing()
    {
        List<string> wrong = [];
        foreach (var type in Others)
        {
            var usual = Points(Build(Plain(type)));
            foreach (var slider in SlidersOf(type))
                foreach (double end in new[] { slider.Min, slider.Max })
                {
                    var points = Points(Build(Plain(type).With(slider.Key, end)));
                    if (points.Any(p => !float.IsFinite(p))) wrong.Add($"{type.Id}, {slider.Key} {end}: a point is nowhere");
                    if (points.SequenceEqual(usual)) wrong.Add($"{type.Id}, {slider.Key} {end}: nothing changed");
                }
        }
        Assert.True(wrong.Count == 0, string.Join("\n", wrong));
    }

    [Fact]
    public void AtOneNothingChanges()
    {
        foreach (var type in Others)
        {
            var recipe = SlidersOf(type).Aggregate(Plain(type), (r, s) => r.With(s.Key, 1.0));
            Assert.True(Points(Build(recipe)).SequenceEqual(Points(Build(Plain(type)))), type.Id);
        }
    }

    [Fact]
    public void EveryOptionOfTheFutureChangesSomething()
    {
        List<string> wrong = [];
        foreach (var type in Others)
            foreach (var option in CarOption.All.Where(o => o.Group == "Sci-fi" && type.Bones.ContainsKey(o.Key)))
            {
                var seen = new HashSet<string>();
                foreach (var (answer, _) in option.Answers)
                {
                    var points = Points(CarBuilder.Build(Plain(type).With(option.Key, answer)));
                    if (points.Any(p => !float.IsFinite(p))) wrong.Add($"{type.Id}, {option.Key} {answer}: a point is nowhere");
                    if (!seen.Add($"{points.Length} {points.Sum(p => (double)Math.Abs(p)):F3}")) wrong.Add($"{type.Id}, {option.Key} {answer}: the same as another one");
                }
            }
        Assert.True(wrong.Count == 0, string.Join("\n", wrong));
    }

    /// <summary>Games ask for these by name.</summary>
    [Fact]
    public void TheDropshipKeepsItsParts()
    {
        var names = CarBuilder.Build(new() { Type = "dropship" }).Parts.Select(p => p.Node.Name).ToHashSet();
        foreach (string id in new[] { "FL", "FR", "RL", "RR" }) Assert.Superset(new HashSet<string> { $"Engine_{id}", $"Fan_{id}", $"Leg_{id}" }, names);
        Assert.Superset(new HashSet<string> { "Ramp", "Turret" }, names);
    }
}
