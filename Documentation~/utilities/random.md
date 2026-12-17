---
title: Random
description: Random values from the static Rand class, reproducible sequences from a seed, coordinate hashing, weighted picks, and the generators behind them.
order: 1
tags: [utilities, random]
sources:
  - Vecerdi.Extensions.Core/Random/Rand.cs
  - Vecerdi.Extensions.Core/Random/WeightedRandom.cs
  - Vecerdi.Extensions.Core/Random/IRandomProvider.cs
  - Vecerdi.Extensions.Core/Random/RandomHash.cs
  - Vecerdi.Extensions.Core/Random/RandomState.cs
  - Vecerdi.Extensions.Core/Random/SplitMix64.cs
  - Vecerdi.Extensions.Core/Random/Xoshiro256PlusPlus.cs
  - Vecerdi.Extensions.UnityCore/Random/RandUnityExtensions.cs
  - Vecerdi.Extensions.UnityCore/Random/RandLifecycle.cs
  - Vecerdi.Extensions.UnityCore.Tests/Random/
---

# Random

`Rand` is a static class that returns random numbers, picks, vectors, rotations and colors. All
of its members draw from one shared sequence. Use it when you want that sequence to be
reproducible from a seed, for example to generate the same level twice.

Everything on this page is in the `Vecerdi.Extensions.UnityCore.Random` namespace. All of it is
in the `Vecerdi.Extensions.Core` assembly, which does not need the engine, except the members
under [Vectors, rotations and colors](#vectors-rotations-and-colors).

```csharp
using UnityEngine;
using Vecerdi.Extensions.UnityCore.Random;

public sealed class EnemySpawner : MonoBehaviour {
    [SerializeField] private GameObject[] m_Prefabs;
    [SerializeField] private float m_Radius = 10.0f;

    public void Spawn() {
        var prefab = Rand.Element(m_Prefabs);
        var position = transform.position + Rand.InsideUnitCircleVec3 * m_Radius;
        var enemy = Instantiate(prefab, position, Quaternion.identity);

        if (Rand.Chance(0.1f)) {
            enemy.transform.localScale *= Rand.Range(1.5f, 2.0f);
        }
    }
}
```

> [!WARNING]
> `Rand` keeps its sequence in static fields and does not lock. Call it from one thread only.
> The [seeded helpers](#one-value-from-a-seed) and [`RandomHash`](#randomhash) can be called
> from any thread.

## Reproducible sequences

When the application starts, `Rand` is seeded with a value that is different on every run. To
get the same values every time, set the seed yourself. After `Reseed` with a given seed, the
same calls in the same order return the same values.

In the editor, `Rand` goes back to that state when play mode starts and again when it ends: it
gets a new seed, and states saved with a scope are discarded. A seed set in one play session does
not carry over to the next.

```csharp
Rand.Reseed(12345);
```

To use a seed for one section of code and then continue the sequence that was running before,
wrap the section in a `StateScope`:

```csharp
public void GenerateLevel(long levelSeed) {
    using (Rand.StateScope(levelSeed)) {
        for (var i = 0; i < 20; i++) {
            Spawn(); // the same 20 enemies for the same levelSeed
        }
    }
}
```

`StateScope` is built on a stack of saved positions that you can also use directly:

| Member | Description |
|---|---|
| `PushState()` | Saves the current position |
| `PushState(long)` | Saves the current position, then reseeds |
| `PopState()` | Restores the most recently saved position. Throws `InvalidOperationException` if nothing is saved |

Scopes and pushed states can be nested. Every `PushState` needs one `PopState`, and disposing a
`StateScope` pops once.

## Numbers

| Member | Description |
|---|---|
| `Float`, `Double` | A value from 0 (inclusive) to 1 (exclusive) |
| `Int`, `UInt`, `Long`, `ULong` | A value from the type's whole range |
| `Bool` | `true` or `false`, equally likely |
| `Sign` | `1` or `-1` |
| `Chance(float)` | `true` with the given probability. `0` or less is always `false`, `1` or more is always `true` |
| `Bytes(int)` | A new array of that many random bytes |
| `Range(int min, int max)` | An integer from `min` (inclusive) to `max` (exclusive) |
| `RangeInclusive(int min, int max)` | An integer from `min` to `max`, both inclusive |
| `Range(float min, float max)` | A float from `min` (inclusive) to `max` (exclusive). `min` when `max` is not greater |
| `Gaussian()` | A sample from the normal distribution with mean 0 and standard deviation 1 |
| `Gaussian(float centerX, float widthFactor)` | A normal sample with the given mean and standard deviation |
| `GaussianAsymmetric(float centerX, float lowerWidthFactor, float upperWidthFactor)` | A normal sample that uses one standard deviation below the mean and another above it |

`Range(max)` starts at `0`. Every overload returns `min` when `max` is less than or equal to
`min`. The integer overloads give every value in the range the same probability.

## Picking and shuffling

| Member | Description |
|---|---|
| `Element(T a, T b)` up to six arguments | One of the arguments |
| `Element(params T[])` | An element of the array |
| `ListItem(IList<T>)`, `ListItem(IReadOnlyList<T>)` | An element of the list |
| `Shuffle(IList<T>)` | Puts the list's elements in a random order, in place |

`ListItem` and the array form of `Element` throw `ArgumentException` when the list or array is
empty.

## Vectors, rotations and colors

The members that take or return engine types are extension members of `Rand`, declared in the
`Vecerdi.Extensions.UnityCore` assembly. You call them on `Rand` like the others, with the
`Vecerdi.Extensions.UnityCore.Random` namespace imported.

| Member | Description |
|---|---|
| `Range(Vector2)`, `Range(Vector2Int)` | `Range` with `x` as `min` and `y` as `max` |
| `RangeInclusive(Vector2Int)` | `RangeInclusive` with `x` as `min` and `y` as `max` |
| `UnitVector2`, `UnitVector3` | A direction of length 1, uniformly distributed |
| `InsideUnitCircle` | A `Vector2` uniformly distributed inside the circle of radius 1 |
| `InsideUnitCircleVec3` | The same point as a `Vector3` on the XZ plane, with `y` set to `0` |
| `InsideUnitSphere` | A `Vector3` uniformly distributed inside the sphere of radius 1 |
| `Rotation` | A `Quaternion`, with every orientation equally likely |
| `ColorHSV(...)` | A color with hue, saturation, value and alpha each picked from a range |

`ColorHSV` takes an optional minimum and maximum for hue, saturation, value and alpha, each
clamped to 0 to 1. With no arguments the color has any hue, saturation and value, and an alpha
of 1.

## One value from a seed

The `Seeded` methods return a value that depends only on their arguments. They do not read or
advance the shared sequence, so they can be called from any thread.
There are five: `FloatSeeded`, `RangeSeeded` (for `int` and for `float`), `RangeInclusiveSeeded`,
`ChanceSeeded` and `BytesSeeded`. Each takes the arguments of the method it is named after,
followed by a `long` seed.

```csharp
var isElite = Rand.ChanceSeeded(0.1f, enemyId);
```

These methods use their own generator. `Rand.RangeSeeded(0, 10, seed)` is not the value that
`Rand.Range(0, 10)` returns after `Rand.Reseed(seed)`.

## RandomHash

`RandomHash.Hash` turns a seed and a position into a `ulong`. The same arguments always give the
same result, and nearby positions give unrelated results. Use it when each cell of a grid or
each numbered item needs its own random value, whatever order the cells are visited in. It has
no state and can be called from any thread.

After the `ulong` seed, `Hash` takes a `ulong` index, two or three `int` coordinates, or two or
three `float` coordinates. The result covers the whole `ulong` range. Use it directly, or as the
seed of a generator or a `Seeded` method:

```csharp
var cellValue = RandomHash.Hash(worldSeed, x, y);
var hasTree = Rand.ChanceSeeded(0.3f, (long)cellValue);
```

## WeightedRandom

A `WeightedRandom<T>` picks from a fixed set of items, where each item has a weight. An item
with twice the weight is picked twice as often.

```csharp
var loot = new WeightedRandom<string>(
    new[] { "Common", "Rare", "Legendary" },
    new[] { 80.0f, 19.0f, 1.0f });

var drop = loot.Next();
```

- The weights do not have to add up to 1.
- An item with weight 0 is never picked, unless every weight is 0: then every item is equally
  likely.
- The constructor throws `ArgumentException` if there are no weights, if the number of items and
  the number of weights differ, or if a weight is negative, infinite or not a number.
- `Next()` draws from `Rand`, so it follows `Reseed` and `StateScope`, and has to be called from
  the same thread as `Rand`.

## Generators

`Rand` gets its numbers from a generator, a type that implements `IRandomProvider`. Two are
included, and both are structs that can also be used on their own, without `Rand`:

| Type | Description |
|---|---|
| `Xoshiro256PlusPlus` | The xoshiro256++ algorithm. `Rand` uses it unless you replace it |
| `SplitMix64` | The SplitMix64 algorithm, with 64 bits of state. The `Seeded` methods use it |

| Member | Description |
|---|---|
| `NextUInt64()` | Returns the next value and advances the generator |
| `Seed(ulong)` | Restarts the generator from a seed |
| `GetState()` | Returns the generator's position as a `RandomState` |
| `RestoreState(in RandomState)` | Returns to a saved position. Throws `ArgumentException` if the state came from a different algorithm |

A generator created with the same seed returns the same values on every platform. Two things
follow from the generators being structs:

- Assigning a generator to another variable or passing it by value copies it, and both copies
  then return the same values. Pass it with `ref`.
- `default(Xoshiro256PlusPlus)` has not been seeded and returns only zeros. Create it with the
  constructor.

`Xoshiro256PlusPlus` also has `Jump()` and `LongJump()`, which move the generator forward by
2^128 and 2^192 values. To give several workers parts of one sequence that do not overlap, copy
the generator for each worker and call `Jump()` on the copy.

### Replacing the generator Rand uses

Set `Rand.RandomProvider` to use another generator, either `SplitMix64` or your own
implementation of `IRandomProvider`. The new generator continues from whatever state it is in,
so seed it before or after assigning it.

```csharp
Rand.RandomProvider = new SplitMix64(12345);
```

The setter throws `InvalidOperationException` while a `StateScope` is open or a `PushState` has
not been popped.
