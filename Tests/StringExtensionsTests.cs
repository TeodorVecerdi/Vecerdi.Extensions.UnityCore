using NUnit.Framework;
using Vecerdi.Extensions.UnityCore.Extensions;

namespace Vecerdi.Extensions.UnityCore.Tests;

[TestFixture]
public sealed class StringExtensionsTests {
    [Test]
    public void ToSlug_WithAccentsSpacingAndUnderscores_NormalizesToSlug() {
        const string input = "  Crème  Brûlée__Deluxe  ";

        var result = input.ToSlug();

        Assert.That(result, Is.EqualTo("creme-brulee-deluxe"));
    }

    [Test]
    public void ToSlug_WithOnlySymbols_ReturnsEmptyString() {
        const string input = "!!!___---";

        var result = input.ToSlug();

        Assert.That(result, Is.EqualTo(string.Empty));
    }

    [Test]
    public void ToSlug_WithDuplicateHyphens_PreservesSingleSeparator() {
        const string input = "Already---Slugged__Text";

        var result = input.ToSlug();

        Assert.That(result, Is.EqualTo("already-slugged-text"));
    }

    [Test]
    public void Indent_WithNonPositiveSpaces_ReturnsOriginalInput() {
        const string input = "  first line\nsecond line";

        Assert.That(input.Indent(0), Is.EqualTo(input));
        Assert.That(input.Indent(-2), Is.EqualTo(input));
    }

    [Test]
    public void Indent_WithMultilineInput_IndentsContentAndKeepsBlankLines() {
        const string input = "  first line\n\nsecond line\n";

        var result = input.Indent(2);

        Assert.That(result, Is.EqualTo("  first line\n\n  second line"));
    }

    [Test]
    public void Indent_WithCrLfInput_NormalizesLinesAndTrimsLeadingWhitespaceOnce() {
        const string input = "   first\r\n second\r\n";

        var result = input.Indent(2);

        Assert.That(result, Is.EqualTo("  first\n   second"));
    }
}
