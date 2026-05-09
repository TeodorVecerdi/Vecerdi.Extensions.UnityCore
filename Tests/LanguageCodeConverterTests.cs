using System;
using System.Linq;
using NUnit.Framework;
using Vecerdi.Extensions.UnityCore.Utilities;

namespace Vecerdi.Extensions.UnityCore.Tests;

[TestFixture]
public sealed class LanguageCodeConverterTests {
    [Test]
    public void ToIso639_1_WithNullAndWhitespace_ReturnsOriginalValue() {
        Assert.That(LanguageCodeConverter.ToIso639_1(null), Is.Null);
        Assert.That(LanguageCodeConverter.ToIso639_1("  "), Is.EqualTo("  "));
    }

    [TestCase("EN", "en")]
    [TestCase("eng", "en")]
    [TestCase("FRA", "fr")]
    [TestCase("xyz", "xyz")]
    [TestCase("English", "english")]
    public void ToIso639_1_NormalizesKnownAndUnknownCodes(string input, string expected) {
        var result = LanguageCodeConverter.ToIso639_1(input);

        Assert.That(result, Is.EqualTo(expected));
    }

    [TestCase("zz", true)]
    [TestCase("eng", true)]
    [TestCase("FRA", true)]
    [TestCase("xyz", false)]
    [TestCase("English", false)]
    [TestCase("  ", false)]
    public void IsSupported_ReflectsCurrentContract(string input, bool expected) {
        var result = LanguageCodeConverter.IsSupported(input);

        Assert.That(result, Is.EqualTo(expected));
    }

    [Test]
    public void GetSupportedThreeLetterCodes_ContainsKnownAliases() {
        var supportedCodes = LanguageCodeConverter.GetSupportedThreeLetterCodes().ToHashSet(StringComparer.OrdinalIgnoreCase);

        Assert.That(supportedCodes, Does.Contain("eng"));
        Assert.That(supportedCodes, Does.Contain("fra"));
        Assert.That(supportedCodes, Does.Contain("fre"));
    }

    [Test]
    public void GetSupportedTwoLetterCodes_ReturnsDistinctNormalizedCodes() {
        var supportedCodes = LanguageCodeConverter.GetSupportedTwoLetterCodes().ToArray();

        Assert.That(supportedCodes, Does.Contain("en"));
        Assert.That(supportedCodes, Does.Contain("fr"));
        Assert.That(supportedCodes.Distinct(StringComparer.OrdinalIgnoreCase).Count(), Is.EqualTo(supportedCodes.Length));
    }
}
