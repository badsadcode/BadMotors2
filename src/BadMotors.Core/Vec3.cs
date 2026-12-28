namespace BadMotors.Core;

/// <summary>A point or a direction in metres: +X is the car's left, +Y up, +Z the way it's facing. Doubles, because the old version calculated in doubles too.</summary>
public readonly record struct Vec3(double X, double Y, double Z)
{
    public static readonly Vec3 Zero = new(0, 0, 0);
    public static readonly Vec3 Right = new(1, 0, 0);
    public static readonly Vec3 Up = new(0, 1, 0);
    public static readonly Vec3 Ahead = new(0, 0, 1);

    public double this[int axis] => axis switch { 0 => X, 1 => Y, _ => Z };

    public static Vec3 operator +(Vec3 a, Vec3 b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
    public static Vec3 operator -(Vec3 a, Vec3 b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
    public static Vec3 operator -(Vec3 a) => new(-a.X, -a.Y, -a.Z);
    public static Vec3 operator *(Vec3 a, double s) => new(a.X * s, a.Y * s, a.Z * s);

    public double Length => Maths.Hypot(X, Y, Z);

    /// <summary>The same direction with length one. Nothing stays nothing.</summary>
    public Vec3 Unit()
    {
        double length = Length;
        return length == 0 ? this : new(X / length, Y / length, Z / length);
    }

    /// <summary>The same point on the other side of the car (side = -1) or on this one (side = 1).</summary>
    public Vec3 OnSide(int side) => new(X * side, Y, Z);

    public static double Dot(Vec3 a, Vec3 b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;
    public static Vec3 Cross(Vec3 a, Vec3 b) => new(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);
    public static Vec3 Mix(Vec3 a, Vec3 b, double t) => new(Maths.Lerp(a.X, b.X, t), Maths.Lerp(a.Y, b.Y, t), Maths.Lerp(a.Z, b.Z, t));
}

/// <summary>Three directions at right angles: how a box or another small part is turned.</summary>
public readonly record struct Frame(Vec3 X, Vec3 Y, Vec3 Z)
{
    public static readonly Frame Straight = new(Vec3.Right, Vec3.Up, Vec3.Ahead);

    /// <summary>A frame lying on a surface: Z points out of it, Y is as upright as possible.</summary>
    public static Frame Facing(Vec3 normal)
    {
        var x = Vec3.Cross(Vec3.Up, normal).Unit();
        return new(x, Vec3.Cross(normal, x), normal);
    }

    /// <summary>A frame whose Y runs along a line in the car's own upright plane.</summary>
    public static Frame Along(Vec3 line) => new(Vec3.Right, line.Unit(), Vec3.Cross(Vec3.Right, line).Unit());

    public Vec3 At(double x, double y, double z) => X * x + (Y * y + Z * z);
}
