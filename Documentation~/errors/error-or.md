---
title: ErrorOr
description: ErrorOr<T> and ErrorOrVoid, the result types a method returns when it can fail, and the extensions that work on them.
order: 1
tags: [errors, results]
sources:
  - Vecerdi.Extensions.Core/Errors/ErrorOr.cs
  - Vecerdi.Extensions.Core/Errors/ErrorOrVoid.cs
  - Vecerdi.Extensions.Core/Errors/ErrorOrExtensions.cs
  - Vecerdi.Extensions.Core/Errors/Error.cs
  - Vecerdi.Extensions.UnityCore/Extensions/ErrorOrAsyncExtensions.cs
  - Vecerdi.Extensions.UnityCore.Tests/Errors/ErrorOrTests.cs
  - Vecerdi.Extensions.UnityCore.Tests/Errors/ErrorOrVoidTests.cs
---

# ErrorOr

A result is a value that holds either what an operation produced or an [`Error`](error-model.md)
that says why it failed. A method that can fail for a reason the caller should handle, such as a
missing file or a request that timed out, returns an `ErrorOr<T>` and does not throw. Inside the
method you return either the value or an `Error`, and both convert to the result. The caller
checks the result for an error before it reads the value. A method with nothing to return uses
`ErrorOrVoid`.

Both types are in the `Vecerdi.Extensions.UnityCore.Errors` namespace.

```csharp
using System.IO;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Vecerdi.Extensions.UnityCore.Errors;

public sealed class ProfileStore {
    // Returns a profile, or an error that says why there is none.
    public async UniTask<ErrorOr<PlayerProfile>> LoadAsync(string path, CancellationToken cancellationToken) {
        if (!File.Exists(path)) {
            return Error.NotFound($"No profile at '{path}'");
        }

        var json = await File.ReadAllTextAsync(path, cancellationToken);
        return JsonUtility.FromJson<PlayerProfile>(json);
    }
}

public sealed class ProfileMenu {
    private readonly ProfileStore m_Store = new();

    // Reads the result: handles the error first, then uses the value.
    public async UniTask<ErrorOr<string>> LoadDisplayNameAsync(string path, CancellationToken cancellationToken) {
        var result = await m_Store.LoadAsync(path, cancellationToken);
        if (result.TryGetError(out var error)) {
            return error;
        }

        return result.Value.DisplayName;
    }
}
```

`PlayerProfile` is a serializable class with a `DisplayName` field. The rest of the page uses the
same two classes.

## Returning a result

`ErrorOr<T>` converts implicitly from a `T` and from an `Error`, so a method returns whichever
one it has. The factory methods on `Error` (`Error.NotFound`, `Error.Failure` and the others)
create the error. [The error model](error-model.md) lists them.

A method that returns `ErrorOrVoid` returns an `Error` on failure and `ErrorOrVoid.Success`
otherwise:

```csharp
public ErrorOrVoid Validate(PlayerProfile profile) {
    if (string.IsNullOrEmpty(profile.DisplayName)) {
        return Error.InvalidArgument("A profile needs a display name");
    }

    return ErrorOrVoid.Success;
}
```

The implicit conversions need a target type. Where there is none, such as a `var` declaration or
an argument to a generic method, use one of these:

| Member | Description |
|---|---|
| `Error.NotFound<T>(...)` and the other generic factories | Creates the error and returns it as an `ErrorOr<T>` |
| `error.Or<T>()` | Returns an existing `Error` as an `ErrorOr<T>` |
| `error.OrVoid()` | Returns an existing `Error` as an `ErrorOrVoid` |
| `new ErrorOr<T>(T)`, `new ErrorOr<T>(Error)` | The constructors behind the implicit conversions |
| `new ErrorOrVoid(Error?)` | Holds the error, or is a success when the argument is `null` |

C# does not apply a user-defined conversion from an interface type. When `T` is an interface and
the value's compile-time type is that interface, write `new ErrorOr<T>(value)`.

> [!WARNING]
> Both types are structs, and their default value is a success. `default(ErrorOr<T>)` has no
> error and its `Value` is `default(T)`, which is `null` for a reference type. Do not leave a
> result field or array element unassigned and read it later as if a method had returned it.

Creating an `ErrorOr<T>` from a `null` `Error`, with the constructor or the conversion, throws
`ArgumentNullException`.

## Reading a result

The usual pattern is the one in `LoadDisplayNameAsync` above: call `TryGetError`, return the
error if there is one, and read `Value` after that. Returning the `Error` from a method with a
different result type works, because an `Error` converts to any `ErrorOr<T>` and to
`ErrorOrVoid`.

`ErrorOr<T>` has these members:

| Member | Description |
|---|---|
| `IsError` | Whether the result holds an error |
| `HasValue` | Whether the result holds a value. Always the opposite of `IsError` |
| `Error` | The error, or `null` when the result holds a value |
| `Value` | The value. Throws `InvalidOperationException` when the result holds an error |
| `TryGetError(out Error?)` | Returns `true` and the error when the result holds one. Otherwise returns `false` and `null` |
| `TryGetValue(out T?)` | Returns `true` and the value when the result holds one. Otherwise returns `false` and `default(T)` |
| `ToNullable()` | Returns the same result as an `ErrorOr<T?>` |

The exception that `Value` throws has the error's `Exception`, if any, as its `InnerException`.

A successful `ErrorOr<T?>` can hold `null`. `HasValue` is `true` for it, because the result has
no error.

`ErrorOrVoid` has `IsError`, `Error` and `TryGetError`, which behave the same way, and the static
`ErrorOrVoid.Success`.

```csharp
var result = Validate(profile);
if (result.TryGetError(out var error)) {
    Debug.LogWarning(error.Description);
}
```

## Extensions

These extension methods are in `ErrorOrExtensions`, in the same namespace as the result types:

| Method | Description |
|---|---|
| `Map(Func<T, TResult>)` | Converts the value with the function and returns an `ErrorOr<TResult>`. An error is passed through and the function is not called |
| `Discard()` | Turns an `ErrorOr<T>` into an `ErrorOrVoid`, keeping the error and dropping the value |
| `Upcast<T, TBase>()` | Turns an `ErrorOr<T>` into an `ErrorOr<TBase>`, where `T` derives from or implements `TBase` |
| `Unwrap()` | Returns the value of an `ErrorOr<T>`, or nothing for an `ErrorOrVoid`. Throws `InvalidOperationException` when the result holds an error |

`Upcast` takes both type arguments explicitly: `result.Upcast<Sword, Item>()`.

`ErrorOrAsyncExtensions` has versions of the same methods for a `UniTask` that produces a result.
It is in the `Vecerdi.Extensions.UnityCore.Extensions` namespace, so it needs its own `using`
line. Each method awaits the task and then does what the table above says.

| Method | Applies to | Returns |
|---|---|---|
| `Map(Func<T, TResult>)` | `UniTask<ErrorOr<T>>` | `UniTask<ErrorOr<TResult>>` |
| `Map(Func<T, UniTask<TResult>>)` | `UniTask<ErrorOr<T>>` | `UniTask<ErrorOr<TResult>>`. The function's task is awaited |
| `Discard()` | `UniTask<ErrorOr<T>>` | `UniTask<ErrorOrVoid>` |
| `Unwrap()` | `UniTask<ErrorOr<T>>`, `UniTask<ErrorOrVoid>` | `UniTask<T>`, `UniTask` |
| `WrapExceptions()` | `UniTask`, `UniTask<ErrorOrVoid>` | `UniTask<ErrorOrVoid>` |
| `WrapExceptions()` | `UniTask<T>`, `UniTask<ErrorOr<T>>` | `UniTask<ErrorOr<T>>` |

With these, `LoadDisplayNameAsync` can be written without the check:

```csharp
using Vecerdi.Extensions.UnityCore.Extensions;

public UniTask<ErrorOr<string>> LoadDisplayNameAsync(string path, CancellationToken cancellationToken) {
    return m_Store.LoadAsync(path, cancellationToken).Map(profile => profile.DisplayName);
}
```

An exception thrown by the function passed to `Map` is not caught. It leaves `Map`.

## Exceptions

A result does not catch anything. In `ProfileStore.LoadAsync`, `File.ReadAllTextAsync` can still
throw, and that exception reaches the caller as usual. `WrapExceptions` awaits a task and turns
an exception it throws into an error:

```csharp
public UniTask<ErrorOr<string>> ReadTextAsync(string path, CancellationToken cancellationToken) {
    return File.ReadAllTextAsync(path, cancellationToken).AsUniTask().WrapExceptions();
}
```

The error depends on the exception:

- An `OperationCanceledException` becomes the error `Error.Cancelled` creates, with the code
  `CommonErrorCodes.Cancelled`. A cancelled task is therefore reported as a result too. To let
  cancellation propagate as an exception, check for that code and throw.
- Any other exception becomes the error `Error.Unexpected` creates, with the code
  `CommonErrorCodes.Unexpected`.

In both cases the error's `Description` is the exception's message and its `Exception` is the
exception.

On a task that already produces a result, `WrapExceptions` keeps the result's type. A
`UniTask<ErrorOr<T>>` gives a `UniTask<ErrorOr<T>>`: the task's own result is passed through,
and an exception becomes its error.

`Unwrap` goes the other way. It returns the value, and throws `InvalidOperationException` when
the result holds an error. The exception's message includes the error's text, and the error's
`Exception`, if any, is the `InnerException`. Use `Unwrap` where a
failure cannot be handled and should stop the caller, for example in a test:

```csharp
var profile = await m_Store.LoadAsync(path, cancellationToken).Unwrap();
```

## See also

- [The error model](error-model.md): the `Error` record, its factory methods and codes.
