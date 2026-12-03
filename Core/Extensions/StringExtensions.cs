using System.Buffers;

namespace Vecerdi.Extensions.UnityCore.Extensions;

/// <summary>
/// Extension methods for string manipulation and formatting.
/// </summary>
public static class StringExtensions {
    private const int SlugStackLimit = 256;

    /// <summary>
    /// Converts a string to a URL-friendly slug: lowercase ASCII letters and digits, in runs joined by single hyphens.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Letters lose their accents (<c>é</c> becomes <c>e</c>) and are lowercased.</item>
    /// <item>A space, underscore or hyphen separates two runs; several in a row, or with dropped characters between
    /// them, count as one, and none is kept at either end.</item>
    /// <item>Latin letters that are no plain letter with marks on it are spelled out: <c>ß</c> as <c>ss</c>,
    /// <c>æ</c> as <c>ae</c>, <c>ø</c> as <c>o</c>, <c>ł</c> as <c>l</c>, dotless <c>ı</c> as <c>i</c>, and so on.</item>
    /// <item>Everything else is dropped, including every other script.</item>
    /// </list>
    /// The result does not depend on the current culture. A string that is already a slug is returned as it is.
    /// </remarks>
    /// <param name="input">The input string to convert.</param>
    /// <returns>A URL-friendly slug; empty when nothing of the input can be kept.</returns>
    public static string ToSlug(this string input) {
        if (string.IsNullOrEmpty(input))
            return string.Empty;

        // Only a string with something outside ASCII needs decomposing, which splits an accented letter into the
        // letter and its marks; the marks are then dropped below like any other character that is not kept.
        // A character becomes at most one of the slug, unless it is spelled out, which takes up to three ("ffi").
        var source = input.AsSpan();
        var capacity = source.Length;
        if (!IsAscii(source)) {
            source = input.Normalize(NormalizationForm.FormD);
            capacity = source.Length * MaxTransliterationLength;
        }

        char[]? rented = null;
        var buffer = capacity <= SlugStackLimit ? stackalloc char[SlugStackLimit] : rented = ArrayPool<char>.Shared.Rent(capacity);
        try {
            var length = 0;
            var separatorPending = false;
            foreach (var c in source) {
                if (c is ' ' or '_' or '-') {
                    // Written only once a kept character follows, so none leads, trails or doubles up.
                    separatorPending = length > 0;
                } else if (c <= 0x7F) {
                    AppendToSlug(buffer, ref length, ref separatorPending, c);
                } else if (Transliterate(c) is { } spelling) {
                    foreach (var letter in spelling) {
                        AppendToSlug(buffer, ref length, ref separatorPending, letter);
                    }
                }
            }

            var slug = buffer[..length];
            return slug.SequenceEqual(input) ? input : new string(slug);
        } finally {
            if (rented is not null) {
                ArrayPool<char>.Shared.Return(rented);
            }
        }
    }

    /// <summary>Adds a character to the slug if it is an ASCII letter or digit, lowercased, after the separator that is due.</summary>
    private static void AppendToSlug(Span<char> buffer, ref int length, ref bool separatorPending, char c) {
        if (c is >= 'A' and <= 'Z') {
            c = (char)(c | 0x20);
        }

        if (c is not (>= 'a' and <= 'z' or >= '0' and <= '9')) {
            return;
        }

        if (separatorPending) {
            buffer[length++] = '-';
            separatorPending = false;
        }

        buffer[length++] = c;
    }

    private const int MaxTransliterationLength = 3;

    /// <summary>
    /// How a Latin letter is spelled in ASCII when taking its marks off does not get there: it is a letter of its
    /// own (ø, ł, ß) or two letters drawn as one (æ, ﬁ). Null for everything else. Letters with marks need no entry:
    /// decomposing leaves the plain letter, or one of these.
    /// </summary>
    private static string? Transliterate(char c) => c switch {
        '\u00DF' or '\u1E9E' => "ss", // ß ẞ
        '\u00E6' or '\u00C6' => "ae", // æ Æ
        '\u0153' or '\u0152' => "oe", // œ Œ
        '\u00F8' or '\u00D8' => "o", // ø Ø
        '\u0111' or '\u0110' or '\u00F0' or '\u00D0' => "d", // đ Đ ð Ð
        '\u00FE' or '\u00DE' => "th", // þ Þ
        '\u0142' or '\u0141' => "l", // ł Ł
        '\u0131' => "i", // ı
        '\u0127' or '\u0126' => "h", // ħ Ħ
        '\u014B' or '\u014A' or '\u0149' => "n", // ŋ Ŋ ŉ
        '\u0138' => "k", // ĸ
        '\u0167' or '\u0166' => "t", // ŧ Ŧ
        '\u017F' => "s", // ſ
        '\u0192' => "f", // ƒ
        '\u0133' or '\u0132' => "ij", // ĳ Ĳ
        '\u01C4' or '\u01C5' or '\u01C6' => "dz", // Ǆ ǅ ǆ
        '\u01C7' or '\u01C8' or '\u01C9' => "lj", // Ǉ ǈ ǉ
        '\u01CA' or '\u01CB' or '\u01CC' => "nj", // Ǌ ǋ ǌ
        '\uFB00' => "ff", // ﬀ
        '\uFB01' => "fi", // ﬁ
        '\uFB02' => "fl", // ﬂ
        '\uFB03' => "ffi", // ﬃ
        '\uFB04' => "ffl", // ﬄ
        '\uFB05' or '\uFB06' => "st", // ﬅ ﬆ
        _ => null,
    };

    private static bool IsAscii(ReadOnlySpan<char> text) {
        foreach (var c in text) {
            if (c > 0x7F) {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Puts <paramref name="spaces"/> spaces in front of every line. A line keeps the indentation it already has, so
    /// text that is indented relative to its first line stays that way. A line that is empty or only white space
    /// comes out empty. Line endings become <c>\n</c>, and line breaks at the end of the text are dropped.
    /// </summary>
    /// <returns>The indented text, or <paramref name="input"/> itself when it is empty or <paramref name="spaces"/> is not positive.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="input"/> is <see langword="null"/>.</exception>
    public static string Indent(this string input, int spaces) {
        ArgumentNullException.ThrowIfNull(input);
        if (input.Length == 0 || spaces <= 0)
            return input;

        var inputSpan = input.AsSpan();
        var stringBuilder = new StringBuilder(input.Length + spaces * 4);
        foreach (var range in inputSpan.Split('\n')) {
            var line = inputSpan[range].TrimEnd('\r');
            if (!line.IsWhiteSpace()) {
                stringBuilder.Append(' ', spaces).Append(line);
            }

            stringBuilder.Append('\n');
        }

        return stringBuilder.ToString().TrimEnd('\n');
    }
}
