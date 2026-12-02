---
title: Text utilities
description: ValueStringBuilder, an allocation-conscious ref struct string builder, and HexConverter for byte/hex-string conversion.
order: 4
tags: [utilities, text]
sources:
  - Core/Text/ValueStringBuilder.cs
  - Core/HexConverter.cs
---

# Text utilities

Two low-level text helpers live in this package: `ValueStringBuilder`, a port of the .NET
runtime's internal string builder for allocation-sensitive formatting, and `HexConverter`, a
fast converter between byte spans and hex strings. Both trade a little care at the call site
for zero (or near-zero) intermediate allocation.

## ValueStringBuilder

`ValueStringBuilder` (in `Vecerdi.Extensions.UnityCore.Text`) is the .NET runtime's internal
builder made public: a `ref struct` that assembles a string in a caller-supplied stack buffer
and transparently upgrades to `ArrayPool<char>` arrays when it outgrows it. Reach for it in hot
paths where a `StringBuilder` allocation per call would show up — per-frame label formatting,
tight parsing loops — and where the typical result is small enough to start on the stack.

```csharp
using Vecerdi.Extensions.UnityCore.Text;

public static string FormatTimestamp(TimeSpan time) {
    var builder = new ValueStringBuilder(stackalloc char[16]);
    builder.Append(time.Hours.ToString("D2"));
    builder.Append(':');
    builder.Append(time.Minutes.ToString("D2"));
    builder.Append(':');
    builder.Append(time.Seconds.ToString("D2"));
    return builder.ToString(); // also disposes the builder
}
```

The two constructors pick the initial storage: `new ValueStringBuilder(stackalloc char[N])`
starts on the stack and only touches the pool if the content outgrows `N`;
`new ValueStringBuilder(int initialCapacity)` rents from the pool immediately. Growth doubles
the capacity (or jumps straight to the required size if doubling isn't enough), copying into a
newly rented array and returning the previous one to the pool.

| Member | Description |
|---|---|
| `Length` | Current character count; settable, so `Length = 0` resets without clearing storage |
| `Capacity` / `EnsureCapacity(int)` | Current storage size and explicit pre-growth |
| `Append(char)` / `Append(char, int)` / `Append(string?)` / `Append(ReadOnlySpan<char>)` | Append one char, a repeated char, a string (null is a no-op), or a span |
| `AppendSpan(int length)` | Reserves `length` chars and returns the writable span — fill it yourself |
| `Insert(int, char, int)` / `Insert(int, string?)` | Insert a repeated char or a string at an index |
| `this[int]` | `ref char` access to a written character |
| `AsSpan()` / `AsSpan(int)` / `AsSpan(int, int)` / `AsSpan(bool terminate)` | Read-only views of the content; the `terminate` overload guarantees a trailing `'\0'` after `Length` |
| `RawChars` | The entire underlying storage, including unwritten capacity |
| `GetPinnableReference()` | Lets the builder be used directly in a `fixed` statement |
| `ToString()` | Copies the content into a new string, then disposes the builder |
| `TryCopyTo(Span<char>, out int)` | Copies into a destination span, then disposes the builder — on success *and* on failure |
| `Dispose()` | Returns the pooled array (if any) and resets the builder to `default` |

> [!WARNING]
> `ToString()` and `TryCopyTo` dispose the builder as a side effect: the pooled array goes back
> to `ArrayPool<char>.Shared` and the builder resets to an empty `default`. Calling `ToString()`
> twice returns `""` the second time; appending after either call silently starts a new, empty
> builder; and any span you obtained earlier from `AsSpan`/`RawChars`/`AppendSpan` may now
> observe an array that the pool has handed to someone else. Treat these two methods as
> terminal, extract everything you need before calling them, and never touch previously
> obtained spans afterwards.

`Dispose` itself is idempotent — it resets the builder before returning the array, so a `using`
pattern combined with a terminal `ToString()` doesn't double-return to the pool. Because it is
a `ref struct`, the builder lives on the stack only: you can't store it in a field, capture it
in a lambda, or use it across an `await`.

> [!NOTE]
> Bounds checks on `Length`, the indexer, and `EnsureCapacity` are `Debug.Assert`-based, as in
> the upstream runtime source: in release builds an out-of-range index surfaces as the span's
> own `IndexOutOfRangeException` at best. This is a sharp tool by design.

## HexConverter

`HexConverter` (in the root `Vecerdi.Extensions.UnityCore` namespace) converts between bytes
and hex text without intermediate allocations — encoding uses `stackalloc` for inputs of 16
bytes or fewer, and the branch-free per-byte encoding from the .NET runtime.

```csharp
using Vecerdi.Extensions.UnityCore;

var hash = HexConverter.ToString(sha256Bytes, HexConverter.Casing.Lower); // "9f86d0..."
var bytes = HexConverter.FromHexString("000A1FFF");                       // [0x00, 0x0A, 0x1F, 0xFF]
```

| Member | Description |
|---|---|
| `ToString(ReadOnlySpan<byte>, Casing)` | Encodes bytes as hex; `Casing.Upper` (default) or `Casing.Lower` |
| `FromHexString(string)` | Decodes a hex string to a new byte array; empty input yields an empty array |
| `TryConvertFromHexString(ReadOnlySpan<char>, Span<byte>)` | Decodes into a caller-provided buffer; `false` on the first non-hex character |
| `ToCharsBuffer(byte, Span<char>, int, Casing)` | Encodes a single byte as two chars at an offset in an existing buffer |

`FromHexString` throws `FormatException` in exactly two cases: an odd-length input, and any
non-hex character (both cases are covered by `Tests/HexConverterTests.cs`). Decoding is
case-insensitive — `"aF3b"` decodes the same as `"AF3B"`.

`TryConvertFromHexString` is the non-throwing, non-allocating form, with two preconditions the
caller owns: the character span's length must be even, and the byte span must be exactly half
that length. Both are checked only by `Debug.Assert`. On an invalid character it stops and
returns `false`, leaving the bytes decoded so far in the destination's prefix and the rest of
the destination untouched.
