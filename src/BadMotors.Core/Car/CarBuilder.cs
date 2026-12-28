namespace BadMotors.Core;

/// <summary>Builds a car from a recipe: designs it, makes the skin, cuts and adds all parts, paints it and sorts everything into nodes.</summary>
public static class CarBuilder
{
    public static Car Build(CarRecipe recipe)
    {
        var d = Designer.Design(recipe);
        if (d.Shape is not null) return VehicleBuilder.Build(recipe, d);
        var car = new CarBuild(d, DetailLevel.For(d, recipe.Lod ?? 0), recipe.Include ?? new()) { Damage = Damage.Of(d, recipe.Seed ?? 0) };

        CutSkin(car);
        FitParts(car);
        FitBoltOns(car);
        var colours = PaintScheme.Apply(car);
        JobKits.Fit(car, recipe.Paint, colours);
        FitEquipment(car);
        Wear.Apply(car);
        var coupling = d.Tow == "none" ? null : Towing.Fit(car, colours);
        if (d.Load == "fifth" || d.Tow is not ("none" or "ball")) PaintSheet.Fit(car); // a sleeper is taller than the cab, a trailer much longer
        TrunkSpace.Find(car);
        if (!car.Detail.Opens) CarBuild.Paint(car.Mesh.Faces.Where(f => f.Material == Material.Glass), Material.GlassDark); // far away there's nothing behind it

        // Only the bottom of the skin may be open: one edge per cell of the band, on both sides.
        int gaps = car.Skin.OpenEdges - 2 * car.Columns.Last + car.OpenOnPurpose;
        return Packer.Pack(car, recipe, colours, new(null, coupling, gaps));
    }

    /// <summary>Everything that's cut out of the skin or sunk into it.</summary>
    private static void CutSkin(CarBuild car)
    {
        var d = car.Design;
        if (d.IsTruck) Trucks.KeepCab(car);
        Glass.Cut(car);
        Cabin.Line(car);
        if (d.IsOpen) OpenTop.TakeOff(car);
        if (d.Radiator) CarBuild.Paint(car.Pick(t => t.Patch == Patch.Band && t.I < car.Columns.NoseCorner && t.J >= 1), Material.Chrome); // a plated shell round the radiator
        Lamps.Fit(car);
        Grille.Fit(car);
        if (d.IsTruck) Trucks.Face(car);
        Bumpers.Fit(car);
        if (d.Intakes) Trimmings.Intakes(car);
        Panels.CutDoors(car);
        Panels.CutHood(car);
        if (d.IsTruck) Trucks.FitBody(car);
        else Panels.CutTail(car);
        Panels.GiveBacks(car);
    }

    private static void FitParts(CarBuild car)
    {
        Cabin.Furnish(car);
        EngineBay.Fit(car);
        Trimmings.Fit(car);
        Wheels.Fit(car);
    }

    /// <summary>Wings, chrome and everything else that sits on the finished body.</summary>
    private static void FitBoltOns(CarBuild car)
    {
        var d = car.Design;
        bool near = car.Detail.Parts > 0, fine = car.Detail.Parts > 1;
        if (d.Wings == "bolted") BoltedWings.Fit(car);
        if (d.RoundWings) FitRoundWings(car);
        if (d.Fin > 0.02) Fifties.Fins(car);
        if (d.Skirts == "covers") Fifties.Skirts(car);
        if (d.Spare == "fender" && near) Prewar.SideMounts(car);
        if (d.IsOpen) FinishOpenTop(car);
        if (d.Spare == "tail" && near && !d.IsTruck && !d.PanelVan) Wheels.TailSpare(car);
        if (d.Field) FieldCar.Fittings(car);
        if (d.SplitScreen || d.RoofRing) FieldCar.BodyDetails(car);
        if (fine && (d.Gutter is not null || d.FenderTrim)) Vintage.Mouldings(car);
        if (d.Applies("hood") && car.Nodes.ContainsKey("Hood")) HoodPressing.Press(car);
        Trimmings.FitExtras(car);
    }

    private static void FitRoundWings(CarBuild car)
    {
        bool prewar = car.Design.Fender is not null;
        if (car.Design.BedBetweenWheels) car.BedBetween = Vintage.BedWidth(car) / 2 - 0.02;
        if (prewar) Prewar.Fenders(car); else Vintage.Fenders(car);
        if (prewar) Prewar.Chassis(car); else Vintage.FrontAxle(car);
        if (prewar) Prewar.Louvres(car);
        Vintage.Trinkets(car);
    }

    private static void FinishOpenTop(CarBuild car)
    {
        var d = car.Design;
        OpenTop.Rails(car, "Trunk");
        double seatX = (d.Width / 2 - 0.13) / 2;
        var (usualFront, usualRear) = Cabin.SeatRows(car, car.Skin.ShoulderZ(car.FrontDoorStart) - 0.82);
        double front = car.Nodes.TryGetValue("Seat_FL", out var seat) ? seat.Pivot.Z : usualFront;
        double rear = car.Nodes.TryGetValue("Seat_Rear", out var bench) ? bench.Pivot.Z : d.Seats > 2 ? usualRear : front;
        if (!(car.Include.Interior && car.Detail.Opens)) OpenTop.Tub(car, rear, front, seatX);
        if (d.Top == "targa") OpenTop.Hoop(car);
        else if (d.Fender is not null) Prewar.FoldedTop(car);
        else OpenTop.Cover(car, rear, seatX);
    }

    /// <summary>What its owner bolted on.</summary>
    private static void FitEquipment(CarBuild car)
    {
        var d = car.Design;
        if (d.Poptop != "none") Campers.Roof(car);
        if (d.Applies("poptop") && d.Awning != "none") Campers.VanAwning(car);
        if (d.Camper != "none") Campers.OnBed(car);
        Offroad.Fit(car);
        JobKits.FitToppers(car);
        Wasteland.Fit(car);
        if (d.Shell == "stripped") Wasteland.Strip(car);
    }
}
