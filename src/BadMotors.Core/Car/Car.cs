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
/// <param name="OpenEdges">Edges where the skin gapes. Always 0, or something is wrong.</param>
public sealed record Car(CarRecipe Recipe, CarDesign Design, IReadOnlyList<CarPart> Parts, IReadOnlyDictionary<Material, string> Colours, Vec3 Min, Vec3 Max, Hull Hull, int OpenEdges)
{
    public int Triangles => Parts.Sum(p => p.Primitives.Sum(q => q.Triangles));
    /// <summary>A game draws every material of every part separately.</summary>
    public int DrawCalls => Parts.Sum(p => p.Primitives.Count);

    public MaterialLook LookOf(Material material) => MaterialLook.Of(material) is var look && Colours.TryGetValue(material, out var own) ? look with { Colour = own } : look;

    /// <summary>An estimate from the size of the car, in kilograms.</summary>
    public double Mass => Maths.Round((Design.Length * Design.Width * Design.Height * 108 + 60) / 10) * 10;
    public bool FrontWheelDrive => Design.Era is "90s" or "2000s" or "modern";
}
