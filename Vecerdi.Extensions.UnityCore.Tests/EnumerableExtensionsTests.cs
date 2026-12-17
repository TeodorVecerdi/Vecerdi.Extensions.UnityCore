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

    [Test]
    public void AppendIfNotNull_WithNullItem_ReturnsOriginalSequence() {
        IEnumerable<string> source = ["a", "b"];

        var result = source.AppendIfNotNull(null);

        Assert.That(result, Is.SameAs(source));
    }

    [Test]
    public void AppendIfNotNull_WithValue_AppendsItem() {
        IEnumerable<int?> source = [1, 2];

        var result = source.AppendIfNotNull(3).ToArray();

        Assert.That(result, Is.EqualTo(new int?[] { 1, 2, 3 }));
    }
}
