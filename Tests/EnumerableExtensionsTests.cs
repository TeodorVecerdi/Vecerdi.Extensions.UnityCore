using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Vecerdi.Extensions.UnityCore.Extensions;

namespace Vecerdi.Extensions.UnityCore.Tests;

[TestFixture]
public sealed class EnumerableExtensionsTests {
    [Test]
    public void FirstOfTypeOrDefault_ReturnsFirstMatchingElement() {
        IEnumerable values = new ArrayList { "text", 42, 7 };

        var result = values.FirstOfTypeOrDefault<int>();

        Assert.That(result, Is.EqualTo(42));
    }

    [Test]
    public void FirstOfType_WhenNoMatchExists_ThrowsInvalidOperationException() {
        IEnumerable values = new ArrayList { "text", 42 };

        Assert.Throws<InvalidOperationException>(() => values.FirstOfType<DateTime>());
    }

    // Tests UnityCore's Index, which only exists before .NET 9.
#if !NET9_0_OR_GREATER
    [Test]
    public void Index_WithEmptyArrayAndEmptyList_ReturnsEmptySequence() {
        Assert.That(Array.Empty<int>().Index(), Is.Empty);
        Assert.That(new List<int>().Index(), Is.Empty);
    }

    [Test]
    public void Index_WithValues_ReturnsStableIndices() {
        var indexed = new[] { "a", "b", "c" }.Index().ToArray();

        Assert.That(indexed, Is.EqualTo(new[] { (0, "a"), (1, "b"), (2, "c") }));
    }
#endif

    [Test]
    public void AppendIfNotNull_WithNullItem_ReturnsOriginalSequence() {
        IEnumerable<string> source = new[] { "a", "b" };

        var result = source.AppendIfNotNull(null);

        Assert.That(result, Is.SameAs(source));
    }

    [Test]
    public void AppendIfNotNull_WithValue_AppendsItem() {
        IEnumerable<int?> source = new int?[] { 1, 2 };

        var result = source.AppendIfNotNull(3).ToArray();

        Assert.That(result, Is.EqualTo(new int?[] { 1, 2, 3 }));
    }

    // Tests UnityCore's DistinctBy, which only exists before .NET 6.
#if !NET6_0_OR_GREATER
    [Test]
    public void DistinctBy_WithDuplicateKeys_ReturnsFirstElementPerKey() {
        var values = new[] {
            new Person("first-a", 1),
            new Person("second-a", 1),
            new Person("first-b", 2),
        };

        var result = values.DistinctBy(static person => person.Id).Select(static person => person.Name).ToArray();

        Assert.That(result, Is.EqualTo(new[] { "first-a", "first-b" }));
    }

    [Test]
    public void DistinctBy_WithNullArguments_ThrowsImmediately() {
        Assert.Throws<ArgumentNullException>(() => EnumerableExtensions.DistinctBy<Person, int>(null!, static person => person.Id));
        Assert.Throws<ArgumentNullException>(() => EnumerableExtensions.DistinctBy<Person, int>(new[] { new Person("a", 1) }, null!));
    }
#endif

    private sealed record Person(string Name, int Id);
}
