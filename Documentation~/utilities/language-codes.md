---
title: Language codes
description: LanguageCodeConverter -- normalizing 3-letter ISO 639-2 language codes from media files to the 2-letter ISO 639-1 codes .NET expects.
order: 5
tags: [utilities]
sources:
  - Utilities/LanguageCodeConverter.cs
  - Tests/LanguageCodeConverterTests.cs
---

# Language codes

Media containers tag audio and subtitle tracks with 3-letter ISO 639-2 language codes
(`eng`, `fre`, `deu`), while .NET's `CultureInfo` and most UI-facing APIs want the 2-letter
ISO 639-1 form (`en`, `fr`, `de`). `LanguageCodeConverter` (in
`Vecerdi.Extensions.UnityCore.Utilities`) bridges the two with a built-in mapping of roughly
80 languages — the ones that commonly appear in media files — covering both the ISO 639-2/T
and ISO 639-2/B variants where they differ (`fra` and `fre` both map to `fr`).

```csharp
using Vecerdi.Extensions.UnityCore.Utilities;

LanguageCodeConverter.ToIso639_1("eng");   // "en"
LanguageCodeConverter.ToIso639_1("FRA");   // "fr"  (matching is case-insensitive)
LanguageCodeConverter.ToIso639_1("en-US"); // "en"  (region tag stripped)
LanguageCodeConverter.ToIso639_1("xyz");   // "xyz" (unknown codes pass through, lowercased)
```

## ToIso639_1

`ToIso639_1(string?)` is the workhorse. It normalizes its input in this order:

1. Null or whitespace-only input is returned unchanged — the `[return: NotNullIfNotNull]`
   annotation means the compiler knows a non-null argument yields a non-null result.
2. The input is trimmed, then cut at the first `-` or `_` when the separator is not the first
   character — so region-tagged inputs like `"en-US"` or `"en_us"` reduce to their language
   part before conversion.
3. A 2-letter code is returned lowercased, as-is: it is assumed to already be ISO 639-1.
4. A 3-letter code found in the mapping (case-insensitively) returns its 2-letter equivalent.
5. Anything else — an unknown 3-letter code, a full language name like `"English"` — falls
   through and is returned lowercased.

The fallback in step 5 returns the *stripped, lowercased* form, not the raw input:
`"xyz-XX"` comes back as `"xyz"`. The method never throws and never returns null for non-null
input, which makes it safe to run over whatever a demuxer reports. All of the above is pinned
down by `Tests/LanguageCodeConverterTests.cs`.

## Querying support

| Member | Description |
|---|---|
| `IsSupported(string?)` | `true` for any 2-letter code, or a 3-letter code present in the mapping |
| `GetSupportedThreeLetterCodes()` | Every 3-letter key in the mapping, including both /T and /B aliases |
| `GetSupportedTwoLetterCodes()` | The distinct 2-letter codes the mapping produces |

`IsSupported` mirrors the conversion contract loosely, not exactly: any 2-letter input counts
as supported without validation (`"zz"` returns `true`), and — unlike `ToIso639_1` — it does
*not* strip region tags first, so `IsSupported("en-US")` is `false` even though
`ToIso639_1("en-US")` converts happily. Treat it as "is this exact trimmed code a known
shape", and call `ToIso639_1` on the stripped form if you need the region-tolerant answer.

Both `GetSupported*` methods return a fresh copy on every call, so callers can't corrupt the
internal mapping — but cache the result if you query it in a loop.
