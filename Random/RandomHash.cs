namespace Vecerdi.Extensions.UnityCore.Random;

/// <summary>
/// Stateless, order-independent hashing keyed by <c>(seed, coordinates)</c>. Unlike <see cref="Rand"/>
/// (a mutable stream) each result is a pure function of its inputs, which makes it ideal for
/// procedural/parallel generation ("the value for cell (x, y)") and for deriving independent RNG seeds
/// from coordinates: <c>rng.Seed(RandomHash.Hash(worldSeed, cellX, cellY))</c>.
/// </summary>
/// <remarks>
/// Inputs are full-range — coordinates are hashed by their bits, so signed integers and arbitrary floats
/// (large, negative, fractional) all work. The output is a full-range 64-bit word; map it to a unit
/// interval yourself when needed. This is a <em>hash</em>, not smooth noise: nearby coordinates produce
/// uncorrelated outputs (the desired property for RNG-from-coordinates), unlike Perlin/Simplex noise.
/// </remarks>
public static class RandomHash {
    private const ulong PrimeX = 0x9E3779B97F4A7C15UL;
    private const ulong PrimeY = 0xC2B2AE3D27D4EB4FUL;
    private const ulong PrimeZ = 0x165667B19E3779F9UL;

    /// <summary>Hashes a 1D <paramref name="index"/> under <paramref name="seed"/>.</summary>
    public static ulong Hash(ulong seed, ulong index) {
        unchecked {
            return SplitMix64.Mix(seed ^ (index * PrimeX));
        }
    }

    /// <summary>Hashes 2D integer coordinates under <paramref name="seed"/>.</summary>
    public static ulong Hash(ulong seed, int x, int y) {
        unchecked {
            var h = SplitMix64.Mix(seed ^ ((uint)x * PrimeX));
            h = SplitMix64.Mix(h ^ ((uint)y * PrimeY));
            return h;
        }
    }

    /// <summary>Hashes 3D integer coordinates under <paramref name="seed"/>.</summary>
    public static ulong Hash(ulong seed, int x, int y, int z) {
        unchecked {
            var h = SplitMix64.Mix(seed ^ ((uint)x * PrimeX));
            h = SplitMix64.Mix(h ^ ((uint)y * PrimeY));
            h = SplitMix64.Mix(h ^ ((uint)z * PrimeZ));
            return h;
        }
    }

    /// <summary>Hashes 2D float coordinates (by their bit patterns) under <paramref name="seed"/>.</summary>
    public static ulong Hash(ulong seed, float x, float y) => Hash(seed, ToBits(x), ToBits(y));

    /// <summary>Hashes 3D float coordinates (by their bit patterns) under <paramref name="seed"/>.</summary>
    public static ulong Hash(ulong seed, float x, float y, float z) => Hash(seed, ToBits(x), ToBits(y), ToBits(z));

    // Reinterprets a float to its IEEE-754 bits (netstandard2.1, no `unsafe`; lowers to the same
    // reinterpret as Unsafe.As). -0f is canonicalized to +0f so equal values hash equally; NaN keeps its
    // (multiple possible) bit patterns.
    private static int ToBits(float value) => value == 0.0f ? 0 : BitConverter.SingleToInt32Bits(value);
}
