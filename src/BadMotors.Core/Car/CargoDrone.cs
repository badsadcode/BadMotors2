namespace BadMotors.Core;

/// <summary>A drone that delivers: fans on arms, a camera for a face, and a crate in its claws. Nobody's on board.</summary>
internal sealed class CargoDrone(BodyKit kit) : FutureKit(kit)
{
    public Drawn Draw()
    {
        double w = 0.42 * Hull;
        HalfSection[] body =
        [
            Half2(1.0, w, 0.95, 1.1, (0.5, 0.95), (0.62, 1.02), (0.45, 1.1)),
            Half2(0.6, w, 0.82, 1.28, (0.8, 0.82), (1.05, 1.0), (0.7, 1.28)),
            Half2(-0.6, w, 0.82, 1.32, (0.85, 0.82), (1.1, 1.0), (0.75, 1.32)),
            Half2(-1.05, w, 0.95, 1.18, (0.5, 0.95), (0.65, 1.04), (0.45, 1.18)),
        ];
        Skin(Body, body, (_, j) => j < 2 ? Material.Paint2 : Material.Paint, crease: 22);

        double r = 0.56 * U;
        (double Z, char Id)[] rows = D.Thrusters switch { "two" => [(0, 'M')], "six" => [(1.12, 'F'), (0, 'M'), (-1.12, 'R')], _ => [(1.08, 'F'), (-1.08, 'R')] };
        if (D.Thrusters == "six") r *= 0.9;
        foreach (var (side, letter) in Sides)
        {
            foreach (var (z, id) in rows) DrawFan(side, $"{id}{letter}", new(side * (Half - r * 1.1), 1.12 * H, z * S), r);
            DrawSkid(side);
            TailBlock(letter, Body, At(side * 0.2, 1.08, -1.05), At(side * 0.2, 1.08, -1.06));
            Lamp($"Headlight_{letter}", Body, At(side * 0.2 * Hull, 1.03, 1.0), 0.05 * U, 1);
        }
        DrawEye();
        DrawClaw();
        if (Detailed)
        {
            Vents(Body, At(0, 1.32, -0.3), 0.36 * B, 0.5 * S, 5);
            Aerial(Body, At(0.18, 1.28, -0.7), 0.35);
            Kit.Tube(Body, [At(0, 1.3, 0.3), At(0, 1.42, 0.3)], [0.09 * U, 0.06 * U], Material.LightIndicator, 10);
        }
        return new(new("air", Maths.Round(22 * D.Length * D.Width / 10) * 10) { Float = 1.5 });
    }

    private void DrawFan(int side, string id, Vec3 at, double r)
    {
        Vec3 Up(double y) => at with { Y = at.Y + y * U };
        string engine = Kit.AddNode(new($"Engine_{id}", Body, at) { Part = "engine", Joint = new(Vec3.Right, -0.35, 0.35), Cycle = [0, 0.15, 0.2, 0.2, 0.2, 0.1, -0.15, 0] });
        Kit.Strut(Body, At(side * 0.3, 1.05, at.Z / S * 0.4), at with { X = at.X - side * r * 0.96 }, 0.16 * U, 0.09 * U, Material.Paint);
        Hoop(engine, at, r, r * 0.9, 0.12 * U);
        foreach (double turn in new[] { 0.5, 2.07 })
        {
            Vec3 way = new(Math.Cos(turn) * r * 0.92, -0.06 * U, Math.Sin(turn) * r * 0.92);
            Kit.Tube(engine, [at + way, at + new Vec3(-way.X, way.Y, -way.Z)], 0.018 * U, Material.Mechanical, 5);
        }
        Kit.Tube(engine, [Up(-0.1), Up(-0.02)], r * 0.18, Material.Mechanical, 10);
        Fan(id, engine, Up(0.02), r * 0.98, Fine ? 5 : 3);
        if (Near) Kit.Tube(engine, [at + new Vec3(side * r, 0, 0), at + new Vec3(side * (r + 0.03), 0, 0)], 0.03 * U, side > 0 ? Material.LightTail : Material.LightGreen, 7);
    }

    /// <summary>A flat ring that lies level: outside, inside, and the two rims.</summary>
    private void Hoop(string part, Vec3 at, double outer, double inner, double half)
    {
        int n = Kit.Car.ByDetail(8, 14, 22);
        Vec3 On(int i, double r, double y) => at + new Vec3(Math.Sin(i * Math.PI * 2 / n) * r, y, Math.Cos(i * Math.PI * 2 / n) * r);
        var faces = new List<Face>();
        for (int i = 0; i < n; i++)
        {
            var way = On(i, 1, 0) + On(i + 1, 1, 0) - at * 2;
            void Put(Vec3 outwards, Material m, params Vec3[] corners) { if (Kit.Car.AddFacing(corners, m, outwards) is { } f) faces.Add(f); }
            Put(way, Material.Paint, On(i, outer, -half), On(i + 1, outer, -half), On(i + 1, outer, half), On(i, outer, half));
            Put(-way, Material.Trim, On(i, inner, -half), On(i + 1, inner, -half), On(i + 1, inner, half), On(i, inner, half));
            Put(Vec3.Up, Material.Paint2, On(i, inner, half), On(i + 1, inner, half), On(i + 1, outer, half), On(i, outer, half));
            Put(-Vec3.Up, Material.Trim, On(i, inner, -half), On(i + 1, inner, -half), On(i + 1, outer, -half), On(i, outer, -half));
        }
        Kit.Car.Mesh.Shade(faces, 40);
        Kit.Claim(faces, part);
    }

    private void DrawSkid(int side)
    {
        double x = 0.62;
        foreach (double z in new[] { 0.5, -0.5 }) Kit.Tube(Body, [At(side * 0.34 * Hull, 0.95, z), At(side * x, 0.03 / H + 0.02, z * 1.2)], 0.028 * U, Material.Mechanical, 7);
        Kit.Tube(Body, [At(side * x, 0.1, 1.05), At(side * x, 0.03, 0.85), At(side * x, 0.03, -0.95)], 0.03 * U, Material.Trim, 7);
    }

    /// <summary>The camera under its chin.</summary>
    private void DrawEye()
    {
        var at = At(0, 0.86, 0.82);
        string eye = Kit.AddNode(new("Turret", Body, at) { Part = "turret", Joint = new(Vec3.Up, -1.4, 1.4), Cycle = [0, 0.8, 0.8, 0, -0.8, -0.8, 0, 0] });
        Kit.Tube(eye, [at + new Vec3(0, 0.08 * U, 0), at + new Vec3(0, -0.06 * U, 0), at + new Vec3(0, -0.14 * U, 0)], [0.12 * U, 0.12 * U, 0.05 * U], Material.Trim, 14);
        Kit.Tube(eye, [at + new Vec3(0, -0.03 * U, 0.08 * U), at + new Vec3(0, -0.03 * U, 0.14 * U)], 0.055 * U, Material.LightGlow, 12);
    }

    private void DrawClaw()
    {
        if (D.Payload == "none") return;
        string cargo = Kit.AddNode(new("Cargo", Body, At(0, 0.8, 0)) { Part = "cargo" });
        Load(cargo, new(0, 0.1 * H, -0.05 * S), 0.8 * B, 0.66 * H / (D.Payload == "crates" ? 0.62 : D.Payload == "ore" ? 1 : 0.92), 1.15 * S);
        foreach (int side in CarBuild.BothSides)
            foreach (double z in new[] { 0.35, -0.45 }) Kit.Tube(Body, [At(side * 0.3, 0.88, z), At(side * 0.45, 0.72, z), At(side * 0.44, 0.35, z), At(side * 0.38, 0.28, z)], 0.022 * U, Material.Mechanical, 6);
    }
}
