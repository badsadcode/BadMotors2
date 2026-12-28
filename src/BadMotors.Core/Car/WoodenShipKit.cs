namespace BadMotors.Core;

/// <summary>One plank edge of a clinker hull: how far down from the rail to the keel, and what share of the hull's width.</summary>
internal readonly record struct PlankEdge(double Down, double Wide);

/// <summary>A hull of planks that overlap.</summary>
internal sealed record ClinkerPlan
{
    /// <summary>From the rail to the keel.</summary>
    public required PlankEdge[] Edges { get; init; }
    /// <summary>The colour of each plank.</summary>
    public required Func<int, Material> Paint { get; init; }
    /// <summary>Height of the rail at t.</summary>
    public required Func<double, double> Rail { get; init; }
    /// <summary>Where the posts at the bow and the stern stand at a height.</summary>
    public required Func<double, double> Stem { get; init; }
    public required Func<double, double> Stern { get; init; }
    /// <summary>The outline of each edge, seen from above.</summary>
    public required Func<int, Func<double, double>> Outline { get; init; }
    public required ShipDeck[] Decks { get; init; }
    /// <summary>How far a plank's foot stands out over the next one.</summary>
    public required double Lap { get; init; }
    public double RailWidth { get; init; } = 0.07;
}

/// <summary>What the pirates, the Vikings and the merchants share: planks, masts, ropes and barrels.</summary>
internal abstract class WoodenShipKit(BodyKit kit) : SailingKit(kit)
{
    protected Vessel Clinker(ClinkerPlan plan)
    {
        double w = Half, draught = D.Draught!.Value;
        var lines = new List<HullLine>();
        for (int i = 0; i < plan.Edges.Length; i++)
        {
            bool isKeel = i == plan.Edges.Length - 1, overlaps = i > 0 && !isKeel && Fine;
            var edge = plan.Edges[i];
            var outline = plan.Outline(i);
            void Put(double out_, double drop)
            {
                double Height(double t) => Maths.Lerp(plan.Rail(t), -draught, edge.Down) - drop;
                double Width(double t)
                {
                    double v = outline(t);
                    return Math.Max(t < 0.5 ? 0.13 : 0, v * w * edge.Wide) + out_ * Math.Min(1, v * 2) * (t < 1 ? 1 : 0);
                }
                lines.Add(new(plan.Stern(Height(0)), plan.Stem(Height(1)), Height, isKeel ? Always(0) : Width, plan.Paint(i)));
            }
            if (overlaps) Put(plan.Lap, 0);
            Put(0, overlaps ? plan.Lap * 0.6 : 0);
        }
        return new(Kit, new() { Lines = [.. lines], Decks = plan.Decks, Rail = plan.RailWidth, RailMaterial = Material.Wood, Wall = Material.Wood, Crease = 28 });
    }

    /// <summary>A mast that stands on the deck, with a round of rope where the yard hangs.</summary>
    protected void Mast((double Foot, double Top) y, double z, double radius, double yard)
    {
        int segments = Kit.Car.ByDetail(5, 7, 10);
        Kit.Tube(Body, [new(0, y.Foot, z), new(0, Maths.Lerp(y.Foot, y.Top, 0.5), z), new(0, y.Top, z)], [radius, radius * 0.85, radius * 0.45], Material.Wood, segments);
        if (Near) Kit.Tube(Body, [new(0, yard - 0.14, z), new(0, yard + 0.14, z)], radius * 1.05, Material.Rope, segments);
    }

    protected void Rope(Vec3 from, Vec3 to, double radius = 0.022)
    {
        if (Near) Kit.Tube(Body, [from, to], radius, Material.Rope, 3);
    }

    protected void Barrel(double x, double y, double z, double size = 1)
    {
        Vec3 Up(double h) => new(x, y + h * size, z);
        Kit.Tube(Body, [Up(0), Up(0.25), Up(0.65), Up(0.9)], [0.27 * size, 0.35 * size, 0.35 * size, 0.27 * size], Material.WoodPale, Fine ? 9 : 6);
        if (Fine) foreach (double h in new[] { 0.2, 0.7 }) Kit.Tube(Body, [Up(h - 0.03), Up(h + 0.03)], 0.355 * size, Material.Mechanical, 9);
    }

    /// <summary>Coloured stripes sewn into a sail: every other column of its own grid, on both sides.</summary>
    protected void Stripes(string yard, Sail sail, (int Across, int Up) cells, Material material)
    {
        foreach (int side in CarBuild.BothSides)
            for (int i = 0; i < cells.Across; i += 2)
                Decal(yard, [.. Enumerable.Range(0, cells.Up + 1).Select(j => new[] { i, i + 1 }.Select(q => sail((double)q / cells.Across * 2 - 1, (double)j / cells.Up) + new Vec3(0, 0, side * 0.03)).ToArray())], new(0, 0, side), material);
    }
}
