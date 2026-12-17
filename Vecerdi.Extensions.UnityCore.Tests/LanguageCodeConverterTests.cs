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
    [TestCase("fre", "fr")]
    [TestCase("xyz", "xyz")]
    [TestCase("English", "english")]
    [TestCase("zz", "zz")]
    public void ToIso639_1_NormalizesKnownAndUnknownCodes(string input, string expected) {
        var result = LanguageCodeConverter.ToIso639_1(input);

        Assert.That(result, Is.EqualTo(expected));
    }

    [TestCase("en-US", "en")]
    [TestCase("en_us", "en")]
    [TestCase("  pt-BR ", "pt")]
    [TestCase("zh-Hans-CN", "zh")]
    [TestCase("ENG-us", "en")]
    [TestCase("xyz-XX", "xyz")]
    public void ToIso639_1_ReadsOnlyTheLanguageOfATag(string input, string expected) {
        Assert.That(LanguageCodeConverter.ToIso639_1(input), Is.EqualTo(expected));
    }

    [TestCase("rum", "ro")] // not "rom", which is Romany and has no two-letter code
    [TestCase("ron", "ro")]
    [TestCase("rom", "rom")]
    [TestCase("mac", "mk")]
    [TestCase("mkd", "mk")]
    [TestCase("nob", "nb")]
    [TestCase("glg", "gl")]
    [TestCase("tgl", "tl")]
    [TestCase("fil", "tl")] // Filipino has no code of its own; it is read as Tagalog
    public void ToIso639_1_KnowsBothThreeLetterForms_AndTheLanguagesTheOldTableLacked(string input, string expected) {
        Assert.That(LanguageCodeConverter.ToIso639_1(input), Is.EqualTo(expected));
    }

    [TestCase("iw", "he")]
    [TestCase("in", "id")]
    [TestCase("ji", "yi")]
    [TestCase("mo", "ro")]
    [TestCase("mol", "ro")]
    [TestCase("scc", "sr")]
    [TestCase("scr", "hr")]
    public void ToIso639_1_ReadsRetiredCodesAsTheirReplacement(string input, string expected) {
        Assert.That(LanguageCodeConverter.ToIso639_1(input), Is.EqualTo(expected));
    }

    [TestCase("und")]
    [TestCase("mul")]
    [TestCase("zxx")]
    [TestCase("mis")]
    public void TheSpecialCodes_AreKnown_ButHaveNoTwoLetterCode(string code) {
        Assert.That(LanguageCodeConverter.ToIso639_1(code.ToUpperInvariant()), Is.EqualTo(code));
        Assert.That(LanguageCodeConverter.TryGetTwoLetterCode(code, out _), Is.False);
        Assert.That(LanguageCodeConverter.IsSupported(code), Is.False);
        Assert.That(LanguageCodeConverter.TryGetEnglishName(code, out var name), Is.True);
        Assert.That(name, Is.Not.Empty);
    }

    [TestCase("eng", true)]
    [TestCase("FRA", true)]
    [TestCase("en", true)]
    [TestCase("en-US", true)] // #278: the same reading of a tag as ToIso639_1
    [TestCase(" fre_CA ", true)]
    [TestCase("zz", false)]
    [TestCase("xyz", false)]
    [TestCase("English", false)]
    [TestCase("  ", false)]
    [TestCase(null, false)]
    public void IsSupported_SaysWhetherToIso639_1WouldConvert(string? input, bool expected) {
        Assert.That(LanguageCodeConverter.IsSupported(input), Is.EqualTo(expected));
    }

    [Test]
    public void TryGetTwoLetterCode_TellsAKnownLanguageFromAnUnknownCode() {
        Assert.That(LanguageCodeConverter.TryGetTwoLetterCode("ger", out var known), Is.True);
        Assert.That(known, Is.EqualTo("de"));

        Assert.That(LanguageCodeConverter.TryGetTwoLetterCode("xyz", out var unknown), Is.False);
        Assert.That(unknown, Is.Null);
    }

    [TestCase("fr", false, "fra")]
    [TestCase("fr", true, "fre")]
    [TestCase("FRE", false, "fra")]
    [TestCase("de-AT", true, "ger")]
    [TestCase("zh", true, "chi")]
    [TestCase("en", true, "eng")] // only one form: the same either way
    [TestCase("tl", false, "tgl")]
    [TestCase("fil", false, "fil")]
    [TestCase("und", false, "und")]
    public void TryGetThreeLetterCode_GivesTheFormAskedFor(string input, bool bibliographic, string expected) {
        Assert.That(LanguageCodeConverter.TryGetThreeLetterCode(input, out var code, bibliographic), Is.True);
        Assert.That(code, Is.EqualTo(expected));
    }

    [TestCase("en", "English")]
    [TestCase("fre", "French")]
    [TestCase("nb-NO", "Norwegian Bokmål")]
    [TestCase("fil", "Filipino")]
    [TestCase("tl", "Tagalog")]
    public void TryGetEnglishName_NamesTheLanguage(string input, string expected) {
        Assert.That(LanguageCodeConverter.TryGetEnglishName(input, out var name), Is.True);
        Assert.That(name, Is.EqualTo(expected));
    }

    [Test]
    public void TryGetMethods_FailOnAnUnknownCode() {
        Assert.That(LanguageCodeConverter.TryGetThreeLetterCode("xyz", out _), Is.False);
        Assert.That(LanguageCodeConverter.TryGetEnglishName("zz", out _), Is.False);
        Assert.That(LanguageCodeConverter.TryGetEnglishName(null, out _), Is.False);
    }

    [Test]
    public void GetSupportedThreeLetterCodes_ContainsBothFormsAndConvertsEachOne() {
        var supportedCodes = LanguageCodeConverter.GetSupportedThreeLetterCodes();

        Assert.That(supportedCodes, Does.Contain("eng"));
        Assert.That(supportedCodes, Does.Contain("fra"));
        Assert.That(supportedCodes, Does.Contain("fre"));
        Assert.That(supportedCodes, Does.Not.Contain("und"));
        Assert.That(supportedCodes.Distinct(StringComparer.OrdinalIgnoreCase).Count(), Is.EqualTo(supportedCodes.Count));
        Assert.That(supportedCodes.All(static code => code.Length == 3 && LanguageCodeConverter.ToIso639_1(code).Length == 2), Is.True);
    }

    [Test]
    public void GetSupportedTwoLetterCodes_ListsEveryLanguageOnce() {
        var supportedCodes = LanguageCodeConverter.GetSupportedTwoLetterCodes();

        Assert.That(supportedCodes, Does.Contain("en"));
        Assert.That(supportedCodes, Does.Contain("fr"));
        Assert.That(supportedCodes.Count, Is.EqualTo(183), "every ISO 639-1 code in use");
        Assert.That(supportedCodes.Distinct(StringComparer.OrdinalIgnoreCase).Count(), Is.EqualTo(supportedCodes.Count));
        Assert.That(supportedCodes.All(static code => LanguageCodeConverter.ToIso639_1(code) == code), Is.True);
    }

    [Test]
    public void TheTable_HasNoCodeTwice_AndOnlyLowercaseCodes() {
        var languages = LanguageCodeConverter.Languages;
        var threeLetterCodes = languages.SelectMany(static l => new[] { l.ThreeLetterCode, l.BibliographicCode }).Where(static code => code is not null).ToArray();

        Assert.That(threeLetterCodes.Distinct().Count(), Is.EqualTo(threeLetterCodes.Length));
        Assert.That(threeLetterCodes.All(static code => code!.Length == 3 && code.All(static letter => letter is >= 'a' and <= 'z')), Is.True);
        Assert.That(languages.Count(static l => l.BibliographicCode is not null), Is.EqualTo(20), "the languages ISO 639-2 gives two codes");
        Assert.That(languages.All(static l => l.EnglishName.Length > 0), Is.True);
    }

    // Every language code found in a real library's media streams, as Matroska files carry them.
    [TestCase("ara", "ar")] [TestCase("baq", "eu")] [TestCase("bul", "bg")] [TestCase("cat", "ca")] [TestCase("chi", "zh")]
    [TestCase("cze", "cs")] [TestCase("dan", "da")] [TestCase("dut", "nl")] [TestCase("eng", "en")] [TestCase("est", "et")]
    [TestCase("fin", "fi")] [TestCase("fre", "fr")] [TestCase("ger", "de")] [TestCase("glg", "gl")] [TestCase("gre", "el")]
    [TestCase("heb", "he")] [TestCase("hin", "hi")] [TestCase("hrv", "hr")] [TestCase("hun", "hu")] [TestCase("ice", "is")]
    [TestCase("ind", "id")] [TestCase("ita", "it")] [TestCase("jpn", "ja")] [TestCase("kan", "kn")] [TestCase("kor", "ko")]
    [TestCase("lav", "lv")] [TestCase("lit", "lt")] [TestCase("mac", "mk")] [TestCase("mal", "ml")] [TestCase("may", "ms")]
    [TestCase("nob", "nb")] [TestCase("nor", "no")] [TestCase("pol", "pl")] [TestCase("por", "pt")] [TestCase("rum", "ro")]
    [TestCase("rus", "ru")] [TestCase("slo", "sk")] [TestCase("slv", "sl")] [TestCase("spa", "es")] [TestCase("srp", "sr")]
    [TestCase("swe", "sv")] [TestCase("tam", "ta")] [TestCase("tel", "te")] [TestCase("tha", "th")] [TestCase("tur", "tr")]
    [TestCase("ukr", "uk")] [TestCase("vie", "vi")]
    public void ToIso639_1_ConvertsTheCodesMediaFilesUse(string input, string expected) {
        Assert.That(LanguageCodeConverter.ToIso639_1(input), Is.EqualTo(expected));
    }
}
