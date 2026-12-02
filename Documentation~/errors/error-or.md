---
title: ErrorOr
description: The result types ErrorOr and ErrorOrVoid — returning failures as values, consuming them, and composing result-returning operations.
order: 1
tags: [errors, results]
sources:
  - Core/Errors/
  - Extensions/ErrorOrAsyncExtensions.cs
---

# ErrorOr

`ErrorOr<T>` is the package's result type: a value that is either a `T` or an
[`Error`](error-model.md), never both. Operations that can fail for *expected* reasons — a file
missing, a request timing out, a lookup with no match — return a result instead of throwing, so
failure handling is part of the method signature and the compiler reminds every caller to deal
with it. Exceptions stay reserved for bugs and truly exceptional states. This is the dominant
return type for a service layer, typically as `UniTask<ErrorOr<T>>`.

Both result types are small readonly structs: returning one allocates nothing beyond the error
record itself, and only on the failure path.

## Producing results

You rarely construct a result explicitly. `ErrorOr<T>` converts implicitly from both `T` and
`Error`, so a result-returning method reads like an ordinary method that returns early on
failure:

```csharp
using Cysharp.Threading.Tasks;
using Vecerdi.Extensions.UnityCore.Errors;

public async UniTask<ErrorOr<string>> LoadSubtitleAsync(string path, CancellationToken cancellationToken) {
    if (!File.Exists(path)) {
        return Error.NotFound($"No subtitle file at '{path}'.");
    }

    var text = await File.ReadAllTextAsync(path, cancellationToken);
    return text;
}
```

The static factories on `Error` (`NotFound`, `Timeout`, `Failure`, `InvalidArgument`, and the
rest) create errors with a matching well-known code and a UTC timestamp; the
[error model](error-model.md) article covers them in full. Each factory also has a generic
overload — `Error.NotFound<string>(...)` — that returns an `ErrorOr<string>` directly, for the
occasional spot where the implicit conversion can't kick in, such as ternaries or lambda
bodies with inferred return types.

For operations with no value to return, use `ErrorOrVoid`: it carries either an error or
nothing, and its success case is the cached `ErrorOrVoid.Success`:

```csharp
public ErrorOrVoid Validate(string id) {
    if (string.IsNullOrEmpty(id)) {
        return Error.InvalidArgument("Id must not be empty.");
    }

    return ErrorOrVoid.Success;
}
```

> [!WARNING]
> A default-constructed `ErrorOr<T>` — `default(ErrorOr<T>)`, an unassigned field, an element
> of a fresh array — is indistinguishable from *success* carrying `default(T)`: the struct
> treats "no error" as having a value. Never leave results uninitialized; always produce them
> from a value, an error, or a factory.

## Consuming results

The primary consumption idiom is `TryGetError` with an early return, which keeps the happy path
unindented and propagates the same error record upward unchanged:

```csharp
var contentResult = await m_SubtitleService.LoadSubtitleContentAsync(subtitle, cancellationToken);
if (contentResult.TryGetError(out var error)) {
    return error; // implicitly converts to this method's own ErrorOr<T>
}

var content = contentResult.Value;
```

The full surface:

| Member | Description |
|---|---|
| `IsError` / `HasValue` | Mutually exclusive state checks |
| `TryGetError(out Error?)` | `true` and the error when failed; the annotations flow non-nullability to the success path |
| `TryGetValue(out T?)` | `true` and the value when successful |
| `Value` | The value; throws `InvalidOperationException` (with the error's exception as inner) when failed |
| `Error` | The error, or `null` when successful |
| `ToNullable()` | Reshapes `ErrorOr<T>` into `ErrorOr<T?>` |

`Value` is deliberately unforgiving — read it only after a state check, or reach for `Unwrap`
(below) when you *want* a throw. `ErrorOrVoid` exposes the same `IsError`, `TryGetError`, and
`Error` members, minus everything value-related.

## Composing results

Two static classes provide the small set of combinators the codebase actually uses.
`ErrorOrExtensions` (in `Vecerdi.Extensions.UnityCore.Errors`, engine-free) works on plain
results; `ErrorOrAsyncExtensions` (in `Vecerdi.Extensions.UnityCore.Extensions`) has the forms
that take or return a `UniTask`, so a pipeline that awaits needs that second `using`. `Map`
transforms the value while passing errors through untouched:

```csharp
UniTask<ErrorOr<Texture2D>> textureTask = DownloadAsync(url, cancellationToken);

// Transform the success value; a failed download skips the lambda entirely.
UniTask<ErrorOr<Sprite>> spriteTask = textureTask.Map(CreateSprite);
```

`Map` has three shapes: synchronous on `ErrorOr<T>`, and two on `UniTask<ErrorOr<T>>` accepting
a synchronous or an async (`Func<T, UniTask<TResult>>`) transform — enough to chain an async
pipeline without unwrapping at every step.

The remaining combinators:

| Extension | Description |
|---|---|
| `Discard()` | Drops the value, turning `ErrorOr<T>` into `ErrorOrVoid` — "I only care whether it worked" |
| `Upcast<T, TBase>()` | Reshapes a result to a base type of its value, which variance doesn't allow directly |
| `Unwrap()` | Returns the value or throws `InvalidOperationException`; the boundary between result-land and exception-land |
| `WrapExceptions()` | The inverse boundary: awaits a `UniTask`, `UniTask<T>`, or `UniTask<ErrorOrVoid>` and converts any thrown exception into an `Error.Unexpected` result |

`Discard` and `Unwrap` also come in `UniTask`-lifted forms, so a caller can write
`await task.Discard()` instead of awaiting and converting in two steps.

## Exceptions at the boundary

Result-based code still meets exception-based code: Unity callbacks, third-party libraries,
`SocketException` from a network stack. `WrapExceptions` converts at that boundary so the
interior of your service stays exception-free:

```csharp
public UniTask<ErrorOr<byte[]>> FetchAsync(string url, CancellationToken cancellationToken) {
    // Any exception from the HTTP layer becomes an Error.Unexpected carrying it.
    return m_Http.GetBytesAsync(url, cancellationToken).WrapExceptions();
}
```

The original exception is preserved on `Error.Exception`, so nothing is lost for logging — see
[the error model](error-model.md) for how errors carry exceptions, levels, and codes.

In the opposite direction, `Unwrap` deliberately re-enters exception-land. Use it where a
failure is genuinely unrecoverable and you want the throw — startup code, tests, tool scripts —
not as a shortcut around handling.

## See also

- [The error model](error-model.md) — the `Error` record, `ErrorLevel`, well-known codes, and
  the static factories.
