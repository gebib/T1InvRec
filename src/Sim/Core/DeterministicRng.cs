namespace T1InvRec.Sim.Core;

/*
 * File: src/Sim/Core/DeterministicRng.cs
 *
 * Xorshift32 seedable RNG. Same seed + same call sequence => same results on all platforms.
 */

/// <summary>Seed-based deterministic RNG (xorshift32).</summary>
public sealed class DeterministicRng {
    private uint _state;

    public DeterministicRng(int seed) {
        _state = seed == 0 ? 0xA341316Cu : (uint)seed;
    }

    public uint State => _state;

    public int Next(int maxExclusive) {
        if (maxExclusive <= 0) {
            return 0;
        }

        _state ^= _state << 13;
        _state ^= _state >> 17;
        _state ^= _state << 5;
        return (int)(_state % (uint)maxExclusive);
    }
}
