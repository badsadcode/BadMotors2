namespace BadMotors.Core.Tests;

public class PaintTests
{
    private static readonly CarRecipe Sedan = new() { Type = "sedan", Era = "80s" };

    [Fact]
    public void A_clean_plain_car_needs_no_textures() => Assert.Null(CarPaint.Of(CarBuilder.Build(Sedan)));

    [Fact]
    public void A_wreck_loses_parts_but_keeps_its_skin_closed()
    {
        var wreck = CarBuilder.Build(Sedan.With("condition", 0.0) with { Seed = 3 });
        Assert.True(wreck.Parts.Count < CarBuilder.Build(Sedan with { Seed = 3 }).Parts.Count);
        Assert.Equal(0, wreck.OpenEdges);
    }

    [Fact]
    public void Lettering_and_number_survive_saving_and_opening()
    {
        var recipe = Sedan with { Text = "ZŁY \"POMYSŁ\"", Number = "42", Ink = "#ffffff" };
        Assert.Equal(recipe, CarRecipe.FromJson(recipe.ToJson()));
    }

    [Theory]
    [InlineData("""{"type":"sedan","ink":"white"}""")]
    [InlineData("""{"type":"sedan","art":"../../secret"}""")]
    [InlineData("""{"type":"sedan","set":{"livery":"tiger"}}""")]
    public void Paint_that_makes_no_sense_is_refused(string json) => Assert.Throws<FormatException>(() => CarBuilder.Build(CarRecipe.FromJson(json)));

    [Theory, InlineData(3), InlineData(4)]
    public void Png_comes_back_as_it_was(int channels)
    {
        var random = new Random(1);
        var pixels = new byte[31 * 17 * channels];
        random.NextBytes(pixels);
        var image = Png.Read(Png.Write(31, 17, pixels, channels));
        Assert.Equal((31, 17), (image.Width, image.Height));
        for (int i = 0; i < 31 * 17; i++)
            for (int c = 0; c < 4; c++) Assert.Equal(c < channels ? pixels[i * channels + c] : 255, image.Pixels[i * 4 + c]);
    }

    [Fact]
    public void Broken_pictures_are_refused_with_a_message()
    {
        byte[] file = Png.Write(8, 8, new byte[8 * 8 * 4], 4);
        Assert.Throws<FormatException>(() => Png.Read([1, 2, 3]));
        Assert.Throws<FormatException>(() => Png.Read(file[..^20]));
        Assert.Throws<FormatException>(() => OwnPicture.Read(file, Designer.Design(Sedan))); // not the shape of the template
    }

    [Fact]
    public void An_empty_template_is_no_painting()
    {
        var car = CarBuilder.Build(Sedan);
        Assert.Throws<FormatException>(() => OwnPicture.Read(PaintingSheet.Draw(car).ToTransparentPng(), car.Design));
    }

    [Fact]
    public void A_painted_template_colours_the_car()
    {
        var car = CarBuilder.Build(Sedan);
        var sheet = PaintingSheet.Draw(car);
        for (int i = 0; i < sheet.Pixels.Length; i += 4)
            if (sheet.Pixels[i + 3] == 0) (sheet.Pixels[i], sheet.Pixels[i + 1], sheet.Pixels[i + 2], sheet.Pixels[i + 3]) = (20, 200, 40, 255);
        string art = PictureGallery.Add(OwnPicture.Read(sheet.ToTransparentPng(), car.Design).Png);
        byte[] rgb = CarPaint.Of(CarBuilder.Build(Sedan with { Art = art }))!.Textures[Material.Paint].Rgb;
        int green = 0;
        for (int i = 0; i < rgb.Length; i += 3) if (rgb[i + 1] > 150 && rgb[i] < 60) green++;
        Assert.True(green > rgb.Length / 3 / 4, $"{green} green texels");
    }
}
