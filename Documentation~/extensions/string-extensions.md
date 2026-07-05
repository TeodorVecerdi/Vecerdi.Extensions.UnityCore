---
title: String extensions
description: ToSlug for URL-friendly identifiers with accent stripping, and Indent for re-indenting multi-line text.
order: 2
tags: [extensions, strings]
sources:
  - Extensions/StringExtensions.cs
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
```

The pipeline, in order:

1. Null, empty, or whitespace-only input returns `string.Empty` immediately.
2. Trim, then lowercase with `ToLowerInvariant`.
3. Replace spaces and underscores with hyphens.
4. Strip accents and diacritics: the string is normalized to `FormD` (decomposing `é` into `e`
   plus a combining accent), every `NonSpacingMark` character is dropped, and the result is
   recomposed to `FormC`.
5. Remove every remaining character that is not an ASCII letter, digit, or hyphen.
6. Collapse runs of consecutive hyphens into one, then trim leading and trailing hyphens.

Because step 5 removes rather than replaces, punctuation vanishes without leaving a separator —
`"Part 2!"` becomes `part-2`, not `part-2-`. Input consisting only of symbols slugs to the empty
string, so callers that need a non-empty identifier should check the result.

> [!NOTE]
> Accent stripping only handles characters that decompose into a base letter plus combining
> marks. Scripts without such decompositions (CJK, Cyrillic, Greek) are removed entirely by
> step 5, so a fully non-Latin title slugs to the empty string.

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
