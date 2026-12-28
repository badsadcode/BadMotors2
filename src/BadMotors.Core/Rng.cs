namespace BadMotors.Core;

/// <summary>The random numbers of the old version, bit for bit: the same seed has to give the same car.</summary>
public sealed class Rng(long seed)
{
    private uint _state = unchecked((uint)(long)(seed * 2654435761.0));

    /// <summary>The next number, from 0 up to but not including 1.</summary>
    public double Next()
    {
        unchecked
        {
            _state += 0x6d2b79f5;
            uint t = (_state ^ (_state >> 15)) * (1 | _state);
            t = (t + (t ^ (t >> 7)) * (61 | t)) ^ t;
            return (t ^ (t >> 14)) / 4294967296.0;
        }
    }
}
