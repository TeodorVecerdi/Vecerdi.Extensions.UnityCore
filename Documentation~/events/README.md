---
title: Events
description: Events whose handlers run in priority order, values that raise an event when they change, and the [Subscribable] generator.
order: 0
tags: [index, events]
---

# Events

This area has two types that take the place of C# `event` fields:

- A [priority event](priority-events.md) calls its handlers in priority order.
- A [`Notifiable<T>`](notifiable.md) holds a value and raises a priority event when the value
  changes.

A class keeps either one in a private field and exposes it as an `ISubscribable`, so that other
code can subscribe but only the class itself can raise the event. The `[Subscribable]` source
generator writes that public property.

## Articles

| Article | What it covers |
|---|---|
| [Priority events](priority-events.md) | The three event types, handler order, changes made during an invocation, threads, and the `[Subscribable]` generator |
| [Notifiable](notifiable.md) | `Notifiable<T>`, when a value counts as changed, and the read-only and writable interfaces |

## Types at a glance

| Type | Documented in |
|---|---|
| `PriorityEvent`, `PriorityEvent<T>`, `PriorityEvent<T1, T2>` | [Priority events](priority-events.md) |
| `ISubscribable`, `ISubscribable<T>`, `ISubscribable<T1, T2>`, `IInvokable`, `[Subscribable]` | [Priority events](priority-events.md) |
| `Notifiable<T>`, `INotifiable<T>`, `IReadOnlyNotifiable<T>` | [Notifiable](notifiable.md) |
