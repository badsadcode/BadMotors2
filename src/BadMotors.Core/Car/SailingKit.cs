namespace BadMotors.Core;

/// <summary>A sail: `u` goes from -1 to 1 across it, `v` from 0 at its foot to 1 at its head.</summary>
internal delegate Vec3 Sail(double u, double v);

/// <summary>A surface to paint an emblem on, `off` metres in front of it.</summary>
internal delegate Vec3 EmblemPlace(double x, double y, double off);

/// <summary>Cloth and rope. Everything is a closed solid, cloth too: a sail is seen from both sides.</summary>
internal abstract class SailingKit(BodyKit kit) : ShipKit(kit)
{
    /// <summary>What a flag does in the wind.</summary>
    protected static readonly double[] Flutter = [0, 0.2, -0.15, 0.25, 0, -0.25, 0.15, -0.2];
    protected static readonly Joint Flagpole = new(Vec3.Up, -0.6, 0.6);

    // ---------------------------------------------------------------- cloth

    /// <summary>A thin closed skin over a grid of points, given as rows from the bottom up.</summary>
    protected void Sheet(string part, Vec3[][] rows, double thickness, Material material, double crease = 50)
    {
        var mesh = Kit.Car.Mesh;
        int n = rows.Length, m = rows[0].Length;
        Vec3 At(int j, int i) => rows[Math.Clamp(j, 0, n - 1)][Math.Clamp(i, 0, m - 1)];
        int[][] Face(int side) => [.. rows.Select((row, j) => row.Select((p, i) => mesh.Loose(p + Vec3.Cross(At(j, i + 1) - At(j, i - 1), At(j + 1, i) - At(j - 1, i)).Unit() * (side * thickness / 2))).ToArray())];
        var (a, b) = (Face(1), Face(-1));
        var faces = new List<Face>();
        void Put(params int[] corners)
        {
            if (mesh.Add(corners, material, FaceTag.Plain) is { } f) faces.Add(f);
        }

        for (int j = 0; j + 1 < n; j++)
            for (int i = 0; i + 1 < m; i++)
            {
                Put(a[j][i], a[j][i + 1], a[j + 1][i + 1], a[j + 1][i]);
                Put(b[j][i], b[j + 1][i], b[j + 1][i + 1], b[j][i + 1]);
            }
        for (int i = 0; i + 1 < m; i++)
        {
            Put(a[0][i], b[0][i], b[0][i + 1], a[0][i + 1]);
            Put(a[n - 1][i], a[n - 1][i + 1], b[n - 1][i + 1], b[n - 1][i]);
        }
        for (int j = 0; j + 1 < n; j++)
        {
            Put(a[j][0], a[j + 1][0], b[j + 1][0], b[j][0]);
            Put(a[j][m - 1], b[j][m - 1], b[j + 1][m - 1], a[j + 1][m - 1]);
        }
        mesh.Shade(faces, crease);
        Kit.Claim(faces, part);
    }

    /// <summary>Cloth with one side, laid on another: paint that needs no texture.</summary>
    /// <param name="out_">The way it faces.</param>
    protected void Decal(string part, Vec3[][] rows, Vec3 out_, Material material, double crease = 60)
    {
        var mesh = Kit.Car.Mesh;
        int[][] id = [.. rows.Select(row => row.Select(mesh.Loose).ToArray())];
        var faces = new List<Face>();
        for (int j = 0; j + 1 < rows.Length; j++)
            for (int i = 0; i + 1 < rows[0].Length; i++)
            {
                if (mesh.Add([id[j][i], id[j][i + 1], id[j + 1][i + 1], id[j + 1][i]], material, FaceTag.Plain) is not { } f) continue;
                if (Vec3.Dot(mesh.AreaNormal(f), out_) < 0) f.Flip();
                faces.Add(f);
            }
        mesh.Shade(faces, crease);
        Kit.Claim(faces, part);
    }

    /// <summary>Covers a sail with cloth.</summary>
    /// <param name="cells">How many pieces across and up, if the level of detail shouldn't decide.</param>
    protected void Cloth(string part, Sail sail, Material material = Material.Sailcloth, (int Across, int Up)? cells = null)
    {
        var (m, n) = cells ?? Kit.Car.ByDetail((4, 3), (5, 3), (6, 5));
        Sheet(part, [.. Enumerable.Range(0, n + 1).Select(j => Enumerable.Range(0, m + 1).Select(i => sail((double)i / m * 2 - 1, (double)j / n)).ToArray())], 0.03, material);
    }

    /// <summary>A square sail.</summary>
    /// <param name="half">Half its width at the foot and at the head.</param>
    /// <param name="belly">How far the wind pushes it forward.</param>
    protected static Sail Square((double Foot, double Head) half, (double Foot, double Head) y, double z, double belly) => (u, v) => new(
        u * Maths.Lerp(half.Foot, half.Head, v),
        Maths.Lerp(y.Foot + 0.07 * (y.Head - y.Foot) * (1 - u * u), y.Head, v),
        z + belly * (1 - 0.72 * u * u) * Math.Sin(Math.PI * 0.66 * (1 - v)));

    /// <summary>A sail between corners: tack and clew at its foot, throat and peak at its head, which for a jib are nearly one point. Its belly goes to the side.</summary>
    protected static Sail Spanned(Vec3 tack, Vec3 clew, Vec3 peak, Vec3 throat, double belly) => (u, v) =>
    {
        double q = (u + 1) / 2;
        var p = Vec3.Mix(Vec3.Mix(tack, clew, q), Vec3.Mix(throat, peak, q), v);
        return p with { X = p.X + belly * Math.Sin(Math.PI * q) * Math.Sin(Math.PI * (0.18 + 0.72 * (1 - v))) };
    };

    // ---------------------------------------------------------------- ropes and spars

    /// <summary>Ropes from a point on the mast down to the ship's side, with rungs to climb.</summary>
    /// <param name="feet">From the front to the back.</param>
    protected void Shrouds(Vec3 head, Vec3[] feet, int rungs)
    {
        if (!Near) return;
        foreach (var foot in feet) Kit.Tube(Body, [foot, head], 0.028, Material.Rope, 3);
        if (!Fine) return;
        for (int i = 1; i <= rungs; i++)
        {
            double f = (double)i / (rungs + 1) * 0.92;
            Kit.Tube(Body, [Vec3.Mix(feet[0], head, f), Vec3.Mix(feet[^1], head, f)], 0.016, Material.Rope, 3);
        }
    }

    /// <summary>A yard with its sail, that turns about the mast.</summary>
    /// <param name="half">Half its length.</param>
    /// <param name="cells">The sail's own grid, if stripes have to meet it.</param>
    /// <returns>The name of its node.</returns>
    protected string Yard(string name, double y, double z, double half, Sail sail, (int, int)? cells = null)
    {
        string yard = Kit.AddNode(new(name, Body, new(0, y, z)) { Part = "yard", Joint = new(Vec3.Up, -0.35, 0.35), Cycle = HelmBeats(0.22) });
        double r = 0.055 + half * 0.013, front = z + 0.3;
        Kit.Tube(yard, [new(-half, y, front), new(-half * 0.5, y, front), new(half * 0.5, y, front), new(half, y, front)], [r * 0.5, r, r, r * 0.5], Material.Wood, Kit.Car.ByDetail(5, 6, 8));
        Cloth(yard, sail, cells: cells);
        if (Fine)
            foreach (double u in new[] { -0.7, 0, 0.7 })
            {
                double x = sail(u, 1).X;
                Kit.Tube(yard, [new(x, y - r * 1.25, front), new(x, y + r * 1.25, front)], r * 1.35, Material.Rope, 5);
            }
        return yard;
    }

    // ---------------------------------------------------------------- the studio's own colours

    /// <summary>A skull over two crossed spanners, two units high.</summary>
    protected void Emblem(string part, EmblemPlace at, Material bone, Material dark, params int[] sides)
    {
        if (!Near) return;
        foreach (int side in sides)
        {
            var out_ = at(0, 0, side) - at(0, 0, 0);
            foreach (int m in CarBuild.BothSides) DrawSpanner(part, at, side, m, out_, bone);

            // Each row is a height with where it begins and ends.
            void Patch((double Y, double A, double B)[] rows, Material material, int n, double off) =>
                Decal(part, [.. rows.Select(r => Enumerable.Range(0, n + 1).Select(i => at(Maths.Lerp(r.A, r.B, (double)i / n), r.Y, side * off)).ToArray())], out_, material);
            (double Y, double Half)[] skull = [(-0.42, 0.2), (-0.36, 0.27), (-0.12, 0.3), (-0.04, 0.44), (0.14, 0.58), (0.4, 0.62), (0.66, 0.54), (0.84, 0.36), (0.93, 0.14)];
            Patch([.. skull.Select(r => (r.Y, -r.Half, r.Half))], bone, Fine ? 6 : 4, 0.042);
            foreach (int m in CarBuild.BothSides) Patch([(0.08, m * 0.17, m * 0.27), (0.15, m * 0.1, m * 0.4), (0.28, m * 0.1, m * 0.43), (0.36, m * 0.2, m * 0.36)], dark, 2, 0.056); // eyes
            Patch([(-0.08, -0.1, 0.1), (0.08, -0.02, 0.02)], dark, 1, 0.056); // nose
            if (Fine) foreach (double x in new[] { -0.13, 0, 0.13 }) Patch([(-0.4, x - 0.018, x + 0.018), (-0.2, x - 0.018, x + 0.018)], dark, 1, 0.056); // teeth
        }
    }

    /// <summary>A shaft, and at each end a jaw of two prongs.</summary>
    private void DrawSpanner(string part, EmblemPlace at, int side, int m, Vec3 out_, Material bone)
    {
        double angle = 0.62 * m, c = Math.Cos(angle), s = Math.Sin(angle);
        void Strip(double off, params (double Along, double A, double B)[] rows) =>
            Decal(part, [.. rows.Select(r => new[] { r.A, r.B }.Select(w => at(r.Along * c + w * -s, -0.45 + r.Along * s + w * c, side * off)).ToArray())], out_, bone);

        int n = Fine ? 6 : 4;
        Strip(0.026 + 0.004 * m, [.. Enumerable.Range(0, n + 1).Select(i => (Maths.Lerp(-0.85, 0.85, (double)i / n), -0.075, 0.075))]);
        foreach (int e in CarBuild.BothSides)
        {
            Strip(0.028 + 0.004 * m, (e * 0.8, -0.1, 0.1), (e * 0.9, -0.2, 0.2), (e * 0.98, -0.2, 0.2));
            foreach (int w in CarBuild.BothSides) Strip(0.028 + 0.004 * m, (e * 0.98, w * 0.09, w * 0.2), (e * 1.14, w * 0.1, w * 0.17));
        }
    }
}
