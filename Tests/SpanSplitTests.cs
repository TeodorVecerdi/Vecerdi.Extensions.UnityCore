using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Vecerdi.Extensions.UnityCore.Tests;

/// <summary>
/// The span Split and SplitAny polyfills, checked against <see cref="string.Split(char[])"/>, which they are meant
/// to agree with.
/// </summary>
[TestFixture]
public sealed class SpanSplitTests {
    [TestCase("a,b,c")]
    [TestCase("a,,c")]
    [TestCase(",a,")]
    [TestCase(",")]
    [TestCase("abc")]
    [TestCase("")]
    public void Split_OnOneCharacter_AgreesWithStringSplit(string text) {
        var parts = new List<string>();
        foreach (var range in text.AsSpan().Split(','))
            parts.Add(text[range]);

        Assert.That(parts, Is.EqualTo(text.Split(',')));
    }

    [TestCase("a::b::c")]
    [TestCase("a:::b")]
    [TestCase("::a::")]
    [TestCase("a:b")]
    [TestCase("")]
    public void Split_OnASequence_TreatsItAsOneSeparator(string text) {
        var parts = new List<string>();
        foreach (var range in text.AsSpan().Split("::".AsSpan()))
            parts.Add(text[range]);

        Assert.That(parts, Is.EqualTo(text.Split("::")));
    }

    [Test]
    public void Split_OnAnEmptySequence_ReturnsTheWholeSpan() {
        const string text = "a,b";
        var parts = new List<string>();
        foreach (var range in text.AsSpan().Split(ReadOnlySpan<char>.Empty))
            parts.Add(text[range]);

        Assert.That(parts, Is.EqualTo(new[] { "a,b" }));
    }

    [TestCase("a,b;c")]
    [TestCase("a,;c")]
    [TestCase(";a,")]
    [TestCase("abc")]
    public void SplitAny_SplitsOnEachOfTheSeparators(string text) {
        var parts = new List<string>();
        foreach (var range in text.AsSpan().SplitAny(',', ';'))
            parts.Add(text[range]);

        Assert.That(parts, Is.EqualTo(text.Split(',', ';')));
    }

    [Test]
    public void Split_OnAnotherElementType_ReturnsRangesIntoTheSource() {
        ReadOnlySpan<int> numbers = [1, 0, 2, 3, 0];
        var ranges = new List<(int Start, int End)>();
        foreach (var range in numbers.Split(0))
            ranges.Add((range.Start.Value, range.End.Value));

        Assert.That(ranges, Is.EqualTo(new[] { (0, 1), (2, 4), (5, 5) }));
    }
}
