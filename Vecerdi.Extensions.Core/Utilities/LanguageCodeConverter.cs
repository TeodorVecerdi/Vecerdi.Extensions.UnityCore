using System.Diagnostics.CodeAnalysis;

namespace Vecerdi.Extensions.UnityCore.Utilities;

/// <summary>
/// Converts between the codes a language goes by: the two letters of ISO 639-1 (<c>fr</c>), the three of
/// ISO 639-2 in both its forms (<c>fra</c>, and <c>fre</c> as libraries and media files write it), and its English
/// name. Covers every language that has a two-letter code.
/// </summary>
/// <remarks>
/// <para>
/// Every method reads its input the same way: surrounding whitespace is ignored, letter case does not matter, and
/// only the part before the first <c>-</c> or <c>_</c> counts, so <c>en-US</c>, <c>en_us</c> and <c>ENG</c> are all
/// English. A full language tag is not validated beyond that.
/// </para>
/// <para>
/// The table is fixed data in this file, not the runtime's culture data, so the answers are the same on every
/// platform and runtime.
/// </para>
/// </remarks>
public static partial class LanguageCodeConverter {
    private static readonly Dictionary<string, Language> s_ByCode = new(StringComparer.OrdinalIgnoreCase);
    private static readonly string[] s_TwoLetterCodes;
    private static readonly string[] s_ThreeLetterCodes;

    static LanguageCodeConverter() {
        var twoLetterCodes = new List<string>();
        var threeLetterCodes = new List<string>();
        foreach (var language in Languages) {
            // The first language to claim a code keeps it: "tl" is Tagalog, though Filipino converts to it too.
            if (language.TwoLetterCode is { } two && s_ByCode.TryAdd(two, language)) {
                twoLetterCodes.Add(two);
            }

            s_ByCode.Add(language.ThreeLetterCode, language);
            if (language.BibliographicCode is { } bibliographic) {
                s_ByCode.Add(bibliographic, language);
            }

            if (language.TwoLetterCode is not null) {
                threeLetterCodes.Add(language.ThreeLetterCode);
                if (language.BibliographicCode is not null) {
                    threeLetterCodes.Add(language.BibliographicCode);
                }
            }
        }

        foreach (var (retired, current) in RetiredCodes) {
            s_ByCode.Add(retired, s_ByCode[current]);
            if (retired.Length == 3) {
                threeLetterCodes.Add(retired);
            }
        }

        s_TwoLetterCodes = twoLetterCodes.ToArray();
        s_ThreeLetterCodes = threeLetterCodes.ToArray();
    }

    /// <summary>
    /// The two-letter code for a language code or tag. A code this class does not know is returned as it was given,
    /// without its region and lowercased, so the result is always something to store or compare; use
    /// <see cref="TryGetTwoLetterCode"/> to tell the two apart.
    /// </summary>
    /// <param name="languageCode">A two- or three-letter code, with or without a region: <c>eng</c>, <c>FR</c>, <c>pt-BR</c>.</param>
    /// <returns>
    /// The two-letter code; for a language that has none (<c>und</c>), its three-letter code; for anything unknown,
    /// the input's language part lowercased. Null or blank input is returned unchanged.
    /// </returns>
    [return: NotNullIfNotNull(nameof(languageCode))]
    public static string? ToIso639_1(string? languageCode) {
        if (string.IsNullOrWhiteSpace(languageCode)) {
            return languageCode;
        }

        var primary = PrimaryLanguage(languageCode);
        if (s_ByCode.TryGetValue(primary, out var language)) {
            return language.TwoLetterCode ?? language.ThreeLetterCode;
        }

        return primary.ToLowerInvariant();
    }

    /// <summary>Gets the two-letter (ISO 639-1) code of a language, when the language is known and has one.</summary>
    public static bool TryGetTwoLetterCode(string? languageCode, [NotNullWhen(true)] out string? twoLetterCode) {
        twoLetterCode = Find(languageCode)?.TwoLetterCode;
        return twoLetterCode is not null;
    }

    /// <summary>Gets the three-letter (ISO 639-2) code of a language, when the language is known.</summary>
    /// <param name="languageCode">A two- or three-letter code, with or without a region.</param>
    /// <param name="threeLetterCode">The code, lowercase.</param>
    /// <param name="bibliographic">
    /// Which of the two forms to give for the twenty languages that have two: the terminology form (<c>fra</c>,
    /// <c>deu</c>, <c>zho</c>), which is also the ISO 639-3 code, or when true the bibliographic one (<c>fre</c>,
    /// <c>ger</c>, <c>chi</c>), which is what Matroska files carry.
    /// </param>
    public static bool TryGetThreeLetterCode(string? languageCode, [NotNullWhen(true)] out string? threeLetterCode, bool bibliographic = false) {
        var language = Find(languageCode);
        threeLetterCode = language is null ? null : bibliographic ? language.BibliographicCode ?? language.ThreeLetterCode : language.ThreeLetterCode;
        return threeLetterCode is not null;
    }

    /// <summary>Gets the English name of a language, when the language is known: "French", "Norwegian Bokmål".</summary>
    public static bool TryGetEnglishName(string? languageCode, [NotNullWhen(true)] out string? englishName) {
        englishName = Find(languageCode)?.EnglishName;
        return englishName is not null;
    }

    /// <summary>
    /// Whether <see cref="ToIso639_1"/> would convert this code: it names a known language that has a two-letter code.
    /// </summary>
    public static bool IsSupported(string? languageCode) => TryGetTwoLetterCode(languageCode, out _);

    /// <summary>Every three-letter code that converts to a two-letter one, in both forms where a language has two.</summary>
    public static IReadOnlyList<string> GetSupportedThreeLetterCodes() => s_ThreeLetterCodes;

    /// <summary>Every two-letter code, each once.</summary>
    public static IReadOnlyList<string> GetSupportedTwoLetterCodes() => s_TwoLetterCodes;

    private static Language? Find(string? languageCode) {
        return string.IsNullOrWhiteSpace(languageCode) ? null : s_ByCode.GetValueOrDefault(PrimaryLanguage(languageCode));
    }

    /// <summary>The language part of a code or tag: trimmed, and cut at the first hyphen or underscore.</summary>
    private static string PrimaryLanguage(string languageCode) {
        var span = languageCode.AsSpan().Trim();
        var separator = span.IndexOfAny('-', '_');
        if (separator > 0) {
            span = span[..separator];
        }

        // Nearly every input is a bare code already, and then there is nothing to copy.
        return span.Length == languageCode.Length ? languageCode : span.ToString();
    }

    /// <summary>A language as the table lists it. Codes are lowercase.</summary>
    /// <param name="TwoLetterCode">ISO 639-1; null for the few entries that have none.</param>
    /// <param name="ThreeLetterCode">ISO 639-2 in its terminology form, which is also the ISO 639-3 code.</param>
    /// <param name="BibliographicCode">ISO 639-2 in its bibliographic form, where it differs.</param>
    /// <param name="EnglishName">The name to show.</param>
    internal sealed record Language(string? TwoLetterCode, string ThreeLetterCode, string? BibliographicCode, string EnglishName);
}
