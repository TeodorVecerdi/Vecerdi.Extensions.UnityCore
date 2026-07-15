using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using Vecerdi.Extensions.UnityCore.Random;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Vecerdi.Extensions.UnityCore.Tests;

[TestFixture]
[SuppressMessage("ReSharper", "AccessToStaticMemberViaDerivedType")]
public sealed class Xoshiro256PlusPlusTests {
    private static Xoshiro256PlusPlus FromState(ulong s0, ulong s1, ulong s2, ulong s3) {
        var rng = new Xoshiro256PlusPlus(0);
        rng.RestoreState(new RandomState(Xoshiro256PlusPlus.AlgorithmTag, Xoshiro256PlusPlus.StateVersion, s0, s1, s2, s3));
        return rng;
    }

    [Test]
    public void NextUInt64_ExplicitState_MatchesReferenceVectors() {
        var rng = FromState(1, 2, 3, 4);
        ulong[] expected = [
            0x0000000002800001UL, 0x0000000003800067UL, 0x000CC00003800067UL, 0x000CC201994400B2UL,
            0x8012A2019AC433CDUL, 0x8A69978ACDEE33BAUL, 0xC271134733154ABDUL, 0xAC2BA09179169E97UL,
        ];
        foreach (var e in expected) {
            Assert.That(rng.NextUInt64(), Is.EqualTo(e));
        }
    }

    [Test]
    public void Seed_ExpandsStateViaSplitMix64() {
        // Seeding from 0 must fill the 256-bit state with the first four SplitMix64(0) outputs.
        var rng = new Xoshiro256PlusPlus(0);
        var state = rng.GetState();
        Assert.That(state.S0, Is.EqualTo(0xE220A8397B1DCDAFUL));
        Assert.That(state.S1, Is.EqualTo(0x6E789E6AA1B965F4UL));
        Assert.That(state.S2, Is.EqualTo(0x06C45D188009454FUL));
        Assert.That(state.S3, Is.EqualTo(0xF88BB8A8724C81ECUL));

        ulong[] expected = [0x53175D61490B23DFUL, 0x61DA6F3DC380D507UL, 0x5C0FDF91EC9A7BFCUL, 0x02EEBF8C3BBE5E1AUL];
        foreach (var e in expected) {
            Assert.That(rng.NextUInt64(), Is.EqualTo(e));
        }
    }

    [Test]
    public void Seed_SameSeed_SameSequence() {
        var a = new Xoshiro256PlusPlus(42);
        var b = new Xoshiro256PlusPlus(42);
        for (var i = 0; i < 32; i++) {
            Assert.That(a.NextUInt64(), Is.EqualTo(b.NextUInt64()));
        }
    }

    [Test]
    public void Jump_FromKnownState_MatchesReferencePostJumpState() {
        var rng = FromState(1, 2, 3, 4);
        rng.Jump();
        var state = rng.GetState();
        Assert.That(state.S0, Is.EqualTo(0x8C7A153956B5F3D1UL));
        Assert.That(state.S1, Is.EqualTo(0x701F1A713401D85EUL));
        Assert.That(state.S2, Is.EqualTo(0x6527F66A65469085UL));
        Assert.That(state.S3, Is.EqualTo(0x8386B786C4408050UL));
    }

    [Test]
    public void LongJump_FromKnownState_MatchesReferencePostJumpState() {
        var rng = FromState(1, 2, 3, 4);
        rng.LongJump();
        var state = rng.GetState();
        Assert.That(state.S0, Is.EqualTo(0x096A8EB71295A400UL));
        Assert.That(state.S1, Is.EqualTo(0xDBF84991E50F4516UL));
        Assert.That(state.S2, Is.EqualTo(0x534EE745810D2A0EUL));
        Assert.That(state.S3, Is.EqualTo(0x31655CA1A2215BF1UL));
    }

    [Test]
    public void Jump_IsDeterministic() {
        var a = FromState(1, 2, 3, 4);
        a.Jump();
        var b = FromState(1, 2, 3, 4);
        b.Jump();
        for (var i = 0; i < 8; i++) {
            Assert.That(a.NextUInt64(), Is.EqualTo(b.NextUInt64()));
        }
    }

    [Test]
    public void Jump_ProducesNonOverlappingStream_InSampledWindow() {
        var baseRng = FromState(1, 2, 3, 4);
        var jumped = FromState(1, 2, 3, 4);
        jumped.Jump();

        var seen = new HashSet<ulong>();
        for (var i = 0; i < 2000; i++) {
            seen.Add(baseRng.NextUInt64());
        }

        for (var i = 0; i < 2000; i++) {
            Assert.That(seen.Contains(jumped.NextUInt64()), Is.False);
        }
    }

    [Test]
    public void GetState_RestoreState_ReproducesSequence() {
        var rng = new Xoshiro256PlusPlus(7777);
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
    public void RestoreState_WrongAlgorithmTag_Throws() {
        var foreign = new RandomState(SplitMix64.AlgorithmTag, SplitMix64.StateVersion, 1);
        var rng = new Xoshiro256PlusPlus(1);
        Assert.Throws<ArgumentException>(() => rng.RestoreState(foreign));
    }

    [Test]
    public void NextUInt64_DoesNotAllocate() {
        var rng = new Xoshiro256PlusPlus(1);
        TestDelegate act = () => {
            for (var i = 0; i < 64; i++) {
                rng.NextUInt64();
            }
        };

        act();
        Assert.That(act, Is.Not.AllocatingGCMemory());
    }
}
