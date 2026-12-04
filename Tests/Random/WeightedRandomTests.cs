using System;
using System.Collections.Generic;
using NUnit.Framework;
using Vecerdi.Extensions.UnityCore.Random;

namespace Vecerdi.Extensions.UnityCore.Tests;

[TestFixture]
public sealed class WeightedRandomTests {
    private const int Draws = 40000;

    [Test]
    public void Next_PicksEachElementInProportionToItsWeight() {
        var counts = Count(new WeightedRandom<string>(new[] { "a", "b", "c" }, new[] { 1.0f, 3.0f, 6.0f }), seed: 11);

        // Expected 10%, 30% and 60%; the band is far wider than the sampling noise at this many draws.
        Assert.That(counts["a"] / (double)Draws, Is.EqualTo(0.1).Within(0.015));
        Assert.That(counts["b"] / (double)Draws, Is.EqualTo(0.3).Within(0.015));
        Assert.That(counts["c"] / (double)Draws, Is.EqualTo(0.6).Within(0.015));
    }

    [Test]
    public void Weights_DoNotHaveToAddUpToOne() {
        var small = Count(new WeightedRandom<string>(new[] { "a", "b" }, new[] { 0.01f, 0.03f }), seed: 5);
        var large = Count(new WeightedRandom<string>(new[] { "a", "b" }, new[] { 100.0f, 300.0f }), seed: 5);

        Assert.That(small, Is.EqualTo(large));
    }

    [Test]
    public void WhenEveryWeightIsZero_EveryElementIsEquallyLikely() {
        var counts = Count(new WeightedRandom<string>(new[] { "a", "b", "c", "d" }, new[] { 0.0f, 0.0f, 0.0f, 0.0f }), seed: 3);

        foreach (var count in counts.Values)
            Assert.That(count / (double)Draws, Is.EqualTo(0.25).Within(0.015));
    }

    [Test]
    public void Next_FollowsTheSeedOfRand() {
        var random = new WeightedRandom<int>(new[] { 1, 2, 3, 4 }, new[] { 1.0f, 1.0f, 1.0f, 1.0f });

        Assert.That(Sequence(random, seed: 99), Is.EqualTo(Sequence(random, seed: 99)));
    }

    [Test]
    public void TheCounts_OfElementsAndWeights_HaveToMatch_AndThereHasToBeOne() {
        Assert.Throws<ArgumentException>(() => _ = new WeightedRandom<string>(new[] { "a", "b" }, new[] { 1.0f }));
        Assert.Throws<ArgumentException>(() => _ = new WeightedRandom<string>(Array.Empty<string>(), Array.Empty<float>()));
    }

    private static Dictionary<string, int> Count(WeightedRandom<string> random, long seed) {
        var counts = new Dictionary<string, int>();
        using (Rand.StateScope(seed)) {
            for (var i = 0; i < Draws; i++) {
                var pick = random.Next();
                counts[pick] = counts.GetValueOrDefault(pick) + 1;
            }
        }

        return counts;
    }

    private static int[] Sequence(WeightedRandom<int> random, long seed) {
        var picks = new int[32];
        using (Rand.StateScope(seed)) {
            for (var i = 0; i < picks.Length; i++)
                picks[i] = random.Next();
        }

        return picks;
    }
}
