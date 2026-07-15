using System;
using System.Diagnostics.CodeAnalysis;
using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using Vecerdi.Extensions.UnityCore.Random;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Vecerdi.Extensions.UnityCore.Tests;

[TestFixture]
[SuppressMessage("ReSharper", "AccessToStaticMemberViaDerivedType")]
public sealed class SplitMix64Tests {
    // Reference vectors from Vigna's splitmix64.c (seed 0), cross-checked against an independent transcription.
    private static readonly ulong[] s_Seed0 = [
        0xE220A8397B1DCDAFUL, 0x6E789E6AA1B965F4UL, 0x06C45D188009454FUL, 0xF88BB8A8724C81ECUL,
        0x1B39896A51A8749BUL, 0x53CB9F0C747EA2EAUL, 0x2C829ABE1F4532E1UL, 0xC584133AC916AB3CUL,
    ];

    [Test]
    public void NextUInt64_Seed0_MatchesReferenceVectors() {
        var rng = new SplitMix64(0);
        foreach (var expected in s_Seed0) {
            Assert.That(rng.NextUInt64(), Is.EqualTo(expected));
        }
    }

    [Test]
    public void NextUInt64_SeedZero_FirstDrawIsNonZero() {
        // Advance-then-mix steps past the mix(0)==0 fixed point.
        var rng = new SplitMix64(0);
        Assert.That(rng.NextUInt64(), Is.Not.EqualTo(0UL));
    }

    [Test]
    public void NextUInt64_SeedUlongMaxValue_MatchesReferenceVectors() {
        var rng = new SplitMix64(ulong.MaxValue);
        ulong[] expected = [0xE4D971771B652C20UL, 0xE99FF867DBF682C9UL, 0x382FF84CB27281E9UL, 0x6D1DB36CCBA982D2UL];
        foreach (var e in expected) {
            Assert.That(rng.NextUInt64(), Is.EqualTo(e));
        }
    }

    [Test]
    public void SameSeed_ProducesSameSequence() {
        var a = new SplitMix64(0xDEADBEEF);
        var b = new SplitMix64(0xDEADBEEF);
        for (var i = 0; i < 32; i++) {
            Assert.That(a.NextUInt64(), Is.EqualTo(b.NextUInt64()));
        }
    }

    [Test]
    public void GetState_RestoreState_ReproducesSequence() {
        var rng = new SplitMix64(12345);
        for (var i = 0; i < 5; i++) {
            rng.NextUInt64();
        }

        var state = rng.GetState();
        var expected = new ulong[8];
        for (var i = 0; i < 8; i++) {
            expected[i] = rng.NextUInt64();
        }

        rng.RestoreState(state);
        for (var i = 0; i < 8; i++) {
            Assert.That(rng.NextUInt64(), Is.EqualTo(expected[i]));
        }
    }

    [Test]
    public void CapturedState_IsValueSnapshot_UnaffectedByLaterDraws() {
        var rng = new SplitMix64(999);
        rng.NextUInt64();
        var state = rng.GetState();
        var expectedNext = rng.NextUInt64();

        // Advancing far past the capture must not affect the snapshot.
        for (var i = 0; i < 100; i++) {
            rng.NextUInt64();
        }

        var restored = new SplitMix64(0);
        restored.RestoreState(state);
        Assert.That(restored.NextUInt64(), Is.EqualTo(expectedNext));
    }

    [Test]
    public void RestoreState_WrongAlgorithmTag_Throws() {
        var foreign = new RandomState(Xoshiro256PlusPlus.AlgorithmTag, Xoshiro256PlusPlus.StateVersion, 1, 2, 3, 4);
        var rng = new SplitMix64(1);
        Assert.Throws<ArgumentException>(() => rng.RestoreState(foreign));
    }

    [Test]
    public void RestoreState_WrongVersion_Throws() {
        var badVersion = new RandomState(SplitMix64.AlgorithmTag, 99, 1);
        var rng = new SplitMix64(1);
        Assert.Throws<ArgumentException>(() => rng.RestoreState(badVersion));
    }

    [Test]
    public void NextUInt64_DoesNotAllocate() {
        var rng = new SplitMix64(1);
        TestDelegate act = () => {
            for (var i = 0; i < 64; i++) {
                rng.NextUInt64();
            }
        };

        act(); // warm up JIT of the delegate body before measuring
        Assert.That(act, Is.Not.AllocatingGCMemory());
    }
}
