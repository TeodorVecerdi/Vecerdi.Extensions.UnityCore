using System;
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

    [TestCase("The Lord of the Rings: The Fellowship of the Ring", "the-lord-of-the-rings-the-fellowship-of-the-ring")]
    [TestCase("Spider-Man: Across the Spider-Verse", "spider-man-across-the-spider-verse")]
    [TestCase("L\u00E9on: The Professional", "leon-the-professional")]
    [TestCase("Pan's Labyrinth", "pans-labyrinth")]
    [TestCase("WALL\u00B7E", "walle")]
    [TestCase("Se7en", "se7en")]
    [TestCase("a - . - b", "a-b")]
    [TestCase("a.b", "ab")]
    [TestCase("\t tabs\tand\nnewlines \n", "tabsandnewlines")]
    [TestCase("\u00C0\u00C9\u00CE\u00D5\u00DC \u00E7\u00F1", "aeiou-cn")]
    [TestCase("e\u0301 with a combining mark", "e-with-a-combining-mark")]
    [TestCase("\u65E5\u672C\u8A9E title", "title")]
    [TestCase("\u041A\u0438\u043D\u043E 2", "2")] // another script is dropped, not spelled out
    [TestCase("", "")]
    [TestCase("   ", "")]
    public void ToSlug_KeepsLowercaseLettersAndDigits_JoinedBySingleHyphens(string input, string expected) {
        Assert.That(input.ToSlug(), Is.EqualTo(expected));
    }

    [TestCase("\u0130stanbul", "istanbul")] // capital I with a dot: a capital I once the dot is taken off
    [TestCase("\u212Aelvin", "kelvin")] // the Kelvin sign
    [TestCase("\u212Bngstrom", "angstrom")] // the Angstrom sign
    public void ToSlug_LowercasesALetterThatOnlyAppearsOnceItsMarksAreGone(string input, string expected) {
        Assert.That(input.ToSlug(), Is.EqualTo(expected));
    }

    [TestCase("Stra\u00DFe", "strasse")]
    [TestCase("STRA\u1E9EE", "strasse")]
    [TestCase("\u00C6on Flux", "aeon-flux")]
    [TestCase("C\u0153ur", "coeur")]
    [TestCase("Bl\u00E5b\u00E6rsyltet\u00F8y", "blabaersyltetoy")]
    [TestCase("\u0141\u00F3d\u017A", "lodz")]
    [TestCase("\u0130stanbul K\u0131rm\u0131z\u0131s\u0131", "istanbul-kirmizisi")]
    [TestCase("\u00DE\u00F3r \u00F0", "thor-d")]
    [TestCase("\u0110okovi\u0107", "dokovic")]
    [TestCase("o\uFB03ce \uFB01lm", "office-film")]
    [TestCase("\u01FF", "o")] // o with a stroke and an acute: the acute comes off, the stroke is spelled out
    public void ToSlug_SpellsOutLatinLettersThatAreNotAPlainLetterWithMarks(string input, string expected) {
        Assert.That(input.ToSlug(), Is.EqualTo(expected));
    }

    [Test]
    public void ToSlug_OfASlug_IsTheSameString() {
        const string slug = "the-matrix-1999";

        Assert.That(slug.ToSlug(), Is.SameAs(slug));
    }

    [Test]
    public void ToSlug_HandlesInputLongerThanItsStackBuffer() {
        var input = string.Join(" ", System.Linq.Enumerable.Repeat("\u00C9clair", 200));
        var expected = string.Join("-", System.Linq.Enumerable.Repeat("eclair", 200));

        Assert.That(input.ToSlug(), Is.EqualTo(expected));
    }

    [Test]
    public void ToSlug_HasRoomForEveryLetterToBeSpelledOut() {
        // 100 characters that each become three, more than the stack buffer holds.
        Assert.That(new string('\uFB03', 100).ToSlug(), Is.EqualTo(string.Concat(System.Linq.Enumerable.Repeat("ffi", 100))));
        Assert.That(new string('\uFB03', 85).ToSlug(), Has.Length.EqualTo(255));
        Assert.That(new string('\uFB03', 86).ToSlug(), Has.Length.EqualTo(258));
    }

    [Test]
    public void Indent_WithANullInput_Throws() {
        string input = null!;

        Assert.Throws<ArgumentNullException>(() => input.Indent(2));
    }

    [Test]
    public void Indent_WithNonPositiveSpaces_ReturnsOriginalInput() {
        const string input = "  first line\nsecond line";

        Assert.That(input.Indent(0), Is.EqualTo(input));
        Assert.That(input.Indent(-2), Is.EqualTo(input));
    }

    [Test]
    public void Indent_WithMultilineInput_KeepsEachLinesOwnIndentationAndBlankLines() {
        const string input = "  first line\n\nsecond line\n";

        var result = input.Indent(2);

        Assert.That(result, Is.EqualTo("    first line\n\n  second line"));
    }

    [Test]
    public void Indent_WithCrLfInput_NormalizesLineEndingsAndTreatsEveryLineTheSame() {
        const string input = "   first\r\n second\r\n";

        var result = input.Indent(2);

        Assert.That(result, Is.EqualTo("     first\n   second"));
    }

    [Test]
    public void Indent_WithNestedText_KeepsItsShape() {
        const string input = "{\n  \"name\": \"a\",\n  \"tags\": [\n    \"b\"\n  ]\n}";

        var result = input.Indent(4);

        Assert.That(result, Is.EqualTo("    {\n      \"name\": \"a\",\n      \"tags\": [\n        \"b\"\n      ]\n    }"));
    }

    [Test]
    public void Indent_WithAWhiteSpaceOnlyLine_LeavesTheLineEmpty() {
        const string input = "first\n   \nsecond";

        var result = input.Indent(2);

        Assert.That(result, Is.EqualTo("  first\n\n  second"));
    }
}
