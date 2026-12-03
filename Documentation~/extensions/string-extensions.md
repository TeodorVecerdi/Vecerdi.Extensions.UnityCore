---
title: String extensions
description: ToSlug builds a URL-friendly slug from text, and Indent adds leading spaces to each line of a block.
order: 2
tags: [extensions, strings]
sources:
  - Core/Extensions/StringExtensions.cs
  - Tests/StringExtensionsTests.cs
---

# String extensions

`StringExtensions` has two methods. `ToSlug` turns text such as a title into a slug: lowercase
ASCII letters and digits joined by single hyphens. Use it for file names, URLs and lookup keys.
`Indent` adds leading spaces to each line of a string. Use it when you nest one block of text
inside another, for example in a log message or a generated file.

They are in the `Vecerdi.Extensions.UnityCore.Extensions` namespace.

```csharp
using Vecerdi.Extensions.UnityCore.Extensions;

var title = "Potion of Héaling (Large)";
var key = title.ToSlug(); // "potion-of-healing-large"

var details = "weight: 0.5\nvalue: 120";
var entry = $"{key}:\n{details.Indent(2)}";
// potion-of-healing-large:
//   weight: 0.5
//   value: 120
```

## ToSlug

```csharp
public static string ToSlug(this string input)
```

`ToSlug` goes through the input once and handles each character by these rules:

| Character | Result |
|---|---|
| An ASCII letter or digit | Kept, in lower case |
| A space, underscore or hyphen | A separator. One hyphen is written between two kept characters, however many separators are between them. None is written at the start or the end |
| A letter with accents or other marks, such as `é`, `ñ` or `Ü` | The letter without its marks |
| A Latin letter that is not a plain letter with marks | Spelled out. See the table below |
| Anything else | Dropped. This includes punctuation, symbols, tabs, line breaks and all scripts other than Latin |

A dropped character does not act as a separator, and it does not split a run of separators.

| Input | Slug |
|---|---|
| `"  Crème  Brûlée__Deluxe  "` | `creme-brulee-deluxe` |
| `"Spider-Man: Across the Spider-Verse"` | `spider-man-across-the-spider-verse` |
| `"Pan's Labyrinth"` | `pans-labyrinth` |
| `"a.b"` | `ab` |
| `"a - . - b"` | `a-b` |
| `"Straße nach Łódź"` | `strasse-nach-lodz` |
| `"日本語 title"` | `title` |
| `"!!!___---"` | (empty) |

These letters are spelled out. Where a letter has an upper-case form, that is spelled the same way:

| Letters | Spelling |
|---|---|
| `ß` | `ss` |
| `æ` | `ae` |
| `œ` | `oe` |
| `ø` | `o` |
| `đ`, `ð` | `d` |
| `þ` | `th` |
| `ł` | `l` |
| `ı` (dotless i) | `i` |
| `ħ` | `h` |
| `ŋ`, `ŉ` | `n` |
| `ĸ` | `k` |
| `ŧ` | `t` |
| `ſ` (long s) | `s` |
| `ƒ` | `f` |
| `ĳ` | `ij` |
| `ǆ`, `ǉ`, `ǌ` | `dz`, `lj`, `nj` |
| `ﬀ`, `ﬁ`, `ﬂ`, `ﬃ`, `ﬄ`, `ﬅ`, `ﬆ` | `ff`, `fi`, `fl`, `ffi`, `ffl`, `st`, `st` |

Other rules:

- A `null` or empty input gives an empty string. `ToSlug` does not throw.
- The result is empty when no character of the input is kept, for example when the input is
  only punctuation or is written in another script. Check for an empty result if you need a
  usable key.
- The result does not depend on the current culture.
- If the input is already a slug, the same string instance is returned.

> [!NOTE]
> `ä`, `ö` and `ü` become `a`, `o` and `u`, the same as any other letter with a mark. They do
> not become `ae`, `oe` and `ue`.

## Indent

```csharp
public static string Indent(this string input, int spaces)
```

`Indent` puts `spaces` spaces in front of each line of `input` and returns the result.

- White space at the start of the input is removed first. This includes blank lines at the
  start and the indentation of the first line. Indentation that later lines already have is
  kept, and the new spaces are added in front of it.
- An empty line stays empty. A line that holds only spaces or tabs is not empty and is
  indented.
- Lines in the result end in `\n`, also when the input used `\r\n`.
- Line breaks at the end of the input are removed.
- If `input` is `null` or empty, or `spaces` is zero or negative, `input` is returned as it is.
  For a `null` input that means `null`. `Indent` does not throw.

```csharp
"   first\r\n second\r\n".Indent(2); // "  first\n   second"
"one\n\ntwo\n".Indent(4);            // "    one\n\n    two"
```

## See also

- [Span extensions](span-extensions.md): splitting a span of characters without allocating.
- [Text utilities](../utilities/text-utilities.md): other helpers for text.
