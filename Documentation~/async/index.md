---
title: Async
description: Cancellation scopes for latest-wins async work, delayed and throttled calls built on them, and awaited-LINQ helpers.
order: 0
tags: [index, async]
---

# Async

The async area covers two related concerns: cancelling stale work when new work supersedes it,
and shaping `UniTask`-returning code so it reads like ordinary C#. [`AsyncHandler`](async-handler.md)
is the foundation — a small cancellation manager that cancels whatever it was tracking the moment
you ask it to track something new. It is the standard way MediaVault's controllers handle
re-triggered async work: type a new character in a search box, navigate to a new page, request a
new load — the previous run's `CancellationToken` is cancelled and the new run gets a fresh one.

[Delayed and throttled calls](delayed-and-throttled-calls.md) are two small structs built directly
on `AsyncHandler`: `DelayedCall` reschedules a pending action (debouncing), `ThrottledCall` limits
how often an action fires (throttling scroll handlers, seek events). Both hide their `AsyncHandler`
and cancellation plumbing behind a couple of methods.

The remaining article, [awaited LINQ](async-linq.md), has nothing to do with cancellation: it
extends `UniTask<IEnumerable<T>>` and friends with `Select`/`Where`/`OrderBy`/`ToDictionary`
variants, plus null-checking helpers for `UniTask<T?>`, so you can chain a transform after an
`await` without an intermediate local.

## Articles

| Article | What it covers |
|---|---|
| [AsyncHandler](async-handler.md) | Latest-wins cancellation scopes: `Create`, linked tokens, `Scope` disposal, the controller-field pattern |
| [Delayed and throttled calls](delayed-and-throttled-calls.md) | `DelayedCall` and `ThrottledCall`, the two structs built on `AsyncHandler` |
| [Awaited LINQ](async-linq.md) | `SelectAsync`/`WhereAsync`/`OrderByAsync`/`ToDictionaryAsync` and null-checking over `UniTask` |

## Types at a glance

| Type | Documented in |
|---|---|
| `AsyncHandler`, `AsyncHandler.Scope` | [AsyncHandler](async-handler.md) |
| `DelayedCall`, `ThrottledCall` | [Delayed and throttled calls](delayed-and-throttled-calls.md) |
| `AsyncExtensions`, `EnumerableAsyncExtensions` | [Awaited LINQ](async-linq.md) |
