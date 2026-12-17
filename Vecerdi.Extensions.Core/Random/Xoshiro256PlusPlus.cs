namespace Vecerdi.Extensions.UnityCore.Random;

/// <summary>
/// xoshiro256++ — a fast, all-purpose sequential generator with 256 bits of state and excellent
/// statistical quality (all output bits pass). This is the default backing generator for
/// <see cref="Rand"/>. State is seeded through <see cref="SplitMix64"/> per the authors' recommendation.
/// </summary>
/// <remarks>
/// Mutable value struct — pass by <c>ref</c> to avoid silently forking the stream. Use
/// <see cref="Jump"/> / <see cref="LongJump"/> to derive non-overlapping substreams.
/// <para>
/// Create one with a constructor. <c>default(Xoshiro256PlusPlus)</c> has the all-zero state, which the algorithm
/// never leaves: it returns 0 for every draw until <see cref="Seed"/> is called.
/// </para>
/// </remarks>
public struct Xoshiro256PlusPlus : IRandomProvider {
    /// <summary>Algorithm identifier written into <see cref="RandomState.Tag"/> ("X2++").</summary>
    public const uint AlgorithmTag = 0x58322B2Bu;

    /// <summary>Current state layout version written into <see cref="RandomState.Version"/>.</summary>
    public const byte StateVersion = 1;

    private ulong m_S0;
    private ulong m_S1;
    private ulong m_S2;
    private ulong m_S3;

    /// <summary>Creates a generator seeded with <paramref name="seed"/>.</summary>
    public Xoshiro256PlusPlus(ulong seed) {
        m_S0 = m_S1 = m_S2 = m_S3 = 0UL;
        Seed(seed);
    }

    /// <inheritdoc />
    public ulong NextUInt64() {
        unchecked {
            var result = Rotl(m_S0 + m_S3, 23) + m_S0;

            var t = m_S1 << 17;
            m_S2 ^= m_S0;
            m_S3 ^= m_S1;
            m_S1 ^= m_S2;
            m_S0 ^= m_S3;
            m_S2 ^= t;
            m_S3 = Rotl(m_S3, 45);

            return result;
        }
    }

    /// <inheritdoc />
    public void Seed(ulong seed) {
        // Canonical xoshiro seeding: expand a single word into the 256-bit state via SplitMix64. The
        // four consecutive SplitMix64 outputs cannot all be zero, so the all-zero fixed point is avoided.
        var sm = new SplitMix64(seed);
        m_S0 = sm.NextUInt64();
        m_S1 = sm.NextUInt64();
        m_S2 = sm.NextUInt64();
        m_S3 = sm.NextUInt64();
    }

    /// <inheritdoc />
    public readonly RandomState GetState() => new(AlgorithmTag, StateVersion, m_S0, m_S1, m_S2, m_S3);

    /// <inheritdoc />
    public void RestoreState(in RandomState state) {
        if (state.Tag != AlgorithmTag)
            throw new ArgumentException($"State was produced by algorithm 0x{state.Tag:X8}, cannot restore into Xoshiro256PlusPlus (0x{AlgorithmTag:X8}).", nameof(state));
        if (state.Version != StateVersion)
            throw new ArgumentException($"State layout version {state.Version} is incompatible with Xoshiro256PlusPlus version {StateVersion}.", nameof(state));
        m_S0 = state.S0;
        m_S1 = state.S1;
        m_S2 = state.S2;
        m_S3 = state.S3;
    }

    /// <summary>
    /// Advances the state by 2^128 draws — equivalent to that many <see cref="NextUInt64"/> calls — so a
    /// clone jumped this way yields a non-overlapping substream.
    /// </summary>
    public void Jump() => ApplyJump(0x180EC6D33CFD0ABAUL, 0xD5A61266F0C9392CUL, 0xA9582618E03FC9AAUL, 0x39ABDC4529B1661CUL);

    /// <summary>
    /// Advances the state by 2^192 draws — a longer jump than <see cref="Jump"/>, for partitioning the
    /// stream into 2^64 non-overlapping substreams each usable with <see cref="Jump"/>.
    /// </summary>
    public void LongJump() => ApplyJump(0x76E15D3EFEFDCBBFUL, 0xC5004E441C522FB3UL, 0x77710069854EE241UL, 0x39109BB02ACBE635UL);

    private void ApplyJump(ulong j0, ulong j1, ulong j2, ulong j3) {
        ulong s0 = 0UL, s1 = 0UL, s2 = 0UL, s3 = 0UL;

        for (var word = 0; word < 4; word++) {
            var jump = word switch {
                0 => j0,
                1 => j1,
                2 => j2,
                _ => j3,
            };

            for (var b = 0; b < 64; b++) {
                if ((jump & (1UL << b)) != 0UL) {
                    s0 ^= m_S0;
                    s1 ^= m_S1;
                    s2 ^= m_S2;
                    s3 ^= m_S3;
                }

                NextUInt64();
            }
        }

        m_S0 = s0;
        m_S1 = s1;
        m_S2 = s2;
        m_S3 = s3;
    }

    private static ulong Rotl(ulong x, int k) => (x << k) | (x >> (64 - k));
}
