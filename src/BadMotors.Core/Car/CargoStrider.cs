namespace BadMotors.Core;

/// <summary>A mule on four legs that carries what no wheel could follow with. It finds its own way, so nobody rides it. It trots: two legs across from each other step together.</summary>
internal sealed class CargoStrider(BodyKit kit) : FutureKit(kit)
{
    private double _hip, _ankle, _thigh, _shin, _legs;
    private string _hull = "";

    public Drawn Draw()
    {
        (_hip, _ankle, _thigh, _shin) = (2.0 * H, 0.26 * H, 0.98 * H, 1.06 * H);
        _legs = Math.Min(1.3 * B, Half - 0.24 * U);
        var sway = MakeStride(Bob);
        _hull = Kit.AddNode(new("Hull", Body, new(0, _hip, 0)) { Part = "hull", Joint = Range(sway, Vec3.Up, 0.02) with { Slides = true }, Stride = sway });
        DrawHull();
        foreach (var (side, letter) in Sides)
            foreach (var (id, z, beat) in new[] { ('F', 1.3, 0.0), ('R', -1.4, 0.5) }) DrawLeg(side, $"{id}{letter}", z * S, side > 0 ? beat : beat + 0.5, id == 'F' ? -1 : 1);
        DrawHead();
        DrawBack();
        return new(new("legs", Maths.Round(26 * D.Length * D.Width * D.Height / 50) * 50) { Gauge = Maths.Fixed(2 * _legs, 3) });
    }

    private double Bob(double t) => 0.025 * H * Math.Cos(t * Math.PI * 4 + 0.4);

    private void DrawHull()
    {
        HalfSection[] hull =
        [
            Half2(2.0, Hull, 1.9, 2.4, (0.38, 1.9), (0.52, 2.05), (0.44, 2.4)),
            Half2(1.5, Hull, 1.68, 2.52, (0.55, 1.68), (0.8, 2.0), (0.68, 2.52)),
            Half2(-1.6, Hull, 1.68, 2.52, (0.55, 1.68), (0.8, 2.0), (0.68, 2.52)),
            Half2(-2.15, Hull, 1.85, 2.42, (0.42, 1.85), (0.6, 2.05), (0.5, 2.42)),
        ];
        Skin(_hull, hull, (_, j) => j < 2 ? Material.Paint2 : Material.Paint, crease: 18);
        foreach (var (side, letter) in Sides) Lamp($"Taillight_{letter}", _hull, At(side * 0.34 * Hull, 2.2, -2.14), 0.06 * U, -1, Material.LightTail);
        if (!Near) return;
        foreach (int side in CarBuild.BothSides) Nozzle(_hull, At(side * 0.2 * Hull, 2.0, -2.1), 0.09 * U, 0.14 * S);
        if (!Detailed) return;
        foreach (int side in CarBuild.BothSides)
        {
            Kit.Box(_hull, At(side * 0.78 * Hull, 2.12, -0.05), 0.08, 0.36 * H, 1.3 * S, Material.Trim, 0.03);
            foreach (double q in BodyKit.Spread(-0.55, 0.45, 6)) Kit.Box(_hull, At(side * 0.8 * Hull, 2.12, q), 0.1, 0.28 * H, 0.07 * S, Material.Paint2);
            Kit.Tube(_hull, [At(side * 0.62 * Hull, 1.78, 1.2), At(side * 0.66 * Hull, 1.74, 0), At(side * 0.62 * Hull, 1.78, -1.2)], 0.035 * U, Material.Mechanical, 6);
        }
    }

    // ---------------------------------------------------------------- legs

    private void DrawLeg(int side, string id, double z, double beat, int bend)
    {
        double x = side * _legs, step = 0.42 * S, lift = 0.3 * H, u = U;
        var rest = Reach(new(z, _hip), new(z, _ankle), _thigh, _shin, bend);
        Limb Now(double t)
        {
            var (ahead, high) = Foot(t + beat);
            return Reach(new(z, _hip + Bob(t)), new(z + ahead * step, _ankle + high * lift), _thigh, _shin, bend);
        }
        string Joined(string name, string parent, Side pivot, string part, Stride stride) => Kit.AddNode(new($"{name}_{id}", parent, pivot.At(x)) { Part = part, Joint = Range(stride, Vec3.Right), Stride = stride });
        Side hip = new(z, _hip), knee = rest.Knee, ankle = new(z, _ankle);
        string thigh = Joined("Thigh", _hull, hip, "leg", MakeStride(t => Short(Now(t).Upper - rest.Upper)));
        string shin = Joined("Shin", thigh, knee, "leg", MakeStride(t => Short(Now(t).Lower - Now(t).Upper - (rest.Lower - rest.Upper))));
        string foot = Joined("Foot", shin, ankle, "foot", MakeStride(t => -Short(Now(t).Lower - rest.Lower)));

        Kit.Tube(_hull, [hip.At(side * 0.5 * B * Hull), hip.At(x - side * 0.1 * u)], 0.17 * u, Material.Mechanical, 14);
        Limb2(thigh, hip, knee, x, [(-0.12, 0.14), (0.1, 0.21), (0.6, 0.17), (1.05, 0.1)], 0.12 * u, Material.Paint);
        Limb2(shin, knee, ankle, x, [(-0.08, 0.08), (0.12, 0.14), (0.5, 0.11), (1, 0.06)], 0.085 * u, Material.Paint2);
        Kit.Pin(thigh, hip, 0.17 * u, 0.17 * u, x: x);
        Kit.Pin(shin, knee, 0.14 * u, 0.11 * u, x: x);
        Kit.Tube(foot, [ankle.At(x), new(x, 0.12 * H, z)], [0.07 * u, 0.1 * u], Material.Mechanical, 10);
        Kit.Tube(foot, [new(x, 0.13 * H, z), new(x, 0.06, z), new(x, 0, z)], [0.13 * u, 0.24 * u, 0.24 * u], Material.Rubber, 14);
        if (!Near) return;
        Limb2(thigh, hip, knee, x + side * 0.13 * u, [(0.18, 0.13), (0.62, 0.1)], 0.02 * u, Material.Paint2);
        Vec3 Behind(double along, double off) => new(x, Maths.Lerp(knee.Y, ankle.Y, along), Maths.Lerp(knee.Z, ankle.Z, along) + off * bend * u);
        Kit.Tube(shin, [Behind(0.12, 0.13), Behind(0.8, 0.1)], [0.032 * u, 0.02 * u], Material.Chrome, 7);
    }

    /// <summary>A beam along the line of a limb, given as shares of its length and half its thickness there.</summary>
    private void Limb2(string part, Side from, Side to, double x, (double Along, double Thick)[] shape, double halfWidth, Material material)
    {
        double length = Maths.Hypot(to.Z - from.Z, to.Y - from.Y);
        Side along = new((to.Z - from.Z) / length, (to.Y - from.Y) / length), across = new(-along.Y, along.Z);
        Kit.Beam(part, [.. shape.Select(s => new BeamStation(Go(from, along, s.Along * length, across, s.Thick * U), Go(from, along, s.Along * length, across, -s.Thick * U), halfWidth))], material, x);
    }

    // ---------------------------------------------------------------- head and back

    /// <summary>A head with one wide eye that looks where to tread.</summary>
    private void DrawHead()
    {
        var neck = At(0, 2.4, 1.85);
        string head = Kit.AddNode(new("Turret", _hull, neck) { Part = "turret", Joint = new(Vec3.Up, -1.2, 1.2), Cycle = [0, 0.5, 0.5, 0, -0.5, -0.5, 0.2, 0] });
        Kit.Tube(_hull, [At(0, 2.2, 1.75), neck], 0.13 * U, Material.Mechanical, 12);
        Vec3 On(double x, double y, double z) => neck + new Vec3(x, y, z) * U;
        Kit.Box(head, On(0, 0.2, 0.12), 0.66 * U, 0.36 * U, 0.62 * U, Material.Paint, 0.09 * U);
        Kit.Box(head, On(0, 0.22, 0.41), 0.5 * U, 0.14 * U, 0.08 * U, Material.Trim, 0.02);
        Kit.Box(head, On(0, 0.22, 0.45), 0.42 * U, 0.06 * U, 0.03, Material.LightGlow);
        foreach (var (side, letter) in Sides) Lamp($"Headlight_{letter}", head, On(side * 0.24, 0.06, 0.42), 0.05 * U, 1);
        if (HasGuns) foreach (int side in CarBuild.BothSides)
        {
            Kit.Box(head, On(side * 0.44, 0.2, 0.05), 0.2 * U, 0.2 * U, 0.44 * U, Material.Paint2, 0.04);
            LongGun(head, On(side * 0.44, 0.2, 0.2), 0.75 * U, 0.03 * U);
        }
        if (Near) Aerial(head, On(-0.24, 0.36, -0.05), 0.5);
    }

    /// <summary>A rack with whatever it has to carry. Rockets go on its corners.</summary>
    private void DrawBack()
    {
        double floor = 2.58, w = 0.98;
        Kit.Box(_hull, At(0, floor - 0.03, -0.45), 2 * w * B, 0.08, 2.9 * S, Material.Mechanical, 0.02);
        foreach (int side in CarBuild.BothSides)
        {
            Kit.Tube(_hull, [At(side * w, floor, 0.95), At(side * w, floor + 0.32, 0.9), At(side * w, floor + 0.32, -1.8), At(side * w, floor, -1.85)], 0.03 * U, Material.Paint2, 7);
            if (Near) foreach (double z in new[] { 0.2, -0.45, -1.1 }) Kit.Tube(_hull, [At(side * w, floor, z), At(side * w, floor + 0.32, z)], 0.022 * U, Material.Paint2, 6);
            if (HasRockets) RocketPod(_hull, At(side * 1.22, floor + 0.2, 0.5), 0.36 * U);
        }
        double room = Math.Max(0.4, 1.15 * H);
        Load(_hull, At(0, floor + 0.01, -0.45), 1.8 * B, room, 2.6 * S);
        Kit.AddSpace(new(_hull, At(0, floor + 0.01, -0.45), 1.8 * B, room, 2.6 * S) { Open = true });
        if (Detailed) Aerial(_hull, At(0.6, 2.45, -1.9), 1.0);
    }
}
