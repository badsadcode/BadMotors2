namespace BadMotors.Core;

/// <summary>A corrugated steel box, hollow, with two doors at the back. `z` is its middle and `y` its underside.</summary>
internal sealed class Container(Workshop car, string parent, string name, double z, double y, double width, double height, double length)
{
    private const double Post = 0.1;
    private readonly double _back = z - length / 2, _front = z + length / 2, _half = width / 2, _top = y + height;
    private readonly bool _fine = car.Detail.Parts > 1;

    public void Build()
    {
        car.AddNode(new(name, parent, new(0, y, z)) { Part = "container" });
        double rear = _back + 0.04;
        car.AddSpace(new(name, new(0, y + 0.1, (rear + _front) / 2), width - 0.06, height - 0.15, _front - rear));
        Frame();
        foreach (int side in Workshop.BothSides) Sheet(_back + Post, _front - Post, (t, depth, high) => new(side * (_half - depth), high ? _top - 0.08 : y + 0.14, t), new(-side, 0, 0));
        Sheet(-_half + Post, _half - Post, (t, depth, high) => new(t, high ? _top - 0.08 : y + 0.14, _front - depth), -Vec3.Ahead);
        Sheet(_back + 0.06, _front - 0.06, (t, depth, high) => new(high ? _half - 0.05 : -_half + 0.05, _top - depth, t), -Vec3.Up);
        foreach (int side in Workshop.BothSides) Door(side);
    }

    private void Slab(string part, (double, double) x, (double, double) y, (double, double) z, Material material = Material.Cargo) => car.Slab(part, x, y, z, material);

    private void Frame()
    {
        foreach (int side in Workshop.BothSides)
        {
            foreach (var end in new[] { (_back, _back + Post), (_front - Post, _front) }) Slab(name, (side * (_half - Post), side * _half), (y, _top), end);
            foreach (var rail in new[] { (y, y + 0.14), (_top - 0.08, _top) }) Slab(name, (side * (_half - 0.05), side * _half), rail, (_back + Post, _front - Post));
            if (!_fine) continue;
            foreach (double e in new[] { _back, _front - 0.17 }) // the corners a crane takes hold of
                foreach (double q in new[] { y - 0.002, _top - 0.115 }) Slab(name, (side * (_half - 0.16), side * (_half + 0.004)), (q, q + 0.118), (e - 0.004, e + 0.174));
        }
        var between = (-_half + Post, _half - Post);
        Slab(name, between, (_top - 0.08, _top), (_front - 0.06, _front));
        Slab(name, between, (y, y + 0.14), (_front - 0.06, _front));
        Slab(name, between, (_top - 0.08, _top), (_back, _back + 0.06));
        Slab(name, (-_half + 0.03, _half - 0.03), (y + 0.05, y + 0.12), (_back + 0.02, _front - 0.03), Material.Wood);
    }

    /// <summary>Corrugated sheet from one place to another. `place` puts a point there, at a depth, on the lower or the upper edge.</summary>
    private void Sheet(double from, double to, Func<double, double, bool, Vec3> place, Vec3 inwards)
    {
        var mesh = car.Mesh;
        var line = new List<(double At, double Depth)>();
        if (_fine)
        {
            int waves = Math.Max(4, (int)Maths.Round((to - from) / 0.3));
            for (int i = 0; i < waves; i++)
                foreach (var (part, depth) in new[] { (0, 0), (0.3, 0.036), (0.5, 0.036), (0.8, 0) }) line.Add((from + (to - from) * (i + part) / waves, depth));
        }
        else line.Add((from, 0));
        line.Add((to, 0));

        foreach (int face in car.Detail.Parts > 0 ? Workshop.BothSides : [1]) // outside and inside
        {
            var ids = line.Select(p => (Low: mesh.Loose(place(p.At, p.Depth + (face < 0 ? 0.012 : 0.008), false)), High: mesh.Loose(place(p.At, p.Depth + (face < 0 ? 0.012 : 0.008), true)))).ToArray();
            for (int i = 0; i + 1 < ids.Length; i++)
                if (car.AddFacing([ids[i].Low, ids[i].High, ids[i + 1].High, ids[i + 1].Low], Material.Cargo, inwards * -face) is { } f) f.Part = name;
        }
    }

    private void Door(int side)
    {
        string door = car.AddNode(new($"{name}_Door_{Workshop.Letter(side)}", name, new(side * (_half - Post), y, _back + 0.03)) { Hinge = new(Vec3.Up, -side * 1.9), Part = "door" });
        double wide = _half - Post - 0.006, scale = height / 2.59;
        Slab(door, (side * 0.004, side * (wide + 0.002)), (y + 0.02, _top - 0.085), (_back + 0.01, _back + 0.05));
        if (!_fine) return;
        foreach (double q in new[] { 0.28, 0.72 })
        {
            double x = side * wide * q;
            Slab(door, (x - 0.014, x + 0.014), (y + 0.04, _top - 0.1), (_back - 0.022, _back + 0.006), Material.Mechanical);
            Slab(door, (x - 0.012, x - side * 0.2), (y + 1.05 * scale, y + 1.08 * scale), (_back - 0.034, _back - 0.02), Material.Mechanical);
        }
        foreach (double q in new[] { 0.2, 0.42, 0.64, 0.86 }) Slab(door, (side * 0.03, side * (wide - 0.02)), (y + height * q - 0.05, y + height * q + 0.02), (_back - 0.002, _back + 0.012));
    }
}
