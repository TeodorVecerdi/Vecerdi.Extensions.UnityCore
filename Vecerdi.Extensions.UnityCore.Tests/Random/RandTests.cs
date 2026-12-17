using System;
using System.Collections.Concurrent;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using Vecerdi.Extensions.UnityCore.Random;

namespace Vecerdi.Extensions.UnityCore.Tests;

[TestFixture]
public sealed class RandTests {
    [Test]
    public void Range_RespectsBounds() {
        Rand.Reseed(123);
        for (var i = 0; i < 20000; i++) {
            var v = Rand.Range(10, 20);
            Assert.That(v, Is.GreaterThanOrEqualTo(10).And.LessThan(20));
        }
    }

    [Test]
    public void Range_MinEqualsMax_ReturnsMin() {
        Assert.That(Rand.Range(5, 5), Is.EqualTo(5));
    }

    [Test]
    public void Range_CoversWholeInterval_WithoutBias() {
        Rand.Reseed(7);
        var buckets = new int[8];
        for (var i = 0; i < 80000; i++) {
            buckets[Rand.Range(0, 8)]++;
        }

        foreach (var count in buckets) {
            // Uniform expectation is 10000 per bucket; allow a generous band (no modulo bias, just sampling noise).
            Assert.That(count, Is.GreaterThan(9000).And.LessThan(11000));
        }
    }

    [Test]
    public void RangeInclusive_FullIntSpan_DoesNotThrowAndVaries() {
        Rand.Reseed(1);
        var seen = new System.Collections.Generic.HashSet<int>();
        for (var i = 0; i < 200; i++) {
            seen.Add(Rand.RangeInclusive(int.MinValue, int.MaxValue));
        }

        Assert.That(seen.Count, Is.GreaterThan(100));
    }

    [Test]
    public void Float_InUnitInterval() {
        Rand.Reseed(7);
        for (var i = 0; i < 20000; i++) {
            var f = Rand.Float;
            Assert.That(f, Is.GreaterThanOrEqualTo(0.0f).And.LessThan(1.0f));
        }
    }

    [Test]
    public void FixedSeed_ProducesDeterministicSequence() {
        Rand.Reseed(999);
        var expected = new float[16];
        for (var i = 0; i < expected.Length; i++) {
            expected[i] = Rand.Float;
        }

        Rand.Reseed(999);
        for (var i = 0; i < expected.Length; i++) {
            Assert.That(Rand.Float, Is.EqualTo(expected[i]));
        }
    }

    [Test]
    public void PushPopState_RoundTrips() {
        Rand.Reseed(11);
        _ = Rand.Float;
        _ = Rand.Float;

        Rand.PushState();
        var expected = new float[5];
        for (var i = 0; i < expected.Length; i++) {
            expected[i] = Rand.Float;
        }

        Rand.PopState();
        for (var i = 0; i < expected.Length; i++) {
            Assert.That(Rand.Float, Is.EqualTo(expected[i]));
        }
    }

    [Test]
    public void PopState_WithNothingPushed_Throws() {
        Assert.Throws<InvalidOperationException>(Rand.PopState);
    }

    [Test]
    public void StateScope_RestoresStreamAfterDispose() {
        Rand.Reseed(321);
        var baseline = new float[3];
        for (var i = 0; i < baseline.Length; i++) {
            baseline[i] = Rand.Float;
        }

        Rand.Reseed(321);
        var first = Rand.Float;
        using (Rand.StateScope(777)) {
            _ = Rand.Float;
            _ = Rand.Float;
            _ = Rand.Float;
        }

        var second = Rand.Float;
        var third = Rand.Float;
        Assert.That(first, Is.EqualTo(baseline[0]));
        Assert.That(second, Is.EqualTo(baseline[1]));
        Assert.That(third, Is.EqualTo(baseline[2]));
    }

    [Test]
    public void RangeSeeded_IsPure_DoesNotPerturbGlobalStream() {
        Rand.Reseed(555);
        var first = Rand.Float;
        var second = Rand.Float;

        Rand.Reseed(555);
        var first2 = Rand.Float;
        _ = Rand.RangeSeeded(0, 100, 12345); // must not touch the global stream
        var second2 = Rand.Float;

        Assert.That(first2, Is.EqualTo(first));
        Assert.That(second2, Is.EqualTo(second));
    }

    [Test]
    public void RangeSeeded_SameSeed_SameResult() {
        Assert.That(Rand.RangeSeeded(0, 1000, 42), Is.EqualTo(Rand.RangeSeeded(0, 1000, 42)));
    }

    [Test]
    public void FloatSeeded_IsReentrantAcrossThreads() {
        const long seed = 4242L;
        var expected = Rand.FloatSeeded(seed);

        var results = new ConcurrentBag<float>();
        Parallel.For(0, 2000, _ => results.Add(Rand.FloatSeeded(seed)));

        Assert.That(results, Is.All.EqualTo(expected));
    }

    [Test]
    public void RandomProvider_Set_WithOutstandingPushedState_ThrowsAndLeavesProviderUnchanged() {
        var original = Rand.RandomProvider;
        Rand.PushState();
        try {
            Assert.Throws<InvalidOperationException>(() => Rand.RandomProvider = new SplitMix64(0));
            Assert.That(Rand.RandomProvider, Is.SameAs(original)); // the rejected swap did not apply
        } finally {
            Rand.PopState(); // provider is unchanged, so this restores cleanly
        }
    }

    [Test]
    public void RandomProvider_Set_WithEmptyStack_Succeeds() {
        var original = Rand.RandomProvider;
        try {
            Rand.RandomProvider = new SplitMix64(42);
            Assert.That(Rand.RandomProvider, Is.InstanceOf<SplitMix64>());
        } finally {
            Rand.RandomProvider = original;
        }
    }

    [Test]
    public void PushStateWithSeed_InsideScope_DoesNotBlockProviderSwapAfterPop() {
        // Reseeding the current provider (PushState(seed)/StateScope) is fine within a scope; only replacing
        // the provider is forbidden while states are outstanding. Once popped, swapping works again.
        var original = Rand.RandomProvider;
        try {
            using (Rand.StateScope(123)) {
                Assert.Throws<InvalidOperationException>(() => Rand.RandomProvider = new SplitMix64(0));
            }

            Assert.DoesNotThrow(() => Rand.RandomProvider = new SplitMix64(7));
        } finally {
            Rand.RandomProvider = original;
        }
    }

    [Test]
    public void ResetState_RestoresTheDefaultGeneratorAndDropsPushedStates() {
        Rand.RandomProvider = new SplitMix64(42);
        Rand.PushState();

        Rand.ResetState();

        Assert.That(Rand.RandomProvider, Is.InstanceOf<Xoshiro256PlusPlus>());
        Assert.Throws<InvalidOperationException>(Rand.PopState);
    }

    [Test]
    public void EngineTypeMembers_AreCalledOnRandAndDrawFromItsSequence() {
        // These are extension members declared in the engine assembly; Rand itself is in the engine-free one.
        Rand.Reseed(5);
        var direction = Rand.UnitVector3;
        var rotation = Rand.Rotation;

        Assert.That(direction.magnitude, Is.EqualTo(1.0f).Within(1e-5f));
        Assert.That(Quaternion.Dot(rotation, rotation), Is.EqualTo(1.0f).Within(1e-5f));
        Assert.That(Rand.Range(new Vector2(2.0f, 3.0f)), Is.GreaterThanOrEqualTo(2.0f).And.LessThan(3.0f));
        Assert.That(Rand.Range(new Vector2Int(4, 5)), Is.EqualTo(4));
        Assert.That(Rand.RangeInclusive(new Vector2Int(6, 6)), Is.EqualTo(6));
        Assert.That(Rand.ColorHSV().a, Is.EqualTo(1.0f));

        Rand.Reseed(5);
        Assert.That(Rand.UnitVector3, Is.EqualTo(direction));
    }
}
