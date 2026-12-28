namespace BadMotors.Core;

/// <summary>The size of a shipping container, and which colour it has.</summary>
internal static class ShipBox
{
    public const double Length = 12.19, Width = 2.44, Height = 2.59;
    /// <summary>From one box to the next beside it, and to the next on top of it.</summary>
    public const double RowWidth = 2.5, TierHeight = 2.62;

    /// <summary>What becomes more likely up to the next number.</summary>
    private static readonly (Material Material, double UpTo)[] Paints = [(Material.Cargo, 0.3), (Material.BoxBlue, 0.56), (Material.BoxGreen, 0.72), (Material.BoxGrey, 0.9), (Material.BoxYellow, 1)];

    /// <summary>A number from 0 to 1 that looks random but is always the same for the same place.</summary>
    public static double Chance(int a, int b, int c)
    {
        unchecked
        {
            int h = (a + 11) * 374761393 ^ (b + 7) * 668265263 ^ (c + 3) * 1274126177;
            h = (h ^ (h >>> 13)) * 1103515245;
            return (uint)(h ^ (h >>> 16)) / 4294967296.0;
        }
    }

    public static Material PaintOf(int bay, int row, int box)
    {
        double r = Chance(bay, row, box);
        return Paints.First(p => r < p.UpTo).Material;
    }
}

/// <summary>Containers side by side and on top of each other. Only what can be seen is drawn: a wall between two boxes isn't there.</summary>
/// <param name="folds">How many folds a long wall has.</param>
/// <param name="isPlain">Walls that face the next bay are one piece for a whole stack.</param>
internal sealed class ContainerStacks(BodyKit kit, int folds, bool isPlain) : SailingKit(kit)
{
    private const double W = ShipBox.Width / 2, L = ShipBox.Length / 2, Up = ShipBox.TierHeight, H = ShipBox.Height;

    /// <summary>A flat piece between two opposite corners' heights: foot from a to b, and the same edge again at the top.</summary>
    private void Sheet(string part, Vec3 a, Vec3 b, Vec3 c, Vec3 d, Vec3 out_, Material material) => Decal(part, [[a, b], [c, d]], out_, material);

    /// <summary>One wall of a box, folded like the real thing where it shows.</summary>
    /// <param name="put">Places a point, given how far along the wall it is, how deep, and how high.</param>
    private void Wall(string part, (double A, double B) along, (double Low, double High) y, Func<double, double, double, Vec3> put, Vec3 out_, Material material, int folds)
    {
        const double depth = 0.16;
        (double At, double Depth)[] line = folds > 0 ? [.. Enumerable.Range(0, folds * 2 + 1).Select(i => (Maths.Lerp(along.A, along.B, (double)i / folds / 2), i % 2 != 0 ? depth : 0))] : [(along.A, 0), (along.B, 0)];
        Decal(part, [.. new[] { y.Low, y.High }.Select(h => line.Select(p => put(p.At, p.Depth, h)).ToArray())], out_, material, 5);
    }

    /// <summary>A box on its own, seen from all sides: what hangs from a crane.</summary>
    /// <param name="at">The middle of its floor.</param>
    public void DrawBox(string part, Vec3 at, Material material)
    {
        var (x, y, z) = at;
        foreach (int m in CarBuild.BothSides)
        {
            Wall(part, (z - L, z + L), (y, y + H), (t, depth, h) => new(x + m * (W - depth), h, t), new(m, 0, 0), material, Fine ? 10 : 0);
            Wall(part, (x - W, x + W), (y, y + H), (t, _, h) => new(t, h, z + m * L), new(0, 0, m), material, 0);
        }
        foreach (var (h, m) in new[] { (y, -1), (y + H, 1) }) Sheet(part, new(x - W, h, z - L), new(x + W, h, z - L), new(x - W, h, z + L), new(x + W, h, z + L), new(0, m, 0), material);
    }

    /// <summary>A bay of stacks.</summary>
    /// <param name="tall">How many boxes high each stack is, from the right to the left.</param>
    /// <param name="isLast">Its doors at the back can be seen.</param>
    /// <param name="isFirst">The same for the front.</param>
    public void Draw(int id, double z, double floor, int[] tall, bool isLast, bool isFirst)
    {
        string bay = Kit.AddNode(new($"Bay_{id}", Body, new(0, floor, z)) { Part = "containers" });
        DrawDarkness(bay, z, floor, tall);
        for (int i = 0; i < tall.Length; i++)
        {
            double x = MiddleOf(i, tall.Length);
            bool isShort = ShipBox.Chance(id, i, 40) < 0.22; // two short ones instead of a long one
            (double A, double B)[] boxes = isShort ? [(z - L, z - 0.04), (z + 0.04, z + L)] : [(z - L, z + L)];
            for (int tier = 0; tier < tall[i]; tier++)
            {
                double y = floor + tier * Up;
                Material[] paints = [.. boxes.Select((_, q) => ShipBox.PaintOf(id, i, tier * 2 + q))];
                for (int q = 0; q < boxes.Length; q++)
                {
                    foreach (int m in CarBuild.BothSides)
                    {
                        int? next = i + m >= 0 && i + m < tall.Length ? tall[i + m] : null;
                        if (next > tier) continue;
                        Wall(bay, boxes[q], (y, y + H), (t, depth, h) => new(x + m * (W - depth), h, t), new(m, 0, 0), paints[q], Fine && next is null ? (int)Maths.Round((double)folds / boxes.Length) : 0);
                    }
                    var (a, b) = boxes[q];
                    if (tier == tall[i] - 1) Sheet(bay, new(x - W, y + H, a), new(x + W, y + H, a), new(x - W, y + H, b), new(x + W, y + H, b), Vec3.Up, paints[q]);
                }
                foreach (int m in CarBuild.BothSides) DrawEnd(bay, x, y, z + m * L, m, m > 0 ? paints[^1] : paints[0], m > 0 ? isFirst : isLast, tier, tall[i]);
            }
        }
    }

    private static double MiddleOf(double i, int rows) => (i - (rows - 1) / 2.0) * ShipBox.RowWidth;

    private void DrawEnd(string bay, double x, double y, double z, int way, Material paint, bool isSeen, int tier, int tall)
    {
        bool onePiece = isPlain && !isSeen;
        if (onePiece && tier > 0) return;
        Vec3 out_ = new(0, 0, way);
        Wall(bay, (x - W, x + W), (y, onePiece ? y + tall * Up - 0.03 : y + H), (t, _, h) => new(t, h, z), out_, paint, 0);
        if (!Fine || !isSeen) return;
        foreach (double q in new[] { -0.5, 0, 0.5 }) // the bars that lock the doors
        {
            double xb = x + q * W, zb = z + way * 0.05, low = y + 0.15, high = y + H - 0.15;
            Sheet(bay, new(xb - 0.05, low, zb), new(xb + 0.05, low, zb), new(xb - 0.05, high, zb), new(xb + 0.05, high, zb), out_, q != 0 ? Material.BoxGrey : Material.Trim);
        }
    }

    /// <summary>The boxes are hollow, so the slits between them get something dark behind: one sheet for every run of equal stacks.</summary>
    private void DrawDarkness(string bay, double z, double floor, int[] tall)
    {
        int n = tall.Length;
        double e = L - 0.05;
        void Dark(Vec3 a, Vec3 b, Vec3 c, Vec3 d, Vec3 out_) => Sheet(bay, a, b, c, d, out_, Material.Trim);
        for (int i = 0, j; i < n; i = j)
        {
            for (j = i + 1; j < n && tall[j] == tall[i];) j++;
            double right = MiddleOf(i, n) - W + (i > 0 ? 0 : 0.2), left = MiddleOf(j - 1, n) + W - (j < n ? 0 : 0.2), top = floor + tall[i] * Up - 0.06;
            Dark(new(right, top, z - e), new(left, top, z - e), new(right, top, z + e), new(left, top, z + e), Vec3.Up);
            foreach (int m in CarBuild.BothSides) Dark(new(right, floor, z + m * e), new(left, floor, z + m * e), new(right, top, z + m * e), new(left, top, z + m * e), new(0, 0, m));
            foreach (var (m, x, next) in new[] { (-1, right, i > 0 ? tall[i - 1] : 0), (1, left, j < n ? tall[j] : 0) })
            {
                if (next >= tall[i]) continue;
                double low = floor + next * Up - (next > 0 ? 0.06 : 0), xs = next > 0 ? x - m * 0.05 : x;
                Dark(new(xs, low, z - e), new(xs, low, z + e), new(xs, top, z - e), new(xs, top, z + e), new(m, 0, 0));
            }
        }
    }
}
