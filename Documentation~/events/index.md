---
title: Events
description: Priority-ordered events and change notification — PriorityEvent, Notifiable<T>, and the [Subscribable] generator.
order: 0
tags: [index, events]
---

# Events

The events area gives the package two building blocks that replace raw C# `event Action` fields:
[`PriorityEvent`](priority-events.md) (in its non-generic, `<T>`, and `<T1, T2>` forms) orders
its subscribers by an explicit priority instead of subscription order, and
[`Notifiable<T>`](notifiable.md) wraps a value so that changing it raises a `PriorityEvent<T>`
automatically, with equality-checked no-ops built in. Both are consumed through `ISubscribable`,
a narrower surface than the underlying event that only allows subscribing — the type that
actually invokes the event keeps that power to itself.

Neither type is meant to be exposed on a public field directly. The companion `[Subscribable]`
source generator turns a private `PriorityEvent`/`PriorityEvent<T>`/`Notifiable<T>` field into a
public `ISubscribable`-typed property with a conventional name, which is the pattern used
throughout `Vecerdi.Extensions.UI` and MediaVault's own controllers for `Clicked`,
`HoverStateChanged`, `ValueChanged`, and similar members.

## Articles

| Article | What it covers |
|---|---|
| [Priority events](priority-events.md) | `PriorityEvent`/`PriorityEvent<T>`/`PriorityEvent<T1,T2>`, invocation order, the `ISubscribable`/`IInvokable` split, mutation during invocation, thread safety, and the `[Subscribable]` generator |
| [Notifiable](notifiable.md) | `Notifiable<T>`, `INotifiable<T>`/`IReadOnlyNotifiable<T>`, equality-checked notification, and forcing or suppressing it |

## Types at a glance

| Type | Documented in |
|---|---|
| `PriorityEvent`, `PriorityEvent<T>`, `PriorityEvent<T1, T2>` | [Priority events](priority-events.md) |
| `ISubscribable`, `ISubscribable<T>`, `ISubscribable<T1, T2>`, `IInvokable`, `[Subscribable]` | [Priority events](priority-events.md) |
| `Notifiable<T>`, `INotifiable<T>`, `IReadOnlyNotifiable<T>` | [Notifiable](notifiable.md) |
