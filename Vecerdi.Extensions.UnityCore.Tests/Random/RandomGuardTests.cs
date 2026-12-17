using System;
using System.Collections.Generic;
using NUnit.Framework;
using Vecerdi.Extensions.UnityCore.Random;

namespace Vecerdi.Extensions.UnityCore.Tests;

[TestFixture]
public sealed class RandomGuardTests {
    [TestCase(-1.0f)]
    [TestCase(float.NaN)]
    [TestCase(float.PositiveInfinity)]
    public void WeightedRandom_RefusesAWeightThatIsNotAFiniteNonNegativeNumber(float weight) {
        Assert.Throws<ArgumentException>(() => _ = new WeightedRandom<string>(["a", "b"], [1.0f, weight]));
    }

    [Test]
    public void WeightedRandom_NeverPicksAnElementWithNoWeight() {
        var random = new WeightedRandom<string>(["never", "always"], [0.0f, 1.0f]);

        using (Rand.StateScope(1)) {
            for (var i = 0; i < 1000; i++) {
                Assert.That(random.Next(), Is.EqualTo("always"));
            }
        }
    }

    [Test]
    public void Rand_RefusesANullProvider() {
        Assert.Throws<ArgumentNullException>(() => Rand.RandomProvider = null!);
    }

    [Test]
    public void Rand_PickingFromNothing_ThrowsArgumentException() {
        Assert.Throws<ArgumentException>(() => Rand.ListItem(new List<int>()));
        Assert.Throws<ArgumentException>(() => Rand.ListItem((IReadOnlyList<int>)[]));
        Assert.Throws<ArgumentException>(() => Rand.Element<int>());
    }

    [Test]
    public void Rand_FloatRange_NeverReturnsMax() {
        // A range this narrow next to a large value rounds up to max in float arithmetic.
        const float min = 16777214.0f;
        const float max = 16777216.0f;

        using (Rand.StateScope(7)) {
            for (var i = 0; i < 10000; i++) {
                var value = Rand.Range(min, max);
                Assert.That(value, Is.GreaterThanOrEqualTo(min).And.LessThan(max));
            }
        }

        Assert.That(Rand.Range(float.MinValue, float.MaxValue), Is.Not.NaN);
    }
}
