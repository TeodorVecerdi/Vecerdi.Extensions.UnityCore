namespace Vecerdi.Extensions.UnityCore.Random;

/// <summary>
/// A pseudo-random generator that <see cref="Rand"/> and the seeded helpers draw from. Implementations
/// are stateful sequential streams: each <see cref="NextUInt64"/> advances internal state and returns the
/// next word. State is snapshotted and restored via <see cref="GetState"/> / <see cref="RestoreState"/>
/// (an opaque, zero-allocation <see cref="RandomState"/>), which is what powers <see cref="Rand"/>'s
/// push/pop and scope mechanics.
/// </summary>
/// <remarks>
/// Implementations are typically mutable value structs used by-ref in hot loops (via a
/// <c>where TRng : IRandomProvider</c> constraint for zero-dispatch draws) and boxed once when assigned
/// to <see cref="Rand.RandomProvider"/>. Because they are mutable structs, an accidental copy silently
/// forks the stream — always pass them by <c>ref</c>.
/// </remarks>
public interface IRandomProvider {
    /// <summary>
    /// Advances the generator and returns the next 64-bit word across its full range.
    /// </summary>
    ulong NextUInt64();

    /// <summary>
    /// Re-initializes the generator from <paramref name="seed"/>. The same seed always produces the same
    /// subsequent sequence.
    /// </summary>
    void Seed(ulong seed);

    /// <summary>
    /// Captures the full internal state as an opaque, blittable snapshot (no allocation).
    /// </summary>
    RandomState GetState();

    /// <summary>
    /// Restores state previously produced by <see cref="GetState"/> on the <em>same</em> algorithm.
    /// Throws if the state was produced by a different algorithm or an incompatible layout version.
    /// </summary>
    void RestoreState(in RandomState state);
}
