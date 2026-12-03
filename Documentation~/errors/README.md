---
title: Errors
description: Result types for methods that can fail, and the Error record that describes a failure.
order: 0
tags: [index, errors]
---

# Errors

This area has the types for reporting a failure as a return value:

- An [`ErrorOr<T>`](error-or.md) is a result. It holds either a value or an error. `ErrorOrVoid`
  is the same for a method with no value to return.
- An [`Error`](error-model.md) describes the failure: a description, a level, a numeric code, a
  timestamp and, optionally, the exception that caused it.

A method that can fail for a reason its caller should handle returns a result. The caller checks
for an error with `TryGetError` and then reads the value. Extension methods convert the value of
a result, drop it, and turn thrown exceptions into errors, for both plain results and results
inside a `UniTask`.

## Articles

| Article | What it covers |
|---|---|
| [ErrorOr](error-or.md) | Returning and reading results, the extension methods, and exceptions |
| [The error model](error-model.md) | The `Error` record, its factory methods, levels, codes, equality and text form |

## Types at a glance

| Type | Documented in |
|---|---|
| `ErrorOr<T>`, `ErrorOrVoid` | [ErrorOr](error-or.md) |
| `ErrorOrExtensions`, `ErrorOrAsyncExtensions` | [ErrorOr](error-or.md) |
| `Error`, `ErrorLevel`, `CommonErrorCodes` | [The error model](error-model.md) |
