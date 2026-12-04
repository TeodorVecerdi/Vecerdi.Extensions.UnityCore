---
title: Utilities
description: Small independent helpers for random numbers, caching, value wrappers, text, language codes, logging, newer .NET APIs and application paths.
order: 0
tags: [index, utilities]
---

# Utilities

This area holds the package's small helpers. They do not depend on each other, so each article
can be read on its own.

Most of them are in the `Vecerdi.Extensions.Core` assembly, which has no engine references. The
exceptions are `OptionalValue<T>`, `UnityPaths` and the members of `Rand` that use engine types,
which are in `Vecerdi.Extensions.UnityCore`.

## Articles

| Article | What it covers |
|---|---|
| [Random](random.md) | The `Rand` random number API, its generators, hash-based random values, and weighted picks |
| [Caching](caching.md) | Two caches whose entries expire after a set time: one keyed, one holding a single value |
| [Value containers](value-containers.md) | `Box<T>`, a class that holds one value, and `OptionalValue<T>`, a serialized value with an on/off toggle |
| [Text utilities](text-utilities.md) | `ValueStringBuilder` for building strings in a stack or pooled buffer, and `HexConverter` for bytes and hex strings |
| [Language codes](language-codes.md) | Converting between 2-letter and 3-letter ISO 639 language codes and English language names |
| [Static loggers](logging.md) | `Loggers`, which gives an `ILogger` to code that has no service container, and keeps early entries until a destination is set |
| [Polyfills](polyfills.md) | .NET APIs that the package adds where the runtime does not have them |
| [Unity paths](unity-paths.md) | `UnityPaths`, the `Application` paths as properties that can be read from any thread |

## Types at a glance

| Type | Documented in |
|---|---|
| `Rand`, `IRandomProvider`, `RandomState`, `SplitMix64`, `Xoshiro256PlusPlus`, `RandomHash`, `WeightedRandom<T>` | [Random](random.md) |
| `InMemoryCache<TKey, TValue>`, `SingleValueCache<TValue>` | [Caching](caching.md) |
| `Box<T>`, `OptionalValue<T>` | [Value containers](value-containers.md) |
| `ValueStringBuilder`, `HexConverter` | [Text utilities](text-utilities.md) |
| `LanguageCodeConverter` | [Language codes](language-codes.md) |
| `Loggers` | [Static loggers](logging.md) |
| `Guid.CreateVersion7`, `ArgumentNullException.ThrowIfNull` and the other throw helpers, `Enum.GetValues<TEnum>`, `Stopwatch.GetElapsedTime`, `Stream.ReadExactly`, `Task.WaitAsync`, `Index`, `DistinctBy`, `MaxBy` | [Polyfills](polyfills.md) |
| `UnityPaths` | [Unity paths](unity-paths.md) |
