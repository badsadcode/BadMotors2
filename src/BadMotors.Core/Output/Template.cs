namespace BadMotors.Core;

/// <summary>
/// The flat paint template of a car: both flanks, the top, the nose and the tail each have their own area of one square texture.
/// A picture painted on it fits every car, because the areas are always in the same place.
/// </summary>
internal sealed class Template(Mesh mesh, CarDesign design)
{
    private const int Size = 512; // of the depth maps

    public enum View { Left, Right, Top, Front, Rear }

    public readonly record struct Place(Vec3 FlatNormal, View View);

    private readonly double _length = design.Length + 0.3, _width = design.Width + 0.3, _height = design.Height + 0.1;
    private readonly Dictionary<Face, Place> _places = [];
    private readonly HashSet<Face> _hidden = [];

    /// <summary>From which side a face is painted.</summary>
    public Place PlaceOf(Face f)
    {
        if (_places.TryGetValue(f, out var known)) return known;
        var n = mesh.FlatNormal(f);
        bool left = f.Tag.Side != 0 ? f.Tag.Side > 0 : n.X > 0;
        var chart = f.Tag.Chart;
        if (chart is Chart.None or Chart.Under or Chart.Other)
            chart = Math.Abs(n.X) > 0.7 ? Chart.Side : Math.Abs(n.Y) > 0.6 ? Chart.Top : n.Z > 0 ? Chart.Front : Chart.Rear;
        var view = chart switch { Chart.Side => left ? View.Left : View.Right, Chart.Top => View.Top, Chart.Front => View.Front, _ => View.Rear };
        return _places[f] = new(n, view);
    }

    /// <summary>Where a point of a face lies on the template. Hidden faces share a narrow strip, so nothing painted on the car shows up on them.</summary>
    public (double U, double V) Uv(Vec3 p, View view, bool hidden)
    {
        double x = p.X / _width + 0.5, y = p.Y / _height, z = p.Z / _length + 0.5;
        if (hidden) return (view is View.Front or View.Rear ? x : z, 0.627 + y * 0.016);
        return view switch
        {
            View.Left => (1 - z, 0.02 + y * 0.29),
            View.Right => (z, 0.33 + y * 0.29),
            View.Top => (z * 0.72, 0.65 + x * 0.34),
            View.Front => (0.74 + x * 0.25, 0.83 + y * 0.16),
            _ => (0.74 + (1 - x) * 0.25, 0.65 + y * 0.16),
        };
    }

    public bool IsHidden(Face f) => _hidden.Contains(f);

    /// <summary>Finds the painted faces that lie behind others in their view, by drawing them all into a depth map.</summary>
    public void FindHidden()
    {
        var nearest = new float[Size * Size];
        Array.Fill(nearest, float.NegativeInfinity);
        var middles = new List<(Face Face, Vec3 Middle)>();
        foreach (var f in mesh.Faces.Where(f => f.Material is Material.Paint or Material.Paint2))
        {
            var view = PlaceOf(f).View;
            Vec3[] q = [.. f.Corners.Select(v =>
            {
                var p = mesh.Points[v];
                var (u, w) = Uv(p, view, false);
                return new Vec3(u * Size, w * Size, view switch { View.Left => p.X, View.Right => -p.X, View.Top => p.Y, View.Front => p.Z, _ => -p.Z });
            })];
            for (int i = 1; i + 1 < q.Length; i++)
            {
                double area = Turn(q[0], q[i], q[i + 1]);
                if (Math.Abs(area) < 1e-4) continue;
                middles.Add((f, new((q[0].X + q[i].X + q[i + 1].X) / 3, (q[0].Y + q[i].Y + q[i + 1].Y) / 3, (q[0].Z + q[i].Z + q[i + 1].Z) / 3)));
                Draw(nearest, q[0], q[i], q[i + 1], area);
            }
        }
        foreach (var (f, m) in middles)
        {
            int at = (int)Math.Floor(m.Y) * Size + (int)Math.Floor(m.X);
            if (at >= 0 && at < nearest.Length && nearest[at] > m.Z + 0.06) _hidden.Add(f);
        }
    }

    private static double Turn(Vec3 a, Vec3 b, Vec3 c) => (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);

    private static void Draw(float[] nearest, Vec3 a, Vec3 b, Vec3 c, double area)
    {
        static int First(double p, double q, double r) => (int)Math.Max(0, Math.Ceiling(Math.Min(p, Math.Min(q, r)) - 0.5));
        double right = Math.Max(a.X, Math.Max(b.X, c.X)), top = Math.Max(a.Y, Math.Max(b.Y, c.Y));
        for (int y = First(a.Y, b.Y, c.Y); y + 0.5 <= top && y < Size; y++)
            for (int x = First(a.X, b.X, c.X); x + 0.5 <= right && x < Size; x++)
            {
                double px = x + 0.5, py = y + 0.5;
                double s = ((b.X - px) * (c.Y - py) - (b.Y - py) * (c.X - px)) / area, t = ((c.X - px) * (a.Y - py) - (c.Y - py) * (a.X - px)) / area, k = 1 - s - t;
                if (s < 0 || t < 0 || k < 0) continue;
                double depth = s * a.Z + t * b.Z + k * c.Z;
                if (depth > nearest[y * Size + x]) nearest[y * Size + x] = (float)depth;
            }
    }
}
