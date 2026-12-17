---
title: Language codes
description: LanguageCodeConverter converts between two-letter and three-letter language codes and gives a language's English name.
order: 5
tags: [utilities]
sources:
  - Vecerdi.Extensions.Core/Utilities/LanguageCodeConverter.cs
  - Vecerdi.Extensions.Core/Utilities/LanguageCodeConverter.Tables.cs
  - Vecerdi.Extensions.UnityCore.Tests/LanguageCodeConverterTests.cs
---

# Language codes

`LanguageCodeConverter` converts between the codes a language goes by: the two letters of
ISO 639-1 (`fr`), the three letters of ISO 639-2 (`fra` or `fre`), and the English name
(`French`). Use it when language codes arrive in mixed forms, for example from the audio and
subtitle tracks of media files, and you want to store or compare them in one form.

It is a static class in the `Vecerdi.Extensions.UnityCore.Utilities` namespace. It covers the
183 languages that have a two-letter code. Its table is part of the class, so the results are
the same on every platform.

```csharp
using Vecerdi.Extensions.UnityCore.Utilities;

LanguageCodeConverter.ToIso639_1("eng");   // "en"
LanguageCodeConverter.ToIso639_1("FRE");   // "fr"
LanguageCodeConverter.ToIso639_1("pt-BR"); // "pt"
LanguageCodeConverter.ToIso639_1("xyz");   // "xyz", because the code is not known
```

## How input is read

Every method reads its argument in the same way:

- Whitespace at the start and end is ignored.
- Only the part before the first `-` or `_` is used, so `en-US`, `en_us` and `zh-Hans-CN` are
  read as `en`, `en` and `zh`. The rest of the tag is not checked.
- Upper and lower case are treated the same.

The remaining text is looked up as a two-letter code, as a three-letter code in either of its
forms, or as one of these withdrawn codes:

| Withdrawn code | Read as |
|---|---|
| `iw` | `he` (Hebrew) |
| `in` | `id` (Indonesian) |
| `ji` | `yi` (Yiddish) |
| `jw` | `jv` (Javanese) |
| `mo`, `mol` | `ro` (Romanian) |
| `scc` | `sr` (Serbian) |
| `scr` | `hr` (Croatian) |

Language names are not accepted as input. `"English"` is an unknown code.

## Converting to a two-letter code

`ToIso639_1(string?)` always returns a string you can store or compare, also for input it does
not know. It never throws.

| Input | Result |
|---|---|
| A code of a language that has a two-letter code | The two-letter code |
| `und`, `mul`, `zxx` or `mis`, which have no two-letter code | The same three-letter code, in lower case |
| An unknown code | The part of the input that was looked up, in lower case |
| `null`, an empty string or whitespace | The input, unchanged |

To find out whether a code was recognized, use `IsSupported` or one of the `TryGet` methods.

## Lookups

| Member | Description |
|---|---|
| `TryGetTwoLetterCode(string?, out string?)` | Gets the two-letter code. Returns `false` for an unknown code and for a code without a two-letter form |
| `TryGetThreeLetterCode(string?, out string?, bool bibliographic = false)` | Gets the three-letter code. Returns `false` for an unknown code |
| `TryGetEnglishName(string?, out string?)` | Gets the English name, such as `French` or `Norwegian Bokmål`. Returns `false` for an unknown code |
| `IsSupported(string?)` | Whether `TryGetTwoLetterCode` would succeed |
| `GetSupportedTwoLetterCodes()` | Every two-letter code, each once |
| `GetSupportedThreeLetterCodes()` | Every three-letter code that converts to a two-letter code, including both forms and the withdrawn codes |

All returned codes are lower case. When a `TryGet` method returns `false`, its `out` value is
`null`. `null`, empty and whitespace input count as unknown.

`und`, `mul`, `zxx` and `mis` have a three-letter code and a name (`Undetermined`,
`Multiple languages`, `No linguistic content`, `Uncoded languages`), and no two-letter code.

## The two three-letter forms

Twenty languages have two ISO 639-2 codes: a terminology code (`fra`, `deu`, `zho`) and a
bibliographic code (`fre`, `ger`, `chi`). Matroska files use the bibliographic code. Both are
accepted as input. `TryGetThreeLetterCode` returns the terminology code unless you pass
`bibliographic: true`:

```csharp
LanguageCodeConverter.TryGetThreeLetterCode("fr", out var code);                  // "fra"
LanguageCodeConverter.TryGetThreeLetterCode("fr", out code, bibliographic: true); // "fre"
LanguageCodeConverter.TryGetThreeLetterCode("en", out code, bibliographic: true); // "eng", the only form
```

## Special cases

- **Filipino.** `fil` has no two-letter code of its own and converts to `tl`, the code of
  Tagalog. `TryGetEnglishName("fil")` gives `Filipino`, and `TryGetThreeLetterCode("fil")` gives
  `fil`. For `tl` they give `Tagalog` and `tgl`.
- **`rom`.** This code is not in the table, so `ToIso639_1("rom")` returns `rom`. The codes for
  Romanian are `ro`, `ron` and `rum`.

## See also

- [Utilities](README.md): the other utility pages.
