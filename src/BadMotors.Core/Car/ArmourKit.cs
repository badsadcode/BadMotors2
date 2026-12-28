namespace BadMotors.Core;

/// <summary>What army vehicles are made of: slanted plates, hatches, doors in leaning walls, and a gun in a turret. Nobody's vehicles in particular.</summary>
internal abstract class ArmourKit(BodyKit kit) : MachineKit(kit)
{
    protected const string Turret = "Turret", Gun = "Gun", Barrel = "Barrel";

    /// <summary>What a small turret does all day: where it looks, how high its gun points, and when it fires.</summary>
    protected static readonly double[] Looking = [0, 0, 0.8, 0.8, 0.8, -0.7, -0.7, -0.7, 0], Aiming = [0, 0, -0.1, -0.35, -0.35, -0.2, -0.2, -0.05, 0];
    protected static readonly bool[] Firing = Shots(3, 5);

    protected static bool[] Shots(params int[] beats) => [.. Enumerable.Range(0, 9).Select(i => beats.Contains(i))];

    // ---------------------------------------------------------------- hull

    /// <summary>
    /// Slanted armour: one outline below, the same one smaller above. The upper one has to be the lower one shrunk with its edges parallel, or the walls would twist.
    /// </summary>
    protected void Loft(string part, IReadOnlyList<(double X, double Z)> lower, double bottom, IReadOnlyList<(double X, double Z)> upper, double top, Material material = Material.Paint) =>
        Kit.Claim(Kit.Car.Mesh.Prism([.. lower.Select(p => new Vec3(p.X, bottom, p.Z))], [.. upper.Select(p => new Vec3(p.X, top, p.Z))], material), part);

    protected static (double X, double Z)[] Shrink(IEnumerable<(double X, double Z)> outline, double scale, double middle) =>
        [.. outline.Select(p => (p.X * scale, middle + (p.Z - middle) * scale))];

    protected static (double X, double Z)[] Rectangle(double half, double rear, double front) => [(half, rear), (half, front), (-half, front), (-half, rear)];

    /// <summary>A sloping front. Places on it are given by a share of the way from its foot to its top, and by how far they stand off.</summary>
    protected sealed class Slope(BodyKit kit, Side foot, Side top)
    {
        public readonly double Length = Maths.Hypot(top.Z - foot.Z, top.Y - foot.Y);
        /// <summary>The way up the slope.</summary>
        public Side Way => new((top.Z - foot.Z) / Length, (top.Y - foot.Y) / Length);

        public Side At(double t, double off = 0) => new(Maths.Lerp(foot.Z, top.Z, t) + Way.Y * off, Maths.Lerp(foot.Y, top.Y, t) - Way.Z * off);

        /// <summary>A box that lies on it.</summary>
        public void Box(double x, double t, double width, double height, double thick, Material material, double off = 0) =>
            kit.Box(Body, At(t, off).At(x), width, height, thick, material, frame: new(Vec3.Right, new(0, Way.Y, Way.Z), new(0, -Way.Z, Way.Y)));
    }

    /// <summary>A side wall that leans in, from one distance and height to another.</summary>
    protected sealed class LeaningWall(BodyKit kit, (double X, double Y) foot, (double X, double Y) top)
    {
        private readonly double _lean = Math.Atan2(foot.X - top.X, top.Y - foot.Y);

        /// <summary>How far from the middle it is at a height.</summary>
        public double X(double y) => Maths.Lerp(foot.X, top.X, (y - foot.Y) / (top.Y - foot.Y));

        public Vec3 At(int side, double z, double y, double off = 0) => new(side * (X(y) + off * Math.Cos(_lean)), y + off * Math.Sin(_lean), z);

        /// <summary>A box that lies on it.</summary>
        public void Box(string part, int side, double z, double y, double thick, double height, double length, Material material, double off = 0, double chamfer = 0)
        {
            double c = Math.Cos(_lean), s = Math.Sin(_lean);
            kit.Box(part, At(side, z, y, off), thick, height, length, material, chamfer, new(new(side * c, s, 0), new(-side * s, c, 0), Vec3.Ahead));
        }
    }

    // ---------------------------------------------------------------- weapons

    protected string AddTurret(Vec3 at, double[] day) => Kit.AddNode(new(Turret, Body, at) { Part = "turret", Joint = new(Vec3.Up, -Math.PI, Math.PI), Cycle = day });

    /// <summary>A gun on a cradle that tips. The barrel in it slides back when it fires.</summary>
    /// <param name="muzzle">How far ahead it ends.</param>
    protected string AddGun(Side at, double muzzle, double radius, (double Min, double Max) range, double[] day, bool[] shots, double cradle)
    {
        var (z, y, r) = (at.Z, at.Y, radius);
        double length = muzzle - z;
        Vec3 Along(double t) => new(0, y, z + length * t);
        string gun = Turning(Gun, Turret, at, range, day);
        string barrel = Kit.AddNode(new(Barrel, gun, new(0, y, z + 0.2)) { Part = "barrel", Joint = new(Vec3.Ahead, -r * 5, 0, Slides: true), Cycle = [.. shots.Select(shot => shot ? -r * 5 : 0)] });
        Kit.Box(gun, new(0, y, z + 0.12), cradle, r * 6.2, 0.42, Material.Paint, r * 1.4);
        Kit.Tube(gun, [new(0, y, z + 0.3), new(0, y, z + 0.62)], [r * 2.1, r * 1.5], Material.Paint, 12);
        double[] places = [0.1, 0.5, 0.501, 0.52, 0.64, 0.66, 0.661, 1], sizes = [1.25, 1.2, 1.2, 1.75, 1.75, 1.1, 1.1, 1];
        Kit.Tube(barrel, [.. places.Select(Along)], [.. sizes.Select(q => q * r)], Material.Paint, 12);
        Kit.Tube(barrel, [new(0, y, muzzle - 0.01), new(0, y, muzzle + 0.004)], r * 0.72, Material.Underbody, 10);
        if (Fine) Kit.Tube(barrel, [new(0, y, muzzle - 0.09), new(0, y, muzzle - 0.02)], r * 1.18, Material.Mechanical, 12);
        return gun;
    }

    /// <summary>A machine gun on the roof, for whoever looks out of the hatch behind it.</summary>
    protected void RoofGun(double x, double roof, double z, double radius, double length)
    {
        Kit.Tube(Turret, [new(x, roof, z + 0.33), new(x, roof + 0.2, z + 0.36)], 0.025, Material.Trim, 6);
        Kit.Box(Turret, new(x, roof + 0.24, z + 0.42), 0.08, 0.12, 0.42, Material.Trim);
        Kit.Tube(Turret, [new(x, roof + 0.25, z + 0.6), new(x, roof + 0.26, z + 0.6 + length)], radius, Material.Trim, 6);
    }

    /// <summary>A box with an eye of dark glass in front.</summary>
    protected void Sight(Vec3 at, double width, double height, double depth, double paneWidth, double paneHeight, double paneUp, double paneAhead, double chamfer = 0)
    {
        Kit.Box(Turret, at, width, height, depth, Material.Paint, chamfer);
        Kit.Box(Turret, new(at.X, at.Y + paneUp, at.Z + paneAhead), paneWidth, paneHeight, 0.012, Material.GlassDark);
    }

    // ---------------------------------------------------------------- small things

    /// <summary>A bent bar in front of a headlight.</summary>
    protected void LampGuard(double x, double y, double z) =>
        Kit.Tube(Body, [new(x - 0.13, y, z), new(x - 0.13, y + 0.22, z), new(x + 0.13, y + 0.22, z), new(x + 0.13, y, z)], 0.012, Material.Trim, 5);

    /// <summary>A whip aerial.</summary>
    protected void Aerial(string part, double x, double y, double z, double height) =>
        Kit.Tube(part, [new(x, y - 0.02, z), new(x, y + 0.12, z), new(x + 0.04, y + height, z - 0.2)], [0.02, 0.012, 0.005], Material.Trim, 4);

    /// <summary>A fuel can, flat against a back wall.</summary>
    protected void FuelCan(Vec3 at)
    {
        Kit.Box(Body, at, 0.32, 0.42, 0.15, Material.Paint2, 0.025);
        if (Fine) Kit.Box(Body, at with { Y = at.Y + 0.23 }, 0.2, 0.05, 0.03, Material.Trim);
    }

    /// <summary>A grating over the engine.</summary>
    protected void Louvres(double x, double y, (double Rear, double Front) z, double width, double slatWidth, IEnumerable<double> slats, double slat)
    {
        Kit.Box(Body, new(x, y + 0.01, (z.Rear + z.Front) / 2), width, 0.03, z.Front - z.Rear, Material.Trim);
        if (Fine) foreach (double at in slats) Kit.Box(Body, new(x, y + 0.03, at), slatWidth, 0.02, slat, Material.Paint);
    }
}
