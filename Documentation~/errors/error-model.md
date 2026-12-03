---
title: The Error Model
description: The Error record, its factory methods, ErrorLevel, the common error codes, and how errors compare and print.
order: 2
tags: [errors]
sources:
  - Core/Errors/Error.cs
  - Core/Errors/ErrorLevel.cs
  - Core/Errors/CommonErrorCodes.cs
  - Core/Errors/ErrorOr.cs
  - Core/Errors/ErrorOrExtensions.cs
  - Extensions/ErrorOrAsyncExtensions.cs
  - Tests/Errors/ErrorTests.cs
---

# The Error Model

An `Error` describes one failure: what went wrong, how serious it is, a numeric code to branch
on, when it happened, and the exception behind it if there was one. It is what a failed
[result](error-or.md) holds. You create one with a factory method and return it from a method
whose return type is `ErrorOr<T>` or `ErrorOrVoid`.

`Error`, `ErrorLevel` and `CommonErrorCodes` are in the `Vecerdi.Extensions.UnityCore.Errors`
namespace.

```csharp
using System.Collections.Generic;
using UnityEngine;
using Vecerdi.Extensions.UnityCore.Errors;

public sealed class Inventory {
    private readonly Dictionary<string, int> m_Counts = new();

    public ErrorOr<int> Remove(string itemId, int count) {
        if (count <= 0) {
            return Error.InvalidArgument("The count has to be positive");
        }

        if (!m_Counts.TryGetValue(itemId, out var owned)) {
            return Error.NotFound($"No '{itemId}' in the inventory");
        }

        if (owned < count) {
            return Error.InvalidOperation($"Only {owned} '{itemId}' left", ErrorLevel.Warning);
        }

        m_Counts[itemId] = owned - count;
        return owned - count;
    }
}

// The caller branches on the code:
var result = inventory.Remove("potion", 1);
if (result.TryGetError(out var error)) {
    if (error.Code == CommonErrorCodes.NotFound) {
        Debug.Log("You have no potions");
    } else {
        Debug.LogWarning(error.Description);
    }
}
```

## Members

`Error` is a record with five properties:

| Member | Description |
|---|---|
| `Description` | A `string` that says what went wrong |
| `Level` | An `ErrorLevel` that says how serious the failure is |
| `Code` | An `int` that identifies the kind of failure |
| `Timestamp` | A `DateTimeOffset` for when the error was created |
| `Exception` | The exception that caused the error, or `null` |

The constructor takes the five values in that order, and `Exception` is optional. The factory
methods are shorter, because they fill in `Code` and `Timestamp`.

Because `Error` is a record, a `with` expression makes a copy with some properties changed:
`error with { Level = ErrorLevel.Warning }`.

## Factory methods

Each factory is a static method on `Error`. It sets `Timestamp` to `DateTimeOffset.UtcNow` and
`Code` to the value in the table.

| Factory | Code | Default level |
|---|---|---|
| `Error.Cancelled` | `CommonErrorCodes.Cancelled` | `Error` |
| `Error.Unexpected` | `CommonErrorCodes.Unexpected` | `Unexpected` |
| `Error.Timeout` | `CommonErrorCodes.Timeout` | `Error` |
| `Error.InvalidArgument` | `CommonErrorCodes.InvalidArgument` | `Error` |
| `Error.InvalidOperation` | `CommonErrorCodes.InvalidOperation` | `Error` |
| `Error.Failure` | `CommonErrorCodes.Failure` | `Error` |
| `Error.NotFound` | `CommonErrorCodes.NotFound` | `Error` |
| `Error.Offline` | `CommonErrorCodes.Offline` | `Warning` |
| `Error.HttpError` | The HTTP status code as an `int` | `Error` |

All except `HttpError` have the same parameters:

```csharp
Error.Timeout(string description, ErrorLevel level = ErrorLevel.Error, Exception? exception = null)
```

`level` replaces the default level. `exception` attaches the exception that caused the failure:

```csharp
try {
    return JsonUtility.FromJson<PlayerProfile>(json);
} catch (ArgumentException e) {
    return Error.Failure("The profile file is not valid JSON", exception: e);
}
```

`HttpError` takes the status first:

```csharp
Error.HttpError(HttpStatusCode statusCode, string? description, ErrorLevel level = ErrorLevel.Error, Exception? exception = null)
```

`description` is required but can be `null`. The description is then the name of the status, for
example `"NotFound"` for `HttpStatusCode.NotFound`.

Every factory also has a generic form with the same parameters, such as
`Error.NotFound<T>(...)` and `Error.HttpError<T>(...)`. It returns the error as an `ErrorOr<T>`.
Use it where the compiler has no target type to convert an `Error` to, such as a `var`
declaration.

## Levels

`ErrorLevel` has four values, in this order: `None`, `Warning`, `Error`, `Unexpected`.

The package sets a level only through the defaults in the table above, and does not act on it.
What each level means to your code is yours to decide, for example which log level an error is
written at.

## Codes

`CommonErrorCodes` holds the codes the factories use, as `int` constants:

| Constant | Value |
|---|---|
| `None` | 0 |
| `Cancelled` | 1 |
| `Unexpected` | 2 |
| `Timeout` | 3 |
| `InvalidArgument` | 4 |
| `InvalidOperation` | 5 |
| `Failure` | 6 |
| `NotFound` | 7 |
| `Offline` | 8 |

`Code` is a plain `int`, so you can define codes of your own and pass them to the constructor:

```csharp
public static class InventoryErrorCodes {
    public const int InventoryFull = 1000;
}

var error = new Error("The inventory is full", ErrorLevel.Warning, InventoryErrorCodes.InventoryFull, DateTimeOffset.UtcNow);
```

> [!NOTE]
> `Error.HttpError` uses the HTTP status as the code, so an HTTP 404 has `Code` 404, and
> `Error.NotFound` has `Code` 7. Pick your own codes so that they do not collide with the common
> codes or with the HTTP status codes you expect.

## Equality

Two errors are equal when all five properties are equal. That includes `Timestamp`, and
`Exception`, which is compared by reference.

Each factory call reads the clock, so two errors made by separate calls are normally not equal,
even with the same description, level and code. A copy of an error is equal to the original.

To test whether two errors are the same kind of failure, compare `Code`:

```csharp
if (error.Code == CommonErrorCodes.Offline) {
    ShowOfflineBanner();
}
```

## Text form

`ToString()` prints the description, level, code and timestamp. The timestamp is formatted as
`yyyy-MM-dd HH:mm:ss.fff` with the invariant culture, without the offset. The exception is not
printed.

```
Error { Description = No 'potion' in the inventory, Level = Error, Code = 7, Timestamp = 2023-01-01 12:00:00.000 }
```

## Turning an error into a result

An `Error` converts implicitly to any `ErrorOr<T>` and to `ErrorOrVoid`, which is what makes
`return error;` work in the example. Two methods do the same conversion explicitly:

| Member | Description |
|---|---|
| `Or<T>()` | Returns the error as an `ErrorOr<T>` |
| `OrVoid()` | Returns the error as an `ErrorOrVoid` |

## The attached exception

The package reads `Exception` in two places. `ErrorOr<T>.Value` and the `Unwrap` extension
methods throw `InvalidOperationException` when the result holds an error, and they pass the
error's `Exception` as the `InnerException`.

`WrapExceptions` fills it in. It turns an exception thrown by a task into an `Error.Unexpected`
whose `Description` is the exception's message and whose `Exception` is the exception. See
[Exceptions](error-or.md#exceptions).

## See also

- [ErrorOr](error-or.md): the result types that hold an error, and the extensions for working
  with them.
