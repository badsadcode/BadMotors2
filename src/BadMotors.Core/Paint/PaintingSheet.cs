namespace BadMotors.Core;

/// <summary>
/// Draws the picture that people paint on: the car from five sides, like a blueprint. It's see-through where there's paint, with lines along the panels, and grey where paint doesn't go.
/// </summary>
public static class PaintingSheet
{
    internal static readonly (byte R, byte G, byte B) Line = (23, 211, 201), Fill = (91, 107, 116);
    private static readonly string[] Names = ["left", "right", "top", "front", "rear"];
    private static readonly string[] NotOnSheet = ["Wheel", "Axle"];

    /// <summary>Does anything on this car take paint?</summary>
    public static bool IsPaintable(Car car) => car.Parts.Any(p => !NotOnSheet.Any(p.Node.Name.StartsWith) && p.Primitives.Any(q => PaintMap.Painted.Contains(q.Material)));

    public static Image Draw(Car car)
    {
        var blueprint = Blueprint.Of(car.Design);
        int w = blueprint.Width, h = blueprint.Height;
        var depth = PaintMap.Nothing(w * h);
        var what = new ushort[w * h]; // two numbers for each part: the odd one means that paint goes there in this very view
        DrawParts(car, blueprint, depth, what);

        var image = new Image(w, h);
        double step = Math.Max(0.025, 3 / blueprint.Scale); // a step in the metal gets a line too
        for (int y = 1; y < h - 1; y++)
            for (int x = 1; x < w - 1; x++)
            {
                int i = y * w + x;
                bool paint = IsPaint(what[i]);
                bool IsEdge(int j) => what[j] != what[i] ? paint || IsPaint(what[j]) : paint && Math.Abs((double)depth[j] - depth[i]) > step;
                if (IsEdge(i + 1) || IsEdge(i + w) || IsEdge(i - 1) || IsEdge(i - w)) Put(image, i, Line);
                else if (what[i] != 0 && !paint) Put(image, i, Fill);
            }
        // The names stand outside the views, so they don't land on the car.
        int size = (int)Math.Max(9, Maths.Round(blueprint.Views[0].Y * 0.42));
        for (int view = 0; view < Names.Length; view++) Write(image, Names[view], blueprint.Views[view].X, Math.Max(1, blueprint.Views[view].Y - size - 3), size);
        return image;
    }

    private static bool IsPaint(ushort what) => (what & 1) != 0;

    private static void Put(Image image, int pixel, (byte R, byte G, byte B) c) =>
        (image.Pixels[pixel * 4], image.Pixels[pixel * 4 + 1], image.Pixels[pixel * 4 + 2], image.Pixels[pixel * 4 + 3]) = (c.R, c.G, c.B, 255);

    private static void Write(Image image, string text, int left, int top, int height)
    {
        var letters = new Lettering(text);
        for (int y = 0; y < height; y++)
            for (int x = 0; x < letters.Width * height && left + x < image.Width; x++)
                if (letters.DistanceAt((x + 0.5) / height, 1 - (y + 0.5) / height) < 0) Put(image, (top + y) * image.Width + left + x, Line);
    }

    /// <summary>Draws every triangle as you'd see it from each side.</summary>
    private static void DrawParts(Car car, Blueprint blueprint, float[] depth, ushort[] what)
    {
        var sheet = PaintSheet.Of(car.Design);
        for (int n = 0; n < car.Parts.Count; n++)
        {
            var (node, primitives) = (car.Parts[n].Node, car.Parts[n].Primitives);
            bool bare = NotOnSheet.Any(node.Name.StartsWith);
            foreach (var p in primitives)
                for (int t = 0; t < p.Indices.Length; t += 3)
                {
                    int[] ids = [p.Indices[t], p.Indices[t + 1], p.Indices[t + 2]];
                    // A face takes its paint from one view only.
                    int own = bare || !PaintMap.Painted.Contains(p.Material) ? -1
                        : Blueprint.ViewAt(ids.Sum(i => (double)p.Uvs[i * 2]) / 3, ids.Sum(i => (double)p.Uvs[i * 2 + 1]) / 3);
                    Vec3[] corners = [.. ids.Select(i => new Vec3(p.Positions[i * 3], p.Positions[i * 3 + 1], p.Positions[i * 3 + 2]) + node.Pivot)];
                    for (int view = 0; view < Names.Length; view++)
                    {
                        var box = blueprint.Views[view];
                        Vec3[] seen = [.. corners.Select(c =>
                        {
                            var (u, v, z) = See((PaintMap.Area)view, c, sheet, car.Design.Lift);
                            return new Vec3(box.X + u * box.Width, box.Y + (1 - v) * box.Height, z);
                        })];
                        Draw(seen, box, blueprint.Width, (ushort)((n + 1) * 2 + (own == view ? 1 : 0)), depth, what);
                    }
                }
        }
    }

    /// <summary>A point as seen from one side: across and up as shares of the view, and how near it is.</summary>
    private static (double U, double V, double Depth) See(PaintMap.Area view, Vec3 p, PaintSheet sheet, double lift)
    {
        double along = (p.Z - sheet.Middle) / sheet.Length, up = (p.Y - sheet.Low - lift) / sheet.Height, across = p.X / sheet.Width;
        return view switch
        {
            PaintMap.Area.Left => (0.5 - along, up, p.X),
            PaintMap.Area.Right => (0.5 + along, up, -p.X),
            PaintMap.Area.Top => (0.5 + along, 0.5 + across, up * sheet.Height),
            PaintMap.Area.Front => (0.5 + across, up, p.Z),
            _ => (0.5 - across, up, -p.Z),
        };
    }

    private static void Draw(Vec3[] corners, Box box, int width, ushort id, float[] depth, ushort[] what)
    {
        var (a, b, c) = (corners[0], corners[1], corners[2]);
        double size = (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);
        if (size > -1e-3) return; // seen from behind, or edge on
        double right = Math.Max(a.X, Math.Max(b.X, c.X)), bottom = Math.Max(a.Y, Math.Max(b.Y, c.Y));
        int first = Math.Max(box.X, (int)Math.Ceiling(Math.Min(a.X, Math.Min(b.X, c.X)) - 0.5)), top = Math.Max(box.Y, (int)Math.Ceiling(Math.Min(a.Y, Math.Min(b.Y, c.Y)) - 0.5));
        for (int y = top; y < box.Y + box.Height && y + 0.5 <= bottom; y++)
            for (int x = first; x < box.X + box.Width && x + 0.5 <= right; x++)
            {
                double px = x + 0.5, py = y + 0.5;
                double s = ((b.X - px) * (c.Y - py) - (b.Y - py) * (c.X - px)) / size, t = ((c.X - px) * (a.Y - py) - (c.Y - py) * (a.X - px)) / size, k = 1 - s - t;
                if (s < -1e-6 || t < -1e-6 || k < -1e-6) continue;
                double z = s * a.Z + t * b.Z + k * c.Z;
                int i = y * width + x;
                if (z > depth[i]) (depth[i], what[i]) = ((float)z, id);
            }
    }
}
