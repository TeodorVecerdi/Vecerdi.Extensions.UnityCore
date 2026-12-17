using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Vecerdi.Extensions.UnityCore.Extensions;
using Vecerdi.Extensions.UnityCore.Random;

namespace Vecerdi.Extensions.UnityCore.Tests;

[TestFixture]
public sealed class PolyfillAndRandomGuardTests {
    [Test]
    public void Index_WithANullSource_Throws() {
        IEnumerable<int> source = null!;

        Assert.Throws<ArgumentNullException>(() => source.Index());
    }

    [Test]
    public void Index_PairsEachItemWithItsPosition() {
        Assert.That(new[] { "a", "b" }.Index().ToArray(), Is.EqualTo(new[] { (0, "a"), (1, "b") }));
        Assert.That(Array.Empty<string>().Index(), Is.Empty);
    }

    [Test]
    public void SplitAny_OnCharsWithNoSeparators_SplitsOnWhiteSpace() {
        const string text = "one two\tthree four";
        var parts = new List<string>();

        foreach (var range in text.AsSpan().SplitAny()) {
            parts.Add(text[range]);
        }

        Assert.That(parts, Is.EqualTo(new[] { "one", "two", "three", "four" }));
    }

    [Test]
    public void SplitAny_OnAnotherTypeWithNoSeparators_ReturnsTheWholeSpan() {
        ReadOnlySpan<int> numbers = stackalloc[] { 1, 2, 3 };
        var count = 0;
        var length = 0;

        foreach (var range in numbers.SplitAny()) {
            count++;
            length = numbers[range].Length;
        }

        Assert.That(count, Is.EqualTo(1));
        Assert.That(length, Is.EqualTo(3));
    }

    [Test]
    public void Indent_WithANullInput_Throws() {
        string input = null!;

        Assert.Throws<ArgumentNullException>(() => input.Indent(2));
    }

    [TestCase(-1.0f)]
    [TestCase(float.NaN)]
    [TestCase(float.PositiveInfinity)]
    public void WeightedRandom_RefusesAWeightThatIsNotAFiniteNonNegativeNumber(float weight) {
        Assert.Throws<ArgumentException>(() => _ = new WeightedRandom<string>(new[] { "a", "b" }, new[] { 1.0f, weight }));
    }

    [Test]
    public void WeightedRandom_NeverPicksAnElementWithNoWeight() {
        var random = new WeightedRandom<string>(new[] { "never", "always" }, new[] { 0.0f, 1.0f });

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
        Assert.Throws<ArgumentException>(() => Rand.ListItem((IReadOnlyList<int>)Array.Empty<int>()));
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
