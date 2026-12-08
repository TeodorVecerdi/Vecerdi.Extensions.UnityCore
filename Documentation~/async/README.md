---
title: Async
description: Cancelling an operation when it is started again, delayed and throttled calls, and LINQ-style methods for sequences returned by a task.
order: 0
tags: [index, async]
---

# Async

This area has three groups of helpers for asynchronous code:

- An [`AsyncHandler`](async-handler.md) cancels the previous run of an operation when the
  operation is started again, so that only the latest run completes.
- A [`DelayedCall`](delayed-and-throttled-calls.md) runs an action after a delay that restarts on
  every call. A [`ThrottledCall`](delayed-and-throttled-calls.md#throttledcall) runs an action at
  most once per interval.
- The [async LINQ helpers](async-linq.md) apply `Where`, `Select`, `OrderBy`, `ToList` and
  similar methods to a sequence that a `UniTask`, a `ValueTask` or a `Task` returns, and check a
  task's result for `null`.

The asynchronous code in this area uses [UniTask](https://github.com/Cysharp/UniTask)
(`Cysharp.Threading.Tasks`).

## Articles

| Article | What it covers |
|---|---|
| [AsyncHandler](async-handler.md) | Scopes, linked tokens, cancelling, and what disposing a scope does |
| [Delayed and throttled calls](delayed-and-throttled-calls.md) | `DelayedCall` and `ThrottledCall`, the thread they need, and how they handle exceptions |
| [Async LINQ helpers](async-linq.md) | The methods of `EnumerableAsyncExtensions` and the source types each accepts, and the null checks in `AsyncExtensions` |

## Types at a glance

| Type | Documented in |
|---|---|
| `AsyncHandler`, `AsyncHandler.Scope` | [AsyncHandler](async-handler.md) |
| `DelayedCall`, `ThrottledCall` | [Delayed and throttled calls](delayed-and-throttled-calls.md) |
| `EnumerableAsyncExtensions`, `AsyncExtensions` | [Async LINQ helpers](async-linq.md) |
