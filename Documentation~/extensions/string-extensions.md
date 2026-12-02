---
title: String extensions
description: ToSlug for URL-friendly identifiers with accents removed and Latin letters spelled out, and Indent for re-indenting multi-line text.
order: 2
tags: [extensions, strings]
sources:
  - Core/Extensions/StringExtensions.cs
  - Tests/StringExtensionsTests.cs
---

# String extensions

`StringExtensions` contains two members: `ToSlug`, which turns arbitrary text into a
URL-friendly identifier, and `Indent`, which re-indents a multi-line string. A project might use
`ToSlug` to derive slugs for routes like `/levels/{slug}` from level titles, or for shareable
links in a level browser.

```csharp
using Vecerdi.Extensions.UnityCore.Extensions;
```

## ToSlug

`ToSlug()` normalizes a string down to lowercase ASCII letters, digits, and single hyphens:

```csharp
"  Crème  Brûlée__Deluxe  ".ToSlug();  // "creme-brulee-deluxe"
"The Movie: Part 2!".ToSlug();         // "the-movie-part-2"
"Straße nach Łódź".ToSlug();           // "strasse-nach-lodz"
```

What happens to each character:

| Character | Becomes |
|---|---|
| An ASCII letter or digit | Itself, lowercased |
| A space, underscore or hyphen | A separator: one hyphen between two kept runs, however many there are in a row, and none at either end |
| A letter with accents (`é`, `ñ`, `Ü`) | The plain letter: the text is decomposed (`FormD`) and the marks are dropped |
| A Latin letter that has no plain form | Its usual spelling: `ß` → `ss`, `æ` → `ae`, `œ` → `oe`, `ø` → `o`, `ł` → `l`, `đ`/`ð` → `d`, `þ` → `th`, dotless `ı` → `i`, and the ligatures (`ﬁ` → `fi`) |
| Anything else | Nothing — punctuation, symbols, other whitespace, and every other script |

Because other characters are dropped rather than replaced, punctuation vanishes without leaving
a separator — `"Part 2!"` becomes `part-2`, not `part-2-`, and `"a.b"` becomes `ab`. Separators
with dropped characters between them still count as one: `"a - . - b"` is `a-b`.

Null or empty input returns `string.Empty`, and so does input with nothing to keep (only
symbols, or only a script that isn't Latin), so callers that need a non-empty identifier should
check the result. The result does not depend on the current culture, and a string that is
already a slug is returned as the same instance.

> [!NOTE]
> Umlauts follow the general rule, not German spelling: `ä`, `ö` and `ü` become `a`, `o` and
> `u`. Scripts other than Latin (CJK, Cyrillic, Greek) are not transliterated, so a fully
> non-Latin title slugs to the empty string.

The method makes one pass over the text into a stack buffer. ASCII input costs one allocation,
the result; text with other characters costs one more, for the decomposition.

## Indent

`Indent(int spaces)` prefixes every non-blank line with the given number of spaces. It first
trims leading whitespace from the start of the whole string, then walks it line by line using
the package's own [span splitting](span-extensions.md), trimming only `\r` and `\n` from each
line — interior indentation within a line survives. Blank lines stay blank (no trailing spaces),
line endings are normalized to `\n`, and trailing newlines are trimmed from the result:

```csharp
var block = header.Indent(4);
```

When `spaces` is zero or negative, or the input is null or empty, the original string is
returned unchanged.

## See also

- [Span extensions](span-extensions.md) — the zero-allocation `Split` that `Indent` is built on.
