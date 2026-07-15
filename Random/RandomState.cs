namespace Vecerdi.Extensions.UnityCore.Random;

/// <summary>
/// An opaque, blittable, zero-allocation snapshot of an <see cref="IRandomProvider"/>'s state. The
/// 32-byte payload (<see cref="S0"/>..<see cref="S3"/>) is exactly one Xoshiro256 state and comfortably
/// covers SplitMix64 (1 word), PCG64 (2), and Xoshiro128 (2). Generators with larger state
/// (Mersenne-Twister-class) are intentionally out of scope for this fixed-size contract.
/// </summary>
/// <remarks>
/// <see cref="Tag"/> identifies the producing algorithm so a cross-algorithm restore can be rejected;
/// <see cref="Version"/> guards against a future layout change within the same algorithm. Both are cheap
/// insurance for the moment state is ever persisted (save files, evaluation replays).
/// </remarks>
public readonly struct RandomState {
    /// <summary>Algorithm identifier of the generator that produced this state.</summary>
    public readonly uint Tag;

    /// <summary>Per-algorithm state layout version.</summary>
    public readonly byte Version;

    /// <summary>State word 0.</summary>
    public readonly ulong S0;

    /// <summary>State word 1 (unused by single-word generators).</summary>
    public readonly ulong S1;

    /// <summary>State word 2 (unused by single-word generators).</summary>
    public readonly ulong S2;

    /// <summary>State word 3 (unused by single-word generators).</summary>
    public readonly ulong S3;

    public RandomState(uint tag, byte version, ulong s0, ulong s1 = 0UL, ulong s2 = 0UL, ulong s3 = 0UL) {
        Tag = tag;
        Version = version;
        S0 = s0;
        S1 = s1;
        S2 = s2;
        S3 = s3;
    }
}
