---
title: The Error Model
description: The Error record, ErrorLevel, well-known codes, the static factories, and how exceptions ride along with errors.
order: 2
tags: [errors]
sources:
  - Errors/
---

# The Error Model

`Error` is the record carried by every failed [result](error-or.md): a description of what went
wrong, a severity level, a numeric code, a UTC timestamp, and optionally the exception that
caused it. It lives in `Vecerdi.Extensions.UnityCore.Errors` and is deliberately a plain C#
`record` — no hierarchy of error subclasses, no interfaces to implement. What distinguishes one
error from another is its data:

```csharp
public record Error(
    string Description,
    ErrorLevel Level,
    int Code,
    DateTimeOffset Timestamp,
    Exception? Exception = null
);
```

You almost never call this constructor directly; the static factories below fill in the code
and timestamp for you. But because it is a record, everything records give you applies: value
equality over the positional members, `with` expressions for producing a modified copy (say,
escalating `Level` while keeping the rest), and a readable `ToString()`.

> [!NOTE]
> `Timestamp` participates in record equality, so two errors created by separate factory calls
> compare unequal (barring identical clock readings) even when the description, level, and code
> all match. Compare the members you care about, not whole errors.

The `ToString()` output is worth knowing because errors are logged constantly. The record
overrides `PrintMembers` to format the timestamp as `yyyy-MM-dd HH:mm:ss.fff` (invariant
culture) instead of the default `DateTimeOffset` rendering, so a logged error reads:

```
Error { Description = No subtitle file found, Level = Error, Code = 7, Timestamp = 2023-01-01 12:00:00.000 }
```

MediaVault's service layer leans on this — an error is passed straight to the logger as a
structured value and the formatting takes care of itself:

```csharp
if (movieDetailsResult.TryGetError(out var error)) {
    logger.LogWarning("Failed to fetch movie details from TMDB for ID {TmdbId}: {Error}", tmdbId, error);
    return error;
}
```

Note that `Exception` is not part of the printed output; it rides along as data (see
[below](#exceptions-ride-along)).

## Levels

`ErrorLevel` classifies how bad the failure is:

| Level | Meaning |
|---|---|
| `None` | Not an error; rarely used |
| `Warning` | Recoverable or expected; worth noting, not worth alarming |
| `Error` | The operation failed; the default for almost every factory |
| `Unexpected` | A failure the code did not anticipate — typically a caught exception |

Every factory accepts a `level` parameter, so a caller can downgrade a cancellation to a
`Warning` when it's routine (`Error.Cancelled("User dismissed the dialog.", ErrorLevel.Warning)`)
or escalate when it isn't.

## Codes

`Code` is an open `int` space, not a closed enum: the package reserves a handful of well-known
values in `CommonErrorCodes`, and your own domain is free to define more without touching the
package.

| Constant | Value |
|---|---|
| `CommonErrorCodes.None` | 0 |
| `CommonErrorCodes.Cancelled` | 1 |
| `CommonErrorCodes.Unexpected` | 2 |
| `CommonErrorCodes.Timeout` | 3 |
| `CommonErrorCodes.InvalidArgument` | 4 |
| `CommonErrorCodes.InvalidOperation` | 5 |
| `CommonErrorCodes.Failure` | 6 |
| `CommonErrorCodes.NotFound` | 7 |

One consequence of the open space: HTTP errors (below) use the status code itself as the
error code, so code `404` means "HTTP Not Found" while code `7` means the package's own
`NotFound`. Match on the code that fits where the error came from.

## The static factories

Each well-known code has a matching factory on `Error` that stamps `DateTimeOffset.UtcNow` and
takes the same three parameters — a required description, an optional level, an optional
exception:

| Factory | Code | Default level |
|---|---|---|
| `Error.Cancelled(...)` | `Cancelled` | `Error` |
| `Error.Unexpected(...)` | `Unexpected` | **`Unexpected`** |
| `Error.Timeout(...)` | `Timeout` | `Error` |
| `Error.InvalidArgument(...)` | `InvalidArgument` | `Error` |
| `Error.InvalidOperation(...)` | `InvalidOperation` | `Error` |
| `Error.Failure(...)` | `Failure` | `Error` |
| `Error.NotFound(...)` | `NotFound` | `Error` |

`Unexpected` is the one exception to the default-level rule: it defaults to
`ErrorLevel.Unexpected`, matching its role as the "a real exception happened" error — it's what
`WrapExceptions` produces at the [exception boundary](error-or.md#exceptions-at-the-boundary).

Every factory also has a generic overload — `Error.NotFound<T>(...)` — that returns an
`ErrorOr<T>` directly instead of a bare `Error`, for spots where the implicit conversion can't
kick in. A real example from MediaVault's TMDB client, where the `catch` block must produce the
method's `ErrorOr<T>` and type inference needs the help:

```csharp
using Cysharp.Threading.Tasks;
using Vecerdi.Extensions.UnityCore.Errors;

private async UniTask<ErrorOr<T>> MakeRequestAsync<T>(string url, CancellationToken cancellationToken) {
    try {
        var response = await m_HttpClient.GetAsync(url, cancellationToken);
        if (!response.IsSuccessStatusCode) {
            return Error.HttpError(response.StatusCode, $"Failed to make request: {response.ReasonPhrase}");
        }

        var json = await response.Content.ReadAsStringAsync();
        return JsonSerializer.Deserialize<T>(json, m_JsonOptions)!;
    } catch (JsonException e) {
        return Error.Failure<T>("Failed to deserialize search results", exception: e);
    }
}
```

## HTTP errors

`Error.HttpError(HttpStatusCode statusCode, string? description, ...)` is the factory for
failures that arrive with an HTTP status. It differs from the others in two ways: the error
code is the status cast to `int` (`404`, `503`, …) rather than a `CommonErrorCodes` value, and
the description is nullable — pass `null` and it falls back to the status name
(`statusCode.ToString()`, e.g. `"NotFound"` for 404). Like the rest, it has a generic
`HttpError<T>` overload returning `ErrorOr<T>`.

## Converting to results

An `Error` converts implicitly to any `ErrorOr<T>` or `ErrorOrVoid`, which covers the normal
`return error;` flow. For the places where no implicit conversion target exists — passing a
failed result as an argument, a ternary against a success value of a different inferred type —
`Error` carries two explicit converters:

```csharp
using Vecerdi.Extensions.UnityCore.Errors;

var error = Error.Timeout("Metadata request took longer than 30 seconds.");

ErrorOrVoid voidResult = error.OrVoid();
ErrorOr<MovieDetails> typedResult = error.Or<MovieDetails>();
```

These do exactly what the implicit conversions do — wrap the same error record, allocating
nothing new — they just give the compiler an explicit type to work with.

## Exceptions ride along

`Exception` exists so that converting an exception into an error loses nothing. Whoever catches
the original exception attaches it (`Error.Failure("...", exception: e)`, or automatically via
`WrapExceptions`), and it travels inside the record wherever the result propagates. The package
itself reads it in two places: `ErrorOr<T>.Value` and `Unwrap` both throw
`InvalidOperationException` with `Error.Exception` as the *inner* exception when called on a
failed result, so even a crash at the end of a long result chain still points back at the root
cause. For everything else — logging, telemetry, debugging — it's ordinary data: check
`error.Exception is not null` and log it alongside the description.

## See also

- [ErrorOr](error-or.md) — the result types that carry these errors, and the extensions for
  composing them.
