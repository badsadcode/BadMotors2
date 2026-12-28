namespace BadMotors.Core;

/// <summary>A flat piece of metal: its middle and its size, in the places of a <see cref="Marking"/>.</summary>
internal sealed record Spot(double A, double B, double Width, double Height);

/// <summary>Where a sign would like to go.</summary>
internal sealed record Wish
{
    /// <summary>It may not reach outside this part of the length.</summary>
    public (double From, double To)? Range { get; init; }
    /// <summary>Heights that have to stay free.</summary>
    public (double Low, double High)? Clear { get; init; }
    /// <summary>The best place along the car, as a share of its length, and the best height.</summary>
    public double Bias { get; init; }
    public double? Middle { get; init; }
    /// <summary>How even the metal has to be, if it isn't the usual: steps between neighbouring cells in metres.</summary>
    public double? Step { get; init; }
    /// <summary>It may not run over the gap between two parts.</summary>
    public bool OnOnePart { get; init; }
}

/// <summary>Looks for free metal for signs: flat, painted in one colour, and without handles, strips or lamps on it.</summary>
internal sealed class FreeMetal(Car car, PaintMap map)
{
    /// <summary>Two neighbouring cells may differ by this much in depth, in metres, and still count as flat.</summary>
    private const double Flat = 0.035, Ribbed = 0.085;

    private readonly PaintSheet _sheet = PaintSheet.Of(car.Design);

    /// <summary>The largest free piece of a given shape, or null. Among equals the one closest to where it's wanted.</summary>
    /// <param name="aspect">Width divided by height.</param>
    /// <param name="highest">The largest height that's useful.</param>
    public Spot? Find(Chart chart, double aspect, double highest, Wish wish)
    {
        var smooth = Find(chart, aspect, highest, wish, Flat);
        if (car.Data is null || smooth?.Height > highest * 0.6) return smooth;
        // Ribbed wagon sides leave next to no smooth metal, so there a sign may run over the ribs.
        var rough = Find(chart, aspect, highest, wish, Ribbed);
        return rough is not null && (smooth is null || rough.Height > smooth.Height * 1.4) ? rough : smooth;
    }

    /// <param name="flat">How even it has to be.</param>
    private Spot? Find(Chart chart, double aspect, double highest, Wish wish, double flat)
    {
        double cell = Math.Max(0.04, _sheet.Length / 1600), start = chart == Chart.Side ? _sheet.Middle - _sheet.Length / 2 : -_sheet.Width / 2;
        int columns = (int)Math.Floor((chart == Chart.Side ? _sheet.Length : _sheet.Width) / cell), rows = (int)Math.Floor((_sheet.Height + _sheet.Low) / cell);
        int[] taken = CountTaken(MarkTaken(chart, wish, flat, cell, start, columns, rows), columns, rows);
        double middle = wish.Middle ?? car.Design.Height * 0.5;
        for (int h = (int)Maths.Round(highest / cell); h >= 2; h--)
        {
            int w = (int)Math.Ceiling(h * aspect);
            Spot? best = null;
            double least = double.PositiveInfinity;
            for (int j = 0; j + h <= rows; j++)
                for (int i = 0; i + w <= columns; i++)
                {
                    int At(int x, int y) => taken[y * (columns + 1) + x];
                    if (At(i + w, j + h) - At(i + w, j) - At(i, j + h) + At(i, j) != 0) continue;
                    double a = start + (i + w / 2.0) * cell, b = (j + h / 2.0) * cell, away = Math.Abs(a - wish.Bias * car.Design.Length) + Math.Abs(b - middle) * 1.5;
                    if (away < least) (least, best) = (away, new(a, b, w * cell, h * cell));
                }
            if (best is not null) return best;
        }
        return null;
    }

    private enum Cell : byte { Free, Taken, Bare }

    /// <summary>Divides the view into cells and finds out which can't carry paint.</summary>
    private Cell[] MarkTaken(Chart chart, Wish wish, double flat, double size, double start, int columns, int rows)
    {
        int count = columns * rows;
        var cells = new Cell[count];
        var depth = new float[count];
        byte[] part = new byte[count], cover = new byte[count];
        bool side = chart == Chart.Side;
        // Something that can swing out, such as a crane, needs its wheels in sight.
        bool[] towed = [.. car.Parts.Select(p => Shapes.IsTow(car, p))]; // the car's signs stay on the car
        CarNode[] wheels = side && car.Parts.Any(p => p.Node.Joint is not null) ? [.. car.Parts.Select(p => p.Node).Where(n => n.Wheel is not null)] : [];
        for (int j = 0; j < rows; j++)
            for (int i = 0; i < columns; i++)
            {
                int k = j * columns + i;
                double a = start + (i + 0.5) * size, b = (j + 0.5) * size;
                if (wish.Clear is { } clear && b > clear.Low && b < clear.High) cells[k] = Cell.Taken;
                if (wheels.Any(n => Maths.Hypot(a - n.Pivot.Z, b - n.Pivot.Y) < n.Wheel!.Radius + 0.17)) cells[k] = Cell.Taken;
                if (wish.Range is { } range && (start + i * size < range.From || start + (i + 1) * size > range.To)) cells[k] = Cell.Taken;
                foreach (double off in (ReadOnlySpan<double>)[-0.35, 0, 0.35]) // three looks per cell find thin strips too
                {
                    int texel = TexelAt(chart, a, b + off * size);
                    (depth[k], part[k], cover[k]) = (map.Nearest[texel], map.Owner[texel], map.Cover[texel]);
                    if (cover[k] < 2) cells[k] = Cell.Bare;
                    if (towed[part[k]]) cells[k] = Cell.Taken;
                }
            }

        for (int k = 0; k < count; k++) // some air round handles and strips
        {
            if (cells[k] != Cell.Bare) continue;
            int i = k % columns;
            if (i > 0) Take(k - 1);
            if (i + 1 < columns) Take(k + 1);
            if (k >= columns) Take(k - columns);
            if (k + columns < count) Take(k + columns);
        }
        void Take(int k)
        {
            if (cells[k] == Cell.Free) cells[k] = Cell.Taken;
        }

        for (int k = 0; k < count; k++)
            if ((k % columns + 1 < columns && Differ(k, k + 1)) || (k + columns < count && Differ(k, k + columns))) cells[k] = Cell.Taken;
        bool Differ(int k, int next) => Math.Abs((double)depth[next] - depth[k]) > (wish.Step ?? flat) || cover[next] != cover[k] || (wish.OnOnePart && part[next] != part[k]);
        return cells;
    }

    /// <summary>Counts the taken cells in every rectangle that starts in the first corner. With that, any rectangle can be judged from its four corners.</summary>
    private static int[] CountTaken(Cell[] cells, int columns, int rows)
    {
        int row = columns + 1;
        var sum = new int[row * (rows + 1)];
        for (int j = 0; j < rows; j++)
            for (int i = 0; i < columns; i++)
                sum[(j + 1) * row + i + 1] = (cells[j * columns + i] == Cell.Free ? 0 : 1) + sum[j * row + i + 1] + sum[(j + 1) * row + i] - sum[j * row + i];
        return sum;
    }

    private int TexelAt(Chart chart, double a, double b)
    {
        double height = (b - _sheet.Low) / _sheet.Height;
        var (u, v) = chart switch
        {
            Chart.Side => (0.5 - (a - _sheet.Middle) / _sheet.Length, 0.98 - height * 0.29), // the left; what's there is nearly always on the right as well
            Chart.Front => (0.74 + (a / _sheet.Width + 0.5) * 0.25, 0.17 - height * 0.16),
            _ => (0.74 + (0.5 - a / _sheet.Width) * 0.25, 0.35 - height * 0.16),
        };
        return Math.Min(map.Height - 1, (int)Math.Floor(v * map.Height)) * map.Width + Math.Min(map.Width - 1, Math.Max(0, (int)Math.Floor(u * map.Width)));
    }
}
