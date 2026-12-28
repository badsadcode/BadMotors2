namespace BadMotors.Core;

/// <summary>Size of a barge: all of its length lies in front of `Stern`. The height is that of the wall round its hold.</summary>
internal sealed record BargePlan(double Length, double Width, double Height, double Draught, double Stern, string Freight);

/// <summary>A river barge without an engine. The floor of its hold stays above the water: games and the preview draw the sea as one flat sheet.</summary>
internal sealed class RiverBarge(BodyKit kit, BargePlan plan) : ShipKit(kit)
{
    /// <summary>Height of the deck, of the hold's floor, and thickness of the wall round the hold.</summary>
    private const double DeckHeight = 0.95, Floor = 0.12, Wall = 0.14;
    /// <summary>What covers over the hold add to the height.</summary>
    private const double Covers = 0.36;

    private readonly double _s = plan.Length / 40, _half = plan.Width / 2, _stern = plan.Stern, _bow = plan.Stern + plan.Length;
    /// <summary>The ends of the hold, and half its width.</summary>
    private double _back, _front, _inside;

    /// <summary>Takes room for the covers off the height of a barge that has them.</summary>
    public static double WallHeight(double height, string freight) => height - (freight == "covered" ? Covers : 0);

    public static Drawn Draw(BodyKit kit)
    {
        var d = kit.Car.Design;
        double stern = -d.Length / 2;
        var barge = new RiverBarge(kit, new(d.Length, d.Width, WallHeight(d.Height, d.Freight!), d.Draught!.Value, stern, d.Freight!));
        return barge.Afloat(barge.Draw(), 0.866) with { Offers = new("push plate", new(0, DeckHeight, Maths.Fixed(stern, 3))) };
    }

    public Vessel Draw()
    {
        double strip = 0.8 * Math.Min(1, _half / 4.5); // the deck beside the hold
        (_back, _front, _inside) = (_stern + 3.4 * _s, _bow - 5.2 * _s, _half - strip);
        var hull = DrawHull(strip);
        DrawCoaming();
        DrawFreight();
        DrawFittings(hull);
        return hull;
    }

    private Vessel DrawHull(double strip)
    {
        double w = _half, length = plan.Length, draught = plan.Draught;
        double Bow(double t) => t > 0.93 ? 1 - 0.3 * Math.Pow((t - 0.93) / 0.07, 2) : 1;
        double Up(double t) => DeckHeight + (t > 0.87 ? 0.35 * Math.Pow((t - 0.87) / 0.13, 2) : 0);
        double Deck(double z) => Up((z - _stern) / length);
        return new(Kit, new()
        {
            Rail = strip, RailMaterial = Material.DeckGrey, Wall = Material.Scrap,
            Cuts = [_stern + 0.93 * length],
            Lines =
            [
                new(_stern, _bow, Up, t => Bow(t) * w, Material.Paint),
                new(_stern + 0.03, _bow - 0.5 * _s, Always(0.16), t => Bow(t) * w * 0.995),
                new(_stern + 1.6 * _s, _bow - 4.2 * _s, Always(-draught + 0.12), Always(w * 0.97)),
                new(_stern + 1.7 * _s, _bow - 4.4 * _s, Always(-draught), Always(0)),
            ],
            Decks = [new(_back, Deck, Material.DeckGrey), new(_front, Always(Floor), Material.Scrap, 0), new(99, Deck, Material.DeckGrey)],
        });
    }

    /// <summary>The wall round the hold, with ribs outside.</summary>
    private void DrawCoaming()
    {
        double x = _inside, low = DeckHeight - 0.02, top = plan.Height, middle = (_back + _front) / 2, length = _front - _back + 2 * Wall;
        foreach (int side in CarBuild.BothSides)
        {
            Kit.Box(Body, new(side * (x + Wall / 2), (low + top) / 2, middle), Wall, top - low, length, Material.Paint2);
            if (!Near) continue;
            Kit.Box(Body, new(side * (x + Wall / 2 + 0.03), top - 0.06, middle), Wall + 0.12, 0.09, length, Material.Paint);
            foreach (double z in BodyKit.Spread(_back, _front, Fine ? 14 : 7)) Kit.Box(Body, new(side * (x + Wall + 0.05), (low + top) / 2 - 0.05, z), 0.1, top - low - 0.1, 0.08, Material.Paint2);
        }
        foreach (var (z, way) in new[] { (_back, -1), (_front, 1) })
        {
            Kit.Box(Body, new(0, (low + top) / 2, z + way * Wall / 2), 2 * x, top - low, Wall, Material.Paint2);
            if (Near) Kit.Box(Body, new(0, top - 0.06, z + way * (Wall / 2 + 0.03)), 2 * x, 0.09, Wall + 0.12, Material.Paint);
        }
    }

    private void DrawFreight()
    {
        double top = plan.Height, hold = _front - _back;
        if (plan.Freight is "coal" or "sand" or "gravel")
        {
            const int heaps = 3;
            double length = hold / heaps;
            for (int i = 0; i < heaps; i++) Cargo.Pour(Kit, plan.Freight, new(2 * _inside - 0.02, length, Floor, _back + (i + 0.5) * length, (top - Floor - 0.95) / 0.62), 0.88);
        }
        Kit.AddSpace(new(Body, new(0, Floor, (_back + _front) / 2), 2 * _inside, top - Floor + 0.05, hold));
        if (plan.Freight == "covered") DrawCovers(6, hold / 6, top);
    }

    /// <summary>Every other cover stands a little higher, and the ones between slide under it.</summary>
    private void DrawCovers(int n, double length, double top)
    {
        for (int i = 0; i < n; i++)
        {
            bool high = i % 2 == 1;
            double z = _back + (i + 0.5) * length, y = top + 0.01 + (high ? 0.2 : 0), foot = y - (high ? 0.2 : 0), half = _inside + Wall + (high ? 0.1 : 0.02), reach = length / 2 + (high ? 0.1 : -0.01);
            string hatch = Kit.AddNode(new($"Hatch_{i + 1}", Body, new(0, y, z))
            {
                Part = "hatch",
                Joint = high ? null : new(Vec3.Ahead, 0, length, true),
                Cycle = high ? null : [.. new[] { 0, 0, 0.5, 1, 1, 1, 0.5, 0 }.Select(q => q * length)],
            });
            Kit.FrontPlate(hatch, [(-half, foot), (half, foot), (half, y + 0.06), (half * 0.55, y + 0.15), (-half * 0.55, y + 0.15), (-half, y + 0.06)], z - reach, z + reach, Material.Rim);
        }
    }

    /// <summary>Bollards, a winch, a lamp at each corner of the bow, and the plate that a pusher leans against.</summary>
    private void DrawFittings(Vessel hull)
    {
        double w = _half;
        foreach (int side in CarBuild.BothSides)
        {
            foreach (double z in new[] { _stern + 0.9 * _s, _stern + 2.4 * _s, _bow - 2.6 * _s }) Bollard(new(side * (w * 0.78), DeckAt(z), z), 1.4);
            if (Near) foreach (double share in new[] { 0.3, 0.72 }) Bumper(new(side * w, 0.62, Maths.Lerp(_back, _front, share)), 0.36, side);
            double front = _bow - 0.9 * _s, x = side * (hull.Half(front) - 0.25), y = DeckAt(front);
            if (Near) Kit.Tube(Body, [new(x, y, front), new(x, y + 0.55, front)], 0.03, Material.Trim, 5);
            Lantern($"Light_Bow_{CarBuild.Letter(side)}", new(x, y + 0.6, front), 0.08);
        }
        double zw = _bow - 3.7 * _s, yw = DeckAt(zw);
        Kit.Box(Body, new(0, yw + 0.32, zw), 1.5, 0.64, 0.7, Material.Frame, 0.05);
        if (Near) foreach (int side in CarBuild.BothSides) Kit.Tube(Body, [new(side * 0.75, yw + 0.42, zw), new(side * 1.2, yw + 0.42, zw)], [0.3, 0.24], Material.Mechanical, 11);
        string plate = Kit.AddNode(new("Push_Plate", Body, new(0, DeckHeight, _stern)) { Part = "coupling", Couples = "push knees" });
        foreach (int side in CarBuild.BothSides) Kit.Box(plate, new(side * 0.5 * w, 0.56, _stern + 0.02), 0.9, 0.7, 0.04, Material.Mechanical); // the length counts from here

        double DeckAt(double z) => hull.Rail(z);
    }
}
