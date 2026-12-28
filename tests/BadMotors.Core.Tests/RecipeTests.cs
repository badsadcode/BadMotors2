namespace BadMotors.Core.Tests;

public class RecipeTests
{
    [Fact]
    public void Recipe_survives_saving_and_opening()
    {
        var recipe = new CarRecipe { Era = "60s", Seed = 4294967295, Lod = 1, Paint = "#123456" }.With("length", 4.75).With("grille", "slots");
        Assert.Equal(recipe, CarRecipe.FromJson(recipe.ToJson()));
    }

    [Fact]
    public void Recipe_of_the_old_version_can_be_opened()
    {
        var recipe = CarRecipe.FromJson("""{"type":"sedan","era":"80s","seed":7,"set":{"length":4.8,"lamps":"twin"},"include":{"interior":false}}""");
        var car = CarBuilder.Build(recipe);
        Assert.Equal(4.8, car.Design.Number("length"));
        Assert.DoesNotContain(car.Parts, p => p.Node.Name == "SteeringWheel");
    }

    [Theory]
    [InlineData("""{"type":"tank"}""")]
    [InlineData("""{"type":"sedan","era":"1880s"}""")]
    [InlineData("""{"type":"eighteen","era":"80s"}""")]
    [InlineData("""{"type":"sedan","era":"80s","set":{"lenght":4.8}}""")]
    [InlineData("""{"type":"sedan","era":"80s","set":{"lamps":"candles"}}""")]
    [InlineData("""{"type":""")]
    public void What_cannot_be_built_is_refused_with_a_message(string json) => Assert.Throws<FormatException>(() => CarBuilder.Build(CarRecipe.FromJson(json)));

    [Fact]
    public void Same_recipe_gives_the_same_file()
    {
        var recipe = new CarRecipe { Era = "90s", Seed = 5 };
        Assert.Equal(GlbWriter.Write(CarBuilder.Build(recipe), "a"), GlbWriter.Write(CarBuilder.Build(recipe), "a"));
    }

    [Fact]
    public void App_can_show_every_option_of_every_type_and_era()
    {
        foreach (var type in CarType.All.Where(t => t.IsReady))
            foreach (var era in CarEra.All)
            {
                string car = $"{type.Id}, {era.Id}: ";
                var design = Designer.Design(new CarRecipe { Type = type.Id, Era = era.Id });
                foreach (var option in CarOption.All.Where(o => design.Applies(o.Key))) Assert.True(option.Answers.Any(a => a.Id == design.Choice(option.Key)), car + option.Key);
                foreach (var slider in CarControl.All.Where(c => design.Applies(c.Key))) Assert.True(design.Number(slider.Key) is not null, car + slider.Key);
            }
    }

    [Fact]
    public void Every_type_can_be_built_and_has_no_gaps()
    {
        foreach (var type in CarType.All.Where(t => t.IsReady))
            Assert.True(CarBuilder.Build(new CarRecipe { Type = type.Id, Era = type.Home ?? "80s", Seed = 9, Lod = 1 }).OpenEdges == 0, type.Id);
    }

    [Fact]
    public void What_makes_no_sense_on_a_type_is_ignored()
    {
        var plain = new CarRecipe { Type = "sedan", Era = "80s" };
        Assert.False(Designer.Design(plain).Applies("load"));
        Assert.Equal(CarBuilder.Build(plain).Triangles, CarBuilder.Build(plain.With("load", "crane")).Triangles);
    }

    [Fact]
    public void Far_away_a_car_costs_much_less()
    {
        int[] triangles = [.. Enumerable.Range(0, 3).Select(lod => CarBuilder.Build(new CarRecipe { Lod = lod }).Triangles)];
        Assert.True(triangles[1] < triangles[0] / 2 && triangles[2] < triangles[1] / 2, string.Join(", ", triangles));
    }
}
