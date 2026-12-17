---
title: The Error Model
description: The Error record, its factory methods, the common error codes, and how errors compare and print.
order: 2
tags: [errors]
sources:
  - Vecerdi.Extensions.Core/Errors/Error.cs
  - Vecerdi.Extensions.Core/Errors/CommonErrorCodes.cs
  - Vecerdi.Extensions.Core/Errors/ErrorOr.cs
  - Vecerdi.Extensions.Core/Errors/ErrorOrExtensions.cs
  - Vecerdi.Extensions.UnityCore/Extensions/ErrorOrAsyncExtensions.cs
  - Vecerdi.Extensions.UnityCore.Tests/Errors/ErrorTests.cs
---

# The Error Model

An `Error` describes one failure: what went wrong, a numeric code to branch on, when it happened, and the exception behind it if there was one. It is what a failed
[result](error-or.md) holds. You create one with a factory method and return it from a method
whose return type is `ErrorOr<T>` or `ErrorOrVoid`.

`Error` and `CommonErrorCodes` are in the `Vecerdi.Extensions.UnityCore.Errors`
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
            return Error.InvalidOperation($"Only {owned} '{itemId}' left");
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

`Error` is a sealed record with four properties:

| Member | Description |
|---|---|
| `Description` | A `string` that says what went wrong |
| `Code` | An `int` that identifies the kind of failure |
| `Timestamp` | A `DateTimeOffset` for when the error was created |
| `Exception` | The exception that caused the error, or `null` |

The constructor takes the four values in that order, and `Exception` is optional. The factory
methods are shorter, because they fill in `Code` and `Timestamp`.

Because `Error` is a record, a `with` expression makes a copy with some properties changed:
`error with { Description = "Could not save the profile" }`.

## Factory methods

Each factory is a static method on `Error`. It sets `Timestamp` to `DateTimeOffset.UtcNow` and
`Code` to the value in the table.

| Factory | Code |
|---|---|
| `Error.Cancelled` | `CommonErrorCodes.Cancelled` |
| `Error.Unexpected` | `CommonErrorCodes.Unexpected` |
| `Error.Timeout` | `CommonErrorCodes.Timeout` |
| `Error.InvalidArgument` | `CommonErrorCodes.InvalidArgument` |
| `Error.InvalidOperation` | `CommonErrorCodes.InvalidOperation` |
| `Error.Failure` | `CommonErrorCodes.Failure` |
| `Error.NotFound` | `CommonErrorCodes.NotFound` |
| `Error.Offline` | `CommonErrorCodes.Offline` |
| `Error.HttpError` | The HTTP status code as an `int` |

All except `HttpError` have the same parameters:

```csharp
Error.Timeout(string description, Exception? exception = null)
```

`exception` attaches the exception that caused the failure:

```csharp
try {
    return JsonUtility.FromJson<PlayerProfile>(json);
} catch (ArgumentException e) {
    return Error.Failure("The profile file is not valid JSON", exception: e);
}
```

`HttpError` takes the status first:

```csharp
Error.HttpError(HttpStatusCode statusCode, string? description, Exception? exception = null)
```

`description` is required but can be `null`. The description is then the name of the status, for
example `"NotFound"` for `HttpStatusCode.NotFound`.

Every factory also has a generic form with the same parameters, such as
`Error.NotFound<T>(...)` and `Error.HttpError<T>(...)`. It returns the error as an `ErrorOr<T>`.
Use it where the compiler has no target type to convert an `Error` to, such as a `var`
declaration.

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

var error = new Error("The inventory is full", InventoryErrorCodes.InventoryFull, DateTimeOffset.UtcNow);
```

> [!NOTE]
> `Error.HttpError` uses the HTTP status as the code, so an HTTP 404 has `Code` 404, and
> `Error.NotFound` has `Code` 7. Pick your own codes so that they do not collide with the common
> codes or with the HTTP status codes you expect.

## Equality

Two errors are equal when all four properties are equal. That includes `Timestamp`, and
`Exception`, which is compared by reference.

Each factory call reads the clock, so two errors made by separate calls are normally not equal,
even with the same description and code. A copy of an error is equal to the original.

To test whether two errors are the same kind of failure, compare `Code`:

```csharp
if (error.Code == CommonErrorCodes.Offline) {
    ShowOfflineBanner();
}
```

## Text form

`ToString()` prints the description, code and timestamp. The timestamp is formatted as
`yyyy-MM-dd HH:mm:ss.fff` with the invariant culture, without the offset. The exception is not
printed.

```
Error { Description = No 'potion' in the inventory, Code = 7, Timestamp = 2023-01-01 12:00:00.000 }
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
