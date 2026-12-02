---
title: Errors
description: Result-based error handling — the ErrorOr result types and the Error record they carry.
order: 0
tags: [index, errors]
---

# Errors

The errors area is the package's answer to "how do operations fail?": expected failures travel
as values, not exceptions. A method that can fail returns [`ErrorOr<T>`](error-or.md) (or
`ErrorOrVoid` when there is no value), and the failure case carries an
[`Error`](error-model.md) record with a description, a severity level, a numeric code, a
timestamp, and optionally the exception that caused it.

The two halves are deliberately small. The result structs add no allocation on the success
path and force callers to acknowledge failure before touching the value; the error record is a
plain C# `record` with static factories for the common cases, so producing a well-formed error
is a one-liner. Extensions cover composition — mapping values, discarding them, and converting
between result-land and exception-land at the boundaries where they meet.

This pattern is used pervasively in service layers, so the samples in this area mirror real call
sites: `UniTask<ErrorOr<T>>` signatures, `TryGetError` early returns, and errors propagated
upward unchanged.

## Articles

| Article | What it covers |
|---|---|
| [ErrorOr](error-or.md) | Producing, consuming, and composing results; async pipelines; exception boundaries |
| [The error model](error-model.md) | The `Error` record, `ErrorLevel`, well-known codes, and the static factories |

## Types at a glance

| Type | Documented in |
|---|---|
| `ErrorOr<T>`, `ErrorOrVoid` | [ErrorOr](error-or.md) |
| `ErrorOrExtensions`, `ErrorOrAsyncExtensions` | [ErrorOr](error-or.md) |
| `Error`, `ErrorLevel`, `CommonErrorCodes` | [The error model](error-model.md) |
