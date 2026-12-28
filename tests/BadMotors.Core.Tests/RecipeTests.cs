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
    [InlineData("""{"type":"sedan","era":"20s"}""")]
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
    public void App_can_show_every_option_of_every_era()
    {
        foreach (var era in CarEra.All.Where(e => e.Ready))
        {
            var design = Designer.Design(new CarRecipe { Era = era.Id });
            foreach (var option in CarOption.All) Assert.Contains(design.Choice(option.Key), option.Answers.Select(a => a.Id));
            foreach (var slider in CarControl.All) Assert.InRange(design.Number(slider.Key)!.Value, slider.Min, slider.Max);
        }
    }

    [Fact]
    public void Far_away_a_car_costs_much_less()
    {
        int[] triangles = [.. Enumerable.Range(0, 3).Select(lod => CarBuilder.Build(new CarRecipe { Lod = lod }).Triangles)];
        Assert.True(triangles[1] < triangles[0] / 2 && triangles[2] < triangles[1] / 2, string.Join(", ", triangles));
    }
}
