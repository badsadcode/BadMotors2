namespace BadMotors.Core;

/// <summary>One indexed mesh with a single material. Positions are measured from the pivot of its node.</summary>
public sealed record Primitive(Material Material, float[] Positions, float[] Normals, float[] Uvs, ushort[] Indices)
{
    public int Triangles => Indices.Length / 3;
}

/// <summary>A part of the finished car with everything that's drawn for it.</summary>
public sealed record CarPart(CarNode Node, IReadOnlyList<Primitive> Primitives);

/// <summary>A simple convex shape for physics.</summary>
public sealed record Hull(float[] Positions, ushort[] Indices);

/// <summary>A finished car: what the app draws and what the GLB is written from.</summary>
/// <param name="Colours">The colours of this car, where they differ from <see cref="MaterialLook"/>.</param>
/// <param name="OddPanels">Panels that came from another car, with their colour.</param>
/// <param name="OpenEdges">Edges where the skin gapes. Always 0, or something is wrong.</param>
public sealed record Car(CarRecipe Recipe, CarDesign Design, IReadOnlyList<CarPart> Parts, IReadOnlyDictionary<Material, string> Colours, Vec3 Min, Vec3 Max, Hull Hull,
    IReadOnlyList<(string Part, string Colour)> OddPanels, int OpenEdges)
{
    public int Triangles => Parts.Sum(p => p.Primitives.Sum(q => q.Triangles));
    /// <summary>A game draws every material of every part separately.</summary>
    public int DrawCalls => Parts.Sum(p => p.Primitives.Count);

    /// <summary>A material on this car, with its age and dirt. The paint has them in its texture as well, see <see cref="CarPaint"/>.</summary>
    public MaterialLook LookOf(Material material) => CleanLookOf(material).After(material, 1 - Design.Condition / 100, Design.Dirt / 100);

    /// <summary>The same on the day it was built.</summary>
    public MaterialLook CleanLookOf(Material material)
    {
        var look = MaterialLook.Of(material);
        if (Design.Matte && material is Material.Paint or Material.Paint2) look = look with { Metal = 0, Rough = 0.82, ClearCoat = null };
        return Colours.TryGetValue(material, out var own) ? look with { Colour = own, Glow = look.Glow is null ? null : own } : look;
    }

    /// <summary>An estimate from the size of the car, in kilograms.</summary>
    public double Mass
    {
        get
        {
            double build = Design.Kind switch { "van" => 0.82, "pickup" => 0.95, "suv" => 1.08, "offroader" => 1.12, _ => 1 };
            return Maths.Round((Design.Length * Design.Width * Design.Height * 108 + 60) * build * (Design.Axles > 1 ? 0.95 : 1) / 10) * 10;
        }
    }

    /// <summary>Which wheels are driven: "front", "rear" or "all".</summary>
    public string Drive
    {
        get
        {
            if (Design.Drive is { } own) return own;
            if (Design.Kind is "suv" or "offroader" || Design.Axles > 1) return "all";
            bool front = Design.Era is "90s" or "2000s" or "modern" ? Design.Kind != "pickup" : Design.Kind is "hatchback" or "city";
            return front ? "front" : "rear";
        }
    }

    /// <summary>The width with its wheels, which stand outside the body of a lifted car.</summary>
    public double FullWidth => Design.Lift == 0 ? Design.Width
        : Math.Max(Design.Width, Parts.Select(p => p.Node).Where(n => n.Wheel is not null).Max(n => Math.Abs(n.Pivot.X) * 2 + n.Wheel!.Width));
}
