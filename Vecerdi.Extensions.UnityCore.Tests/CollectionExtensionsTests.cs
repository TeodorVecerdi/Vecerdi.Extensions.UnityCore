using System;
using System.Collections.Generic;
using NUnit.Framework;
using Vecerdi.Extensions.UnityCore.Extensions;

namespace Vecerdi.Extensions.UnityCore.Tests;

[TestFixture]
public sealed class CollectionExtensionsTests {
    [Test]
    public void GetValueOrDefault_WithInRangeAndOutOfRangeIndices_ReturnsExpectedValue() {
        IReadOnlyList<int> values = new[] { 10, 20, 30 };

        Assert.That(values.GetValueOrDefault(1), Is.EqualTo(20));
        Assert.That(values.GetValueOrDefault(-1), Is.EqualTo(0));
        Assert.That(values.GetValueOrDefault(3), Is.EqualTo(0));
    }

    [Test]
    public void IndexOf_UsesDefaultEqualityComparer() {
        IReadOnlyList<string> values = new[] { "one", "two", "three" };

        Assert.That(values.IndexOf("two"), Is.EqualTo(1));
        Assert.That(values.IndexOf("missing"), Is.EqualTo(-1));
    }

    [Test]
    public void IndexOf_UsesProvidedComparer() {
        IReadOnlyList<string> values = new[] { "One", "Two", "Three" };

        var index = values.IndexOf("two", StringComparer.OrdinalIgnoreCase);

        Assert.That(index, Is.EqualTo(1));
    }
}
