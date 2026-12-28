namespace BadMotors.Core;

/// <summary>Builds a car from a recipe: designs it, makes the skin, cuts and adds all parts, paints it and sorts everything into nodes.</summary>
public static class CarBuilder
{
    public static Car Build(CarRecipe recipe)
    {
        var design = Designer.Design(recipe);
        int lod = recipe.Lod ?? 0;
        var car = new CarBuild(design, DetailLevel.For(design, lod), recipe.Include ?? new());

        Glass.Cut(car);
        Cabin.Line(car);
        Lamps.Fit(car);
        Grille.Fit(car);
        Bumpers.Fit(car);
        Panels.CutDoors(car);
        Panels.CutHood(car);
        Panels.CutTrunk(car);
        Panels.GiveBacks(car);
        Cabin.Furnish(car);
        EngineBay.Fit(car);
        Trimmings.Fit(car);
        Wheels.Fit(car);
        HoodPressing.Press(car);
        Trimmings.FitExtras(car);
        var colours = PaintScheme.Apply(car);
        if (!car.Detail.Opens) CarBuild.Paint(car.Mesh.Faces.Where(f => f.Material == Material.Glass), Material.GlassDark); // far away there's nothing behind it

        // Only the bottom of the skin may be open: one edge per cell of the band, on both sides.
        int gaps = car.Skin.OpenEdges - 2 * car.Columns.Last;
        return Packer.Pack(car, recipe, colours, gaps);
    }
}
