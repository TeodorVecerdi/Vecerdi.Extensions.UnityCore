---
title: Language codes
description: LanguageCodeConverter -- converting between 2-letter ISO 639-1 codes, both 3-letter ISO 639-2 forms and English language names.
order: 5
tags: [utilities]
sources:
  - Core/Utilities/LanguageCodeConverter.cs
  - Tests/LanguageCodeConverterTests.cs
---

# Language codes

Media containers tag audio and subtitle tracks with 3-letter ISO 639-2 language codes
(`eng`, `fre`, `deu`), while .NET's `CultureInfo` and most UI-facing APIs want the 2-letter
ISO 639-1 form (`en`, `fr`, `de`). `LanguageCodeConverter` (in
`Vecerdi.Extensions.UnityCore.Utilities`) converts between them, and to an English name. It
covers every language that has a 2-letter code — 183 of them — in both 3-letter forms where a
language has two (`fra` and `fre` are both French).

```csharp
using Vecerdi.Extensions.UnityCore.Utilities;

LanguageCodeConverter.ToIso639_1("eng");   // "en"
LanguageCodeConverter.ToIso639_1("FRE");   // "fr"  (case does not matter)
LanguageCodeConverter.ToIso639_1("en-US"); // "en"  (only the language of a tag counts)
LanguageCodeConverter.ToIso639_1("xyz");   // "xyz" (unknown codes pass through, lowercased)
```

It is a mapping, not a model of languages: it does not validate tags, know scripts or regions,
or translate names. The table is fixed data in the source file rather than the runtime's
culture data, so it gives the same answers on every platform and runtime, and needs nothing
from the engine (the assembly is `Vecerdi.Extensions.Core`).

## How input is read

Every method reads its argument the same way:

1. Surrounding whitespace is ignored.
2. Only the part before the first `-` or `_` counts, so `en-US`, `en_us` and `zh-Hans-CN`
   reduce to their language.
3. Letter case does not matter.

What is left is looked up as a 2-letter code, a 3-letter code in either form, or one of a
handful of retired codes that old files and software still use (`iw` for Hebrew, `in` for
Indonesian, `mo` and `mol` for Romanian, `scc` and `scr` for Serbian and Croatian).

## ToIso639_1

`ToIso639_1(string?)` always returns something to store or compare:

| Input | Result |
|---|---|
| A known language | Its 2-letter code |
| A known code without a 2-letter form (`und`, `mul`, `zxx`, `mis`) | The 3-letter code, lowercased |
| Anything else — an unknown code, a name like `"English"` | The language part of the input, lowercased |
| Null or whitespace | The input, unchanged |

The `[return: NotNullIfNotNull]` annotation tells the compiler that a non-null argument yields a
non-null result. The method never throws, which makes it safe to run over whatever a demuxer
reports. When you need to know whether the code was recognized, use the methods below.

## Lookups that say whether they succeeded

| Member | Description |
|---|---|
| `TryGetTwoLetterCode(string?, out string?)` | The ISO 639-1 code; `false` for an unknown code and for one without a 2-letter form |
| `TryGetThreeLetterCode(string?, out string?, bool bibliographic = false)` | The ISO 639-2 code; see below for the two forms |
| `TryGetEnglishName(string?, out string?)` | The English name: `"French"`, `"Norwegian Bokmål"`, `"Undetermined"` |
| `IsSupported(string?)` | Whether `ToIso639_1` would convert the code — the same as `TryGetTwoLetterCode` succeeding |
| `GetSupportedThreeLetterCodes()` | Every 3-letter code that converts, in both forms |
| `GetSupportedTwoLetterCodes()` | Every 2-letter code, each once |

The two `GetSupported*` methods return read-only lists that are built once.

### The two 3-letter forms

Twenty languages have two ISO 639-2 codes. The *terminology* form derives from the language's
own name (`fra`, `deu`, `zho`) and is also its ISO 639-3 code; the *bibliographic* form derives
from the English name (`fre`, `ger`, `chi`) and is what Matroska files carry. Both are accepted
as input everywhere. `TryGetThreeLetterCode` returns the terminology form unless asked for the
other:

```csharp
LanguageCodeConverter.TryGetThreeLetterCode("fr", out var code);                      // "fra"
LanguageCodeConverter.TryGetThreeLetterCode("fr", out code, bibliographic: true);     // "fre"
LanguageCodeConverter.TryGetThreeLetterCode("en", out code, bibliographic: true);     // "eng" — only one form
```

## Choices the table makes

- **Filipino is read as Tagalog.** `fil` has no 2-letter code of its own; it is the standardized
  form of Tagalog, so it converts to `tl`. It keeps its own 3-letter code and name:
  `TryGetEnglishName("fil")` is `"Filipino"`, while `"tl"` names Tagalog.
- **`rom` is not Romanian.** It is Romany, which has no 2-letter code, so it passes through
  unconverted. Romanian's codes are `ron` and `rum`.
- **Names follow ISO 639** (`"Bengali"`, `"Swahili"`, `"Zulu"`), which differ in places from the
  names a platform's culture data uses (`"Bangla"`, `"Kiswahili"`, `"isiZulu"`).
