namespace BadMotors.Core;

/// <summary>
/// What the vehicles of this version's own have in common. They're drawn at their usual size; <see cref="At"/> fits a point to the size that was asked for.
/// </summary>
internal abstract class FutureKit : SciFiKit
{
    /// <summary>How much longer, wider and higher than usual it is.</summary>
    protected readonly double S, B, H;
    /// <summary>For anything round: the least of the three.</summary>
    protected readonly double U;

    protected FutureKit(BodyKit kit) : base(kit)
    {
        var bones = CarType.Get(D.Type).Bones;
        double Against(string key, double now) => now / Convert.ToDouble(bones[key]);
        (S, B, H) = (Against("length", D.Length), Against("width", D.Width), Against("height", D.Height));
        U = Math.Min(S, Math.Min(B, H));
    }

    protected bool HasGuns => D.Arms is "guns" or "both";
    protected bool HasRockets => D.Arms is "rockets" or "both";
    /// <summary>True when the small things are drawn that nobody would miss from afar.</summary>
    protected bool Detailed => Near && D.Fittings == "full";
    /// <summary>The slider for the width of the hull.</summary>
    protected double Hull => D.Hull ?? 1;

    protected Vec3 At(double x, double y, double z) => new(x * B, y * H, z * S);

    /// <summary>Half a section with its middle on the belly and on the roof, `across` being an extra factor for the width.</summary>
    protected HalfSection Half2(double z, double across, double belly, double top, params (double X, double Y)[] sides) =>
        new(z * S, [new(0, belly * H, z * S), .. sides.Select(p => new Vec3(p.X * B * across, p.Y * H, z * S)), new(0, top * H, z * S)]);

    // ---------------------------------------------------------------- engines

    /// <summary>A nozzle that looks back, with a glow in it.</summary>
    protected void Nozzle(string part, Vec3 at, double radius, double length)
    {
        Vec3 Back(double share) => at with { Z = at.Z - share * length };
        Kit.Tube(part, [Back(-0.35), Back(0), Back(0.45), Back(1)], [radius * 0.7, radius * 0.78, radius * 0.86, radius], Material.Mechanical, 18);
        Kit.Tube(part, [Back(0.9), Back(1.01)], radius * 0.8, Material.LightGlow, 16);
        if (Fine) foreach (double q in new[] { 0.2, 0.55 }) Kit.Tube(part, [Back(q), Back(q + 0.09)], radius * (0.88 + q * 0.12), Material.Trim, 18);
    }

    /// <summary>A disc with a glow under it, for what floats. It tips a little to steer.</summary>
    protected string Pad(string id, Vec3 at, double radius)
    {
        Vec3 Up(double y) => at with { Y = at.Y + y };
        string pad = Kit.AddNode(new($"Pad_{id}", Body, at) { Part = "pad", Joint = new(Vec3.Right, -0.3, 0.3), Cycle = [0, 0.2, 0.2, 0, 0, -0.16, -0.16, 0] });
        Kit.Tube(pad, [Up(-0.1 * U), Up(-0.04 * U), Up(0.1 * U)], [radius * 0.92, radius, radius * 0.74], Material.Trim, 18);
        Kit.Tube(pad, [Up(-0.115 * U), Up(-0.09 * U)], radius * 0.78, Material.LightGlow, 18);
        if (Near) Kit.Tube(pad, [Up(-0.02 * U), Up(0.01 * U)], radius * 0.99, Material.LightGlow, 18);
        return pad;
    }

    /// <summary>A fan in a ring, looking up.</summary>
    protected void Fan(string id, string parent, Vec3 at, double radius, int blades)
    {
        Vec3 Up(double y) => at with { Y = at.Y + y };
        string fan = Kit.AddNode(new($"Fan_{id}", parent, at) { Part = "fan", Spin = Vec3.Up, Run = 11 });
        Kit.Tube(fan, [Up(-0.04), Up(0.05), Up(0.09)], [radius * 0.2, radius * 0.17, radius * 0.04], Material.Rim, 10);
        if (!Near) return;
        for (int i = 0; i < blades; i++)
        {
            double a = (double)i / blades * Math.PI * 2, c = Math.Cos(a), s = Math.Sin(a);
            Kit.Box(fan, new(at.X + s * radius * 0.52, at.Y, at.Z + c * radius * 0.52), radius * 0.2, 0.015, radius * 0.78, Material.Mechanical, frame: new(new(c * 0.88, 0.47, -s * 0.88), new(-c * 0.47, 0.88, s * 0.47), new(s, 0, c)));
        }
    }

    // ---------------------------------------------------------------- cockpit

    /// <summary>Lines the hole for a cockpit in the top of a skin: a floor with walls up to the rim.</summary>
    /// <param name="skin">Its sections. Their last points but one are the rim.</param>
    /// <param name="front">The first section of the hole, `back` the last.</param>
    protected void Tub(HalfSection[] skin, int front, int back, double floor)
    {
        var mesh = Kit.Car.Mesh;
        Vec3[] left = [.. skin[front..(back + 1)].Select(s => s.Points[^2])], rim = [.. left, .. left.Reverse().Select(p => p.OnSide(-1))];
        int[] top = [.. rim.Select(mesh.Loose)], foot = [.. rim.Select(p => mesh.Loose(new(p.X * 0.9, floor, p.Z)))];
        var middle = rim.Aggregate(Vec3.Zero, (q, p) => q + p) * (1.0 / rim.Length);
        var faces = new List<Face>();
        void Put(params int[] corners)
        {
            var centre = corners.Aggregate(Vec3.Zero, (q, v) => q + mesh.Points[v]) * (1.0 / corners.Length);
            if (Kit.Car.AddFacing(corners, Material.Interior, middle - centre) is { } f) faces.Add(f);
        }
        for (int i = 0; i < top.Length; i++)
        {
            int j = (i + 1) % top.Length;
            Put(top[i], top[j], foot[j], foot[i]);
        }
        Put(foot);
        Kit.Claim(faces, Body);
    }

    // ---------------------------------------------------------------- weapons

    /// <summary>A cluster of rockets in a box, looking ahead.</summary>
    protected void RocketPod(string part, Vec3 at, double size)
    {
        Kit.Box(part, at, size, size * 0.8, size * 2.2, Material.Paint2, size * 0.1);
        foreach (double x in new[] { -0.24, 0.24 })
            foreach (double y in new[] { -0.19, 0.19 })
            {
                Vec3 Ahead(double z) => at + new Vec3(x * size, y * size, z * size);
                Kit.Tube(part, [Ahead(1.0), Ahead(1.12)], size * 0.16, Material.Trim, 10);
                Kit.Tube(part, [Ahead(1.1), Ahead(1.16), Ahead(1.3)], [size * 0.11, size * 0.11, size * 0.02], Material.LightTail, 8);
            }
    }

    /// <summary>A gun that lies along the vehicle, with a sleeve and a muzzle.</summary>
    protected void LongGun(string part, Vec3 at, double length, double radius)
    {
        Vec3 Ahead(double share) => at with { Z = at.Z + share * length };
        Kit.Tube(part, [Ahead(0), Ahead(0.3), Ahead(0.32), Ahead(0.86), Ahead(0.87), Ahead(1)], [radius * 1.7, radius * 1.7, radius, radius * 0.8, radius * 1.25, radius * 1.25], Material.Mechanical, 10);
        Kit.Tube(part, [Ahead(0.98), Ahead(1.005)], radius * 0.7, Material.Underbody, 8);
    }

    // ---------------------------------------------------------------- wheels, legs and cargo

    /// <summary>A fat tyre with cleats round a plain rim.</summary>
    protected string FatWheel(string id, int side, Vec3 hub, double radius, double width, int axle, double steer)
    {
        string wheel = Kit.AddNode(new($"Wheel_{id}", Body, hub) { Part = "wheel", Wheel = new(Maths.Fixed(radius, 3), Maths.Fixed(width, 3), side, axle, steer), Run = 1.4 });
        Vec3 Out(double share) => hub with { X = hub.X + side * share * width };
        Kit.Tube(wheel, [Out(-0.5), Out(-0.36), Out(0.36), Out(0.5)], [radius * 0.84, radius * 0.96, radius * 0.96, radius * 0.84], Material.Rubber, 24);
        Kit.Tube(wheel, [Out(0.45), Out(0.52)], radius * 0.62, Material.Paint2, 20);
        Kit.Tube(wheel, [Out(0.5), Out(0.56), Out(0.62)], [radius * 0.34, radius * 0.3, radius * 0.16], Material.Rim, 14);
        if (!Near) return wheel;
        int cleats = Fine ? 18 : 9;
        for (int i = 0; i < cleats; i++)
        {
            double a = (double)i / cleats * Math.PI * 2, c = Math.Cos(a), s = Math.Sin(a);
            Kit.Box(wheel, new(hub.X, hub.Y + c * radius * 0.965, hub.Z + s * radius * 0.965), width * 0.8, radius * 0.07, radius * 0.13, Material.Rubber, frame: new(Vec3.Right, new(0, c, s), new(0, -s, c)));
        }
        if (Fine)
            for (int i = 0; i < 8; i++)
            {
                double a = i / 8.0 * Math.PI * 2;
                Vec3 Bolt(double share) => Out(share) + new Vec3(0, Math.Cos(a) * radius * 0.48, Math.Sin(a) * radius * 0.48);
                Kit.Tube(wheel, [Bolt(0.5), Bolt(0.56)], radius * 0.04, Material.Mechanical, 6);
            }
        return wheel;
    }

    /// <summary>A leg to land on. It draws in when the vehicle flies.</summary>
    /// <param name="at">Where it comes out of the hull.</param>
    protected void LandingLeg(string id, Vec3 at, double foot)
    {
        double up = Maths.Fixed(at.Y * 0.62, 3);
        string leg = Kit.AddNode(new($"Leg_{id}", Body, at) { Part = "gear", Joint = new(Vec3.Up, 0, up, true), Cycle = [0, 0, up, up, up, up, 0, 0] });
        Kit.Tube(leg, [at, at with { Y = 0.1 }], [foot * 0.24, foot * 0.17], Material.Chrome, 9);
        Kit.Box(leg, at with { Y = 0.06 }, foot, 0.12, foot * 1.5, Material.Mechanical, 0.03);
        Kit.Tube(Body, [at with { Y = at.Y + foot * 0.4 }, at with { Y = at.Y - foot * 0.2 }], foot * 0.36, Material.Trim, 10);
    }

    /// <summary>Fills a box-shaped place with whatever the recipe has on board.</summary>
    /// <param name="floor">The middle of its floor.</param>
    protected void Load(string part, Vec3 floor, double width, double height, double length)
    {
        switch (D.Payload)
        {
            case "crates":
                int rows = Math.Max(1, (int)Maths.Round(length / Math.Max(0.6, height * 1.1)));
                double deep = length / rows;
                for (int i = 0; i < rows; i++)
                    foreach (int side in CarBuild.BothSides)
                    {
                        double tall = height * ((i + (side > 0 ? 0 : 1)) % 2 == 0 ? 0.62 : 0.45), z = floor.Z - length / 2 + (i + 0.5) * deep;
                        Crate(part, new(floor.X + side * width * 0.25, floor.Y + tall / 2, z), width * 0.46, tall, deep * 0.88, (i + (side > 0 ? 0 : 1)) % 2 == 0 ? Material.Cargo : Material.BoxGrey);
                    }
                break;
            case "tanks":
                double r = Math.Min(width * 0.24, height * 0.45);
                foreach (int side in CarBuild.BothSides)
                {
                    Vec3 Along(double share) => new(floor.X + side * width * 0.25, floor.Y + r * 1.05, floor.Z + share * length / 2);
                    Kit.Tube(part, [Along(-0.96), Along(-0.84), Along(0.84), Along(0.96)], [r * 0.55, r, r, r * 0.55], side > 0 ? Material.Plate : Material.Gilt, 16);
                    if (Near) foreach (double q in new[] { -0.5, 0.5 }) Kit.Tube(part, [Along(q - 0.03), Along(q + 0.03)], r * 1.04, Material.Mechanical, 16);
                }
                break;
            case "containers":
                int boxes = Math.Max(1, (int)Maths.Round(length / Math.Max(1, height * 2.1)));
                Material[] colours = [Material.BoxBlue, Material.Cargo, Material.BoxGreen];
                for (int i = 0; i < boxes; i++)
                    Crate(part, new(floor.X, floor.Y + height * 0.46, floor.Z - length / 2 + (i + 0.5) * length / boxes), width * 0.92, height * 0.92, length / boxes * 0.92, colours[i % colours.Length]);
                break;
            case "ore":
                Vec3[] Rim(double share, double y) => [new(floor.X - width / 2 * share, floor.Y + y, floor.Z - length / 2 * share), new(floor.X + width / 2 * share, floor.Y + y, floor.Z - length / 2 * share), new(floor.X + width / 2 * share, floor.Y + y, floor.Z + length / 2 * share), new(floor.X - width / 2 * share, floor.Y + y, floor.Z + length / 2 * share)];
                Prism(part, Rim(1, 0), Rim(0.96, height * 0.62), Material.Gravel);
                Prism(part, Rim(0.9, height * 0.6), Rim(0.4, height), Material.Gravel);
                break;
        }
    }

    /// <summary>A box with ribs and a lid.</summary>
    protected void Crate(string part, Vec3 centre, double width, double height, double length, Material material)
    {
        Kit.Box(part, centre, width, height, length, material, Math.Min(0.05, height * 0.06));
        if (!Near) return;
        foreach (double q in Fine ? new[] { -0.36, 0, 0.36 } : [0]) Kit.Box(part, centre with { Z = centre.Z + q * length }, width * 1.03, height * 1.02, length * 0.05, Material.Trim);
    }

    // ---------------------------------------------------------------- fittings

    /// <summary>A row of slots across, as over an engine.</summary>
    protected void Vents(string part, Vec3 centre, double width, double length, int n)
    {
        Kit.Box(part, centre, width, 0.05 * U, length, Material.Trim);
        if (Fine) foreach (double q in BodyKit.Spread(-0.5, 0.5, n)) Kit.Box(part, centre + new Vec3(0, 0.03 * U, q * length), width * 0.9, 0.05 * U, length / n * 0.4, Material.Paint2);
    }

    protected void Aerial(string part, Vec3 foot, double height) => Kit.Tube(part, [foot, foot + new Vec3(0, height, -height * 0.18)], [0.02 * U, 0.006 * U], Material.Trim, 5);

    /// <summary>A dish on a stalk that looks round for somebody to talk to.</summary>
    protected void Dish(string parent, Vec3 foot, double radius)
    {
        var at = foot + new Vec3(0, radius * 1.1, 0);
        Kit.Tube(parent, [foot, at], radius * 0.1, Material.Mechanical, 7);
        string dish = Kit.AddNode(new("Dish", parent, at) { Part = "radar", Joint = new(Vec3.Up, -1.5, 1.5), Cycle = [0, 0.5, 0.9, 0.9, 0.2, -0.6, -0.6, 0] });
        var way = new Vec3(0, 0.55, 0.83).Unit();
        Kit.Tube(dish, [at + way * (radius * -0.1), at + way * (radius * 0.08), at + way * (radius * 0.34)], [radius * 0.2, radius * 0.66, radius], Material.Plate, 18);
        Kit.Tube(dish, [at + way * (radius * 0.35), at + way * (radius * 0.36)], radius * 0.9, Material.Mechanical, 18);
        Kit.Tube(dish, [at + way * (radius * 0.3), at + way * (radius * 0.85)], [radius * 0.05, radius * 0.09], Material.Trim, 6);
    }

    /// <summary>Rungs between two rails.</summary>
    protected void Ladder(string part, Vec3 foot, Vec3 head, double width)
    {
        foreach (int side in CarBuild.BothSides) Kit.Tube(part, [foot + new Vec3(0, 0, side * width / 2), head + new Vec3(0, 0, side * width / 2)], 0.025, Material.Mechanical, 5);
        int n = Math.Max(2, (int)((head - foot).Length / 0.32));
        foreach (double q in BodyKit.Spread(0, 1, n))
        {
            var p = Vec3.Mix(foot, head, q);
            Kit.Tube(part, [p + new Vec3(0, 0, -width / 2), p + new Vec3(0, 0, width / 2)], 0.02, Material.Mechanical, 5);
        }
    }
}
