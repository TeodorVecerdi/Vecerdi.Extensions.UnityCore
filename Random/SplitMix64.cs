namespace Vecerdi.Extensions.UnityCore.Random;

/// <summary>
/// SplitMix64 — a fast, single-word (64-bit state) sequential generator. It is the reference seeder for
/// the Xoshiro family (see <see cref="Xoshiro256PlusPlus"/>) and the mixing base for
/// <see cref="RandomHash"/>. Small, allocation-free, and reproducible from a caller-provided seed
/// regardless of platform.
/// </summary>
/// <remarks>Mutable value struct — pass by <c>ref</c> to avoid silently forking the stream.</remarks>
public struct SplitMix64 : IRandomProvider {
    /// <summary>Algorithm identifier written into <see cref="RandomState.Tag"/> ("SM64").</summary>
    public const uint AlgorithmTag = 0x534D3634u;

    /// <summary>Current state layout version written into <see cref="RandomState.Version"/>.</summary>
    public const byte StateVersion = 1;

    private const ulong Gamma = 0x9E3779B97F4A7C15UL;

    private ulong m_State;

    /// <summary>Creates a generator seeded with <paramref name="seed"/>.</summary>
    public SplitMix64(ulong seed) {
        m_State = seed;
    }

    /// <inheritdoc />
    public ulong NextUInt64() {
        unchecked {
            m_State += Gamma;
            return Mix(m_State);
        }
    }

    /// <inheritdoc />
    public void Seed(ulong seed) {
        m_State = seed;
    }

    /// <inheritdoc />
    public RandomState GetState() => new(AlgorithmTag, StateVersion, m_State);

    /// <inheritdoc />
    public void RestoreState(in RandomState state) {
        if (state.Tag != AlgorithmTag) {
            throw new ArgumentException(
                $"State was produced by algorithm 0x{state.Tag:X8}, cannot restore into SplitMix64 (0x{AlgorithmTag:X8}).",
                nameof(state));
        }

        if (state.Version != StateVersion) {
            throw new ArgumentException(
                $"State layout version {state.Version} is incompatible with SplitMix64 version {StateVersion}.",
                nameof(state));
        }

        m_State = state.S0;
    }

    /// <summary>
    /// The SplitMix64 finalizer: a bijective avalanche mixing all input bits into the output. Shared with
    /// <see cref="RandomHash"/>.
    /// </summary>
    internal static ulong Mix(ulong z) {
        unchecked {
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }
    }
}
