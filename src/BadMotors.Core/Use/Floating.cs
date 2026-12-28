namespace BadMotors.Core;

/// <summary>How a whole vehicle moves while it works: boats rock on the waves, a submarine dives, and what hovers lifts off and wobbles.</summary>
/// <param name="Rise">Metres up from where it was built.</param>
/// <param name="Pitch">Radians about X: above 0 the nose goes down.</param>
/// <param name="Roll">Radians about Z.</param>
public readonly record struct Floating(double Rise, double Pitch, double Roll)
{
    /// <summary>How deep a submarine is at each of her sixteen beats, from 0 on the surface to 1 all the way down.</summary>
    private static readonly double[] Depths = [0, 0, 0.05, 0.3, 0.65, 0.92, 1, 1, 1, 1, 1, 0.9, 0.55, 0.2, 0, 0];

    /// <param name="amount">From 0, at rest, to 1, hard at work.</param>
    /// <returns>Null for something that stands on firm ground.</returns>
    public static Floating? Of(Car car, double beat, double amount)
    {
        if (car.Data is not { } data) return null;
        double calm = amount * Math.Min(1, 6 / (car.Max.Z - car.Min.Z)); // a long one rocks less
        if (data.On == "cushion" || data.Float is not null)
            return new(((data.Float ?? 0.03) + 0.02 * Math.Sin(beat * 2.1)) * amount, Math.Sin(beat * 1.7) * 0.012 * calm, Math.Sin(beat * 1.1) * 0.018 * calm);
        if (data.On != "water") return null;

        double rise = Math.Sin(beat * 1.1) * 0.05 * amount, pitch = Math.Sin(beat * 1.3) * 0.03 * calm;
        double roll = Math.Sin(beat * 0.9 + 1) * 0.055 * calm - (data.Heel ?? 0) * amount * (0.8 + 0.2 * Math.Sin(beat * 0.7));
        if (data.Dive is not { } deep) return new(rise, pitch, roll);
        double down = DepthAt(beat), tip = DepthAt(beat + 0.25) - DepthAt(beat + 15.75);
        return new(rise - down * deep * amount, pitch + tip * 0.35 * amount, roll * (1 - down));
    }

    private static double DepthAt(double beat)
    {
        int i = (int)Math.Floor(beat) % Depths.Length;
        double t = beat % 1;
        return Depths[i] + (Depths[(i + 1) % Depths.Length] - Depths[i]) * t * t * (3 - 2 * t);
    }
}
