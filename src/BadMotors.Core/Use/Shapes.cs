namespace BadMotors.Core;

/// <summary>One triangle of the finished car, measured from the middle of the car on the ground.</summary>
internal readonly record struct Triangle(Vec3 A, Vec3 B, Vec3 C)
{
    public double Low(int axis) => Math.Min(A[axis], Math.Min(B[axis], C[axis]));
    public double High(int axis) => Math.Max(A[axis], Math.Max(B[axis], C[axis]));

    /// <summary>How high the triangle is straight below a point, or null when it isn't there.</summary>
    public double? HeightBelow(Vec3 p)
    {
        double area = (B.X - A.X) * (C.Z - A.Z) - (B.Z - A.Z) * (C.X - A.X);
        if (Math.Abs(area) < 1e-9) return null;
        double u = ((B.X - p.X) * (C.Z - p.Z) - (B.Z - p.Z) * (C.X - p.X)) / area, v = ((C.X - p.X) * (A.Z - p.Z) - (C.Z - p.Z) * (A.X - p.X)) / area, w = 1 - u - v;
        double height = u * A.Y + v * B.Y + w * C.Y;
        return u < 0 || v < 0 || w < 0 || height > p.Y ? null : height;
    }
}

/// <summary>The smallest upright box round something.</summary>
internal readonly record struct Extent(Vec3 Low, Vec3 High)
{
    public Vec3 Middle => new((Low.X + High.X) / 2, (Low.Y + High.Y) / 2, (Low.Z + High.Z) / 2);
    public Vec3 Size => High - Low;
}

/// <summary>Measuring finished parts.</summary>
internal static class Shapes
{
    public static IEnumerable<Vec3> Points(this CarPart part)
    {
        var pivot = part.Node.Pivot;
        foreach (var p in part.Primitives)
            for (int i = 0; i < p.Positions.Length; i += 3) yield return new Vec3(p.Positions[i], p.Positions[i + 1], p.Positions[i + 2]) + pivot;
    }

    public static IEnumerable<Triangle> Triangles(this CarPart part)
    {
        var pivot = part.Node.Pivot;
        foreach (var p in part.Primitives)
        {
            Vec3 At(int i) => new Vec3(p.Positions[i * 3], p.Positions[i * 3 + 1], p.Positions[i * 3 + 2]) + pivot;
            for (int i = 0; i < p.Indices.Length; i += 3) yield return new(At(p.Indices[i]), At(p.Indices[i + 1]), At(p.Indices[i + 2]));
        }
    }

    public static Extent Extent(this CarPart part)
    {
        Vec3 low = new(double.PositiveInfinity, double.PositiveInfinity, double.PositiveInfinity), high = -low;
        foreach (var p in part.Points())
        {
            low = new(Math.Min(low.X, p.X), Math.Min(low.Y, p.Y), Math.Min(low.Z, p.Z));
            high = new(Math.Max(high.X, p.X), Math.Max(high.Y, p.Y), Math.Max(high.Z, p.Z));
        }
        return new(low, high);
    }

    /// <summary>True for what a vehicle pulls or pushes, which gets none of its signs.</summary>
    public static bool IsTow(Car car, CarPart part) => car.Coupling is not null && (part.Node.Name == "Barge" || IsTowed(part.Node.Name));

    /// <summary>True for a part on a trailer.</summary>
    public static bool IsTowed(string parent) => parent == "Trailer" || parent.EndsWith("_T");

    /// <summary>Rounded for the file, without a minus in front of a zero.</summary>
    public static double Tidy(double value, int decimals) => Maths.Fixed(value, decimals) + 0.0;

    /// <summary>Rounded to a millimetre.</summary>
    public static Vec3 Tidy(Vec3 v) => new(Tidy(v.X, 3), Tidy(v.Y, 3), Tidy(v.Z, 3));

    /// <summary>
    /// Sorts the way JavaScript sorts a short list. That matters where "about equal" counts as equal: then the result depends on who is compared with whom.
    /// </summary>
    public static void SortLikeJavaScript<T>(List<T> list, Comparison<T> compare)
    {
        if (list.Count < 2) return;
        int sorted = 2; // the part at the front that's in order already
        bool falling = compare(list[1], list[0]) < 0;
        while (sorted < list.Count && compare(list[sorted], list[sorted - 1]) < 0 == falling) sorted++;
        if (falling) list.Reverse(0, sorted);
        for (int i = sorted; i < list.Count; i++)
        {
            var item = list[i];
            int from = 0, to = i;
            while (from < to)
            {
                int middle = from + ((to - from) >> 1);
                if (compare(item, list[middle]) < 0) to = middle; else from = middle + 1;
            }
            list.RemoveAt(i);
            list.Insert(from, item);
        }
    }
}
