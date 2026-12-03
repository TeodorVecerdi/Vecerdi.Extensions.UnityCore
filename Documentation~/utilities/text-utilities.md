---
title: Text utilities
description: ValueStringBuilder builds a string in a stack or pooled buffer, and HexConverter converts between bytes and hex text.
order: 4
tags: [utilities, text]
sources:
  - Core/Text/ValueStringBuilder.cs
  - Core/HexConverter.cs
  - Tests/HexConverterTests.cs
---

# Text utilities

This page covers two types. `ValueStringBuilder` builds a string without allocating a
`StringBuilder`. `HexConverter` converts between bytes and hexadecimal text.

## ValueStringBuilder

A `ValueStringBuilder` collects characters in a buffer you give it, usually one on the stack. If
the text outgrows the buffer, it continues in an array rented from `ArrayPool<char>.Shared`. Use
it to build short strings in code that runs often, where the only allocation you want is the
final string.

It is in the `Vecerdi.Extensions.UnityCore.Text` namespace.

```csharp
using System;
using Vecerdi.Extensions.UnityCore.Text;

public static class InventoryLabels {
    public static string FormatStack(string itemName, int count) {
        var builder = new ValueStringBuilder(stackalloc char[64]);
        builder.Append(itemName);
        builder.Append(" x");

        Span<char> digits = stackalloc char[11];
        count.TryFormat(digits, out var written);
        builder.Append(digits[..written]);

        return builder.ToString(); // "Potion x12"
    }
}
```

There are two constructors. `new ValueStringBuilder(Span<char>)` starts in the span you pass and
rents an array only if the text gets longer than the span. `new ValueStringBuilder(int)` rents
an array of at least that capacity straight away.

`ValueStringBuilder` is a `ref struct`. It cannot be stored in a field, captured by a lambda, or
kept across an `await`. Pass it to other methods with `ref`, because a copy does not see what
the original appends afterwards.

### Finishing

End every use of a builder with `ToString()`, `TryCopyTo` or `Dispose()`. Each of them returns
the rented array to the pool, if there is one, and resets the builder to empty.

> [!WARNING]
> `ToString()` and `TryCopyTo` empty the builder. A second `ToString()` returns an empty string.
> Spans you got earlier from `AsSpan`, `RawChars` or `AppendSpan` may point into an array that
> the pool has already given to other code, so do not use them after any of the three calls.

Calling `Dispose()` again after one of these calls does nothing, so a `try`/`finally` that
disposes the builder is safe in a method that also calls `ToString()`.

### Members

| Member | Description |
|---|---|
| `Append(char)`, `Append(string?)`, `Append(ReadOnlySpan<char>)` | Adds a character, a string or a span. A `null` string adds nothing |
| `Append(char, int)` | Adds a character the given number of times |
| `AppendSpan(int)` | Adds that many characters and returns them as a `Span<char>` for you to fill |
| `Insert(int, char, int)` | Inserts a character the given number of times at an index |
| `Insert(int, string?)` | Inserts a string at an index. `null` inserts nothing |
| `Length` | The number of characters. Set it to a smaller number to cut the text, or to `0` to start again |
| `Capacity` | The size of the current buffer |
| `EnsureCapacity(int)` | Grows the buffer to at least the given capacity |
| `this[int]` | A reference to the character at an index, for reading or writing |
| `AsSpan()`, `AsSpan(int)` | The text so far, or the text from a start index |
| `AsSpan(int, int)` | The given number of characters from a start index |
| `AsSpan(bool)`, `GetPinnableReference(bool)` | With `true`, writes a `'\0'` after the text first. The terminator is not counted in `Length` |
| `GetPinnableReference()` | Allows `fixed (char* p = builder)` |
| `RawChars` | The whole buffer, including the part after `Length` |
| `ToString()` | Returns the text as a string, then disposes the builder |
| `TryCopyTo(Span<char>, out int)` | Copies the text to a span if it fits, then disposes the builder whether it fitted or not |
| `Dispose()` | Returns the rented array, if any, and resets the builder |

> [!NOTE]
> `Length`, the indexer and `EnsureCapacity` check their argument with `Debug.Assert` only.
> Passing a value that is out of range is not reported reliably. `AsSpan(int, int)` checks
> against the buffer and not against `Length`, so it can return characters that were never
> written.

## HexConverter

`HexConverter` is a static class in the `Vecerdi.Extensions.UnityCore` namespace. It writes
bytes as hexadecimal text, two characters per byte, and reads such text back.

```csharp
using Vecerdi.Extensions.UnityCore;

var bytes = new byte[] { 0x00, 0x0A, 0x1F, 0xFF };

var upper = HexConverter.ToString(bytes);                            // "000A1FFF"
var lower = HexConverter.ToString(bytes, HexConverter.Casing.Lower); // "000a1fff"
var back = HexConverter.FromHexString("000a1fff");                   // 00 0A 1F FF
```

| Member | Description |
|---|---|
| `ToString(ReadOnlySpan<byte>, Casing)` | The bytes as a hex string. The casing is `Casing.Upper` unless you pass `Casing.Lower` |
| `FromHexString(string)` | The bytes of a hex string, as a new array. An empty string gives an empty array |
| `TryConvertFromHexString(ReadOnlySpan<char>, Span<byte>)` | Decodes into a span you provide. Returns `false` if it meets a character that is not a hex digit |
| `ToCharsBuffer(byte, Span<char>, int, Casing)` | Writes the two characters of one byte into a span, at the given index (`0` by default) |

Reading accepts upper-case and lower-case digits, also mixed.

`FromHexString` throws `FormatException` if the string has an odd length or contains a character
that is not a hex digit.

`TryConvertFromHexString` does not allocate. The caller has to pass an even number of characters
and a byte span of exactly half that length. These two conditions are checked with
`Debug.Assert` only. When it returns `false`, the bytes before the bad character have already
been written to the span.

## See also

- [String extensions](../extensions/string-extensions.md): `ToSlug` and `Indent`.
- [Span extensions](../extensions/span-extensions.md): splitting a span without allocating.
