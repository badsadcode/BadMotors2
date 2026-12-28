namespace BadMotors.Core;

/// <summary>One painted material on the template: for every texel the point of the car it lies on, and the part that point belongs to.</summary>
internal sealed class PaintLayer(int texels)
{
    public readonly float[] Points = new float[texels * 3];
    public readonly byte[] Part = new byte[texels];
    /// <summary>How far out it lies in its view, or minus infinity where there's no paint.</summary>
    public readonly float[] Depth = PaintMap.Nothing(texels);

    public bool IsEmpty(int texel) => Depth[texel] == float.NegativeInfinity;
}

/// <summary>
/// The car, drawn on its own paint template: every texel knows where on the car it is. That's why rust can start at arches, sills and panel edges, and run on over the seams of the template.
/// </summary>
internal sealed class PaintMap
{
    /// <summary>The part of the template a texel belongs to. Hidden faces share a strip in the middle.</summary>
    public enum Area { Left, Right, Top, Front, Rear, Hidden }

    public static readonly Material[] Painted = [Material.Paint, Material.Paint2];
    /// <summary>Parts that aren't painted from the template: they turn, stand free of the body or lie inside it.</summary>
    private static readonly string[] LeftOut = ["Wheel", "Axle", "Kit_Cage", "Kit_Ram", "Kit_Spikes", "Kit_Aerials", "Kit_ScreenGuard", "Kit_Pipes", "Seat", "Engine", "Battery", "SteeringW"];

    public readonly int Width, Height;
    /// <summary>The outermost thing at every texel: how far out it is, what it is (0 nothing, 1 something without paint, 2 and up the painted materials), and its part.</summary>
    public readonly float[] Nearest;
    public readonly byte[] Cover, Owner;
    /// <summary>For each material of <see cref="Painted"/>, or null if the car doesn't have it.</summary>
    public readonly PaintLayer?[] Layers = new PaintLayer?[Painted.Length];

    public PaintMap(Car car, int width, int height)
    {
        (Width, Height) = (width, height);
        int texels = width * height;
        (Nearest, Cover, Owner) = (Nothing(texels), new byte[texels], new byte[texels]);
        for (int i = 0; i < car.Parts.Count; i++)
        {
            var part = car.Parts[i];
            if (LeftOut.Any(part.Node.Name.StartsWith)) continue;
            var origin = part.Node.Pivot - Vec3.Up * car.Design.Lift; // everything is measured as if the car stood on its own wheels
            foreach (var primitive in part.Primitives.Where(p => !IsInside(p.Material))) Draw(primitive, origin, (byte)i);
        }
    }

    public static float[] Nothing(int texels)
    {
        var depths = new float[texels];
        Array.Fill(depths, float.NegativeInfinity);
        return depths;
    }

    /// <summary>Lamps are left out too: a sign may reach over them.</summary>
    private static bool IsInside(Material m) => m is Material.Interior or Material.Lining or Material.Underbody or Material.LightHead or Material.LightTail or Material.LightIndicator or Material.LightReverse or Material.LightBeacon;

    public static Area AreaAt(double u, double v) => v switch
    {
        > 0.685 => Area.Left,
        > 0.375 => Area.Right,
        > 0.353 => Area.Hidden,
        _ => u < 0.73 ? Area.Top : v < 0.18 ? Area.Front : Area.Rear,
    };

    public Area AreaOf(int texel) => AreaAt((texel % Width + 0.5) / Width, (texel / Width + 0.5) / Height);

    private readonly record struct Corner(double U, double V, Vec3 Point);

    private void Draw(Primitive primitive, Vec3 origin, byte part)
    {
        int material = Array.IndexOf(Painted, primitive.Material);
        var layer = material < 0 ? null : Layers[material] ??= new(Width * Height);
        var (points, uvs) = (primitive.Positions, primitive.Uvs);
        Corner At(int v) => new(uvs[v * 2] * (double)Width, uvs[v * 2 + 1] * (double)Height, new(points[v * 3] + origin.X, points[v * 3 + 1] + origin.Y, points[v * 3 + 2] + origin.Z));
        for (int t = 0; t < primitive.Indices.Length; t += 3)
            Draw(At(primitive.Indices[t]), At(primitive.Indices[t + 1]), At(primitive.Indices[t + 2]), layer, (byte)(material + 2), part);
    }

    private void Draw(Corner p, Corner q, Corner r, PaintLayer? layer, byte cover, byte part)
    {
        var area = AreaAt((p.U + q.U + r.U) / 3 / Width, (p.V + q.V + r.V) / 3 / Height);
        double size = (q.U - p.U) * (r.V - p.V) - (q.V - p.V) * (r.U - p.U);
        if (Math.Abs(size) < 1e-6) return;
        double edge = 0.75 / Math.Sqrt(Math.Abs(size) + 1); // a little wide, so that no texel on an edge is missed
        static double Least(double a, double b, double c) => Math.Min(a, Math.Min(b, c));
        static double Most(double a, double b, double c) => Math.Max(a, Math.Max(b, c));
        int left = (int)Math.Max(0, Math.Floor(Least(p.U, q.U, r.U) - 0.5)), right = (int)Math.Min(Width - 1, Math.Ceiling(Most(p.U, q.U, r.U)));
        int top = (int)Math.Max(0, Math.Floor(Least(p.V, q.V, r.V) - 0.5)), bottom = (int)Math.Min(Height - 1, Math.Ceiling(Most(p.V, q.V, r.V)));
        for (int y = top; y <= bottom; y++)
            for (int x = left; x <= right; x++)
            {
                double u = x + 0.5, v = y + 0.5;
                double a = ((q.U - u) * (r.V - v) - (q.V - v) * (r.U - u)) / size, b = ((r.U - u) * (p.V - v) - (r.V - v) * (p.U - u)) / size, c = 1 - a - b;
                if (a < -edge || b < -edge || c < -edge) continue;
                double px = a * p.Point.X + b * q.Point.X + c * r.Point.X, py = a * p.Point.Y + b * q.Point.Y + c * r.Point.Y, pz = a * p.Point.Z + b * q.Point.Z + c * r.Point.Z;
                double depth = area switch { Area.Left => px, Area.Right => -px, Area.Top => py, Area.Front => pz, _ => -pz };
                int i = y * Width + x;
                // What isn't paint wins when both are equally far out.
                if (depth > Nearest[i] + 0.004 || (depth > Nearest[i] - 0.004 && layer is null))
                {
                    Nearest[i] = (float)Math.Max(depth, Nearest[i]);
                    (Cover[i], Owner[i]) = (cover, part);
                }
                if (layer is null || !(depth > layer.Depth[i])) continue;
                (layer.Depth[i], layer.Part[i]) = ((float)depth, part);
                (layer.Points[i * 3], layer.Points[i * 3 + 1], layer.Points[i * 3 + 2]) = ((float)px, (float)py, (float)pz);
            }
    }

    /// <summary>Metres to the nearest edge of a panel, up to 1. Found by handing the distance on from texel to texel, once forwards and once back.</summary>
    /// <param name="texel">Size of a texel in metres.</param>
    public float[] EdgeDistances(PaintLayer layer, double texel)
    {
        int w = Width, count = w * Height;
        var edge = new float[count];
        Array.Fill(edge, 1);
        for (int y = 1; y < Height - 1; y++)
            for (int x = 1; x < w - 1; x++)
            {
                int i = y * w + x;
                if (!layer.IsEmpty(i) && (Ends(i, i - 1) || Ends(i, i + 1) || Ends(i, i - w) || Ends(i, i + w))) edge[i] = 0;
            }
        bool Ends(int i, int j) => layer.IsEmpty(j) || layer.Part[j] != layer.Part[i] || Math.Abs((double)layer.Depth[j] - layer.Depth[i]) > 0.06;

        for (int i = w + 1; i < count; i++) edge[i] = (float)Math.Min(Math.Min(edge[i], edge[i - 1] + texel), Math.Min(edge[i - w] + texel, edge[i - w - 1] + texel * 1.41));
        for (int i = count - w - 2; i >= 0; i--) edge[i] = (float)Math.Min(Math.Min(edge[i], edge[i + 1] + texel), Math.Min(edge[i + w] + texel, edge[i + w + 1] + texel * 1.41));
        return edge;
    }
}
