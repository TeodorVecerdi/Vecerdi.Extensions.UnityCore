---
title: Random
description: Rand, a globally seeded and deterministic random API, its IRandomProvider abstraction, and the WeightedRandom<T> picker.
order: 1
tags: [utilities, random]
sources:
  - Random/Rand.cs
  - Random/IRandomProvider.cs
  - Random/WeightedRandom.cs
---

# Random

`Rand` is the package's random number API: a static class in
`Vecerdi.Extensions.UnityCore.Random` that replaces `UnityEngine.Random` wherever you need
control over the underlying algorithm, or a random sequence you can reproduce on demand. Instead
of an internal PRNG that mutates state on every call, `Rand` computes each value as a hash of a
seed and a call counter — the same seed at the same call count always produces the same value,
with no need to replay every call that came before it.

```csharp
using Vecerdi.Extensions.UnityCore.Random;

var damage = Rand.Range(10, 20);
var critical = Rand.Chance(0.15f);
var direction = Rand.UnitVector2;
```

## How determinism works

`Rand` delegates value generation to an [`IRandomProvider`](#custom-providers):

| Member | Description |
|---|---|
| `Seed` | The current seed, get and set |
| `GetInt(uint iterations)` | A random integer derived from the seed and `iterations` |
| `GetFloat(uint iterations)` | A random float in `[0, 1]` derived from the seed and `iterations` |

The built-in `DefaultRandomProvider` implements both as a hash of `Seed` combined with
`iterations` — a rotate-and-multiply mix, not a linear congruential generator. This is what
makes `Rand` deterministic in the way that matters for gameplay: `GetInt`/`GetFloat` are pure
functions of `(Seed, iterations)`, so you can compute the value at iteration 500 without having
generated the preceding 499. Every property and method that consumes randomness — `Float`,
`Int`, `Range`, `Element`, and so on — reads the shared iteration counter and increments it, so
calls compose into one continuous, replayable sequence for the current seed.

`Rand`'s *default* seed is not itself deterministic: the static constructor seeds it from
`DateTime.Now.GetHashCode()`, so a fresh process gets a different sequence every run. Determinism
is something you opt into, by fixing the seed yourself — through `RandomProvider.Seed`, or one of
the scoped-reseeding APIs below.

> [!WARNING]
> `Rand` holds all of this state in `static` fields with no locking. It is not thread-safe —
> concurrent callers will race on the shared iteration counter and produce inconsistent
> sequences. Use `Rand` from a single thread (Unity's main thread is the common case).

## Core API

The instance-free surface covers the common cases directly:

| Member | Description |
|---|---|
| `Float` | A random float in `[0, 1]`, both bounds inclusive |
| `Int` | A random `int` across its full range |
| `Long` | A random `long`, built from 8 random `Bytes` |
| `Bool` | `true` roughly half the time (`Float < 0.5`) |
| `Sign` | `1` or `-1` |
| `Chance(float chance)` | `true` with probability `chance`; clamps `chance <= 0` to always-false and `chance >= 1` to always-true |
| `Bytes(int count)` | An array of `count` random bytes |
| `Shuffle(IList<T> list)` | In-place Fisher–Yates shuffle |
| `ListItem(IList<T> list)` | A random element from a list |
| `Element(T, T, ...)` | A random pick among 2–6 explicit values, or `Element(params T[])` for an array |

`Range` and `RangeInclusive` cover numeric spans:

| Member | Bounds |
|---|---|
| `Range(int min, int max)` / `Range(int max)` | `min` inclusive, `max` exclusive |
| `Range(float min, float max)` / `Range(float max)` | Both bounds inclusive |
| `Range(Vector2 range)` | Float range from `range.x` to `range.y`, both inclusive |
| `Range(Vector2Int range)` | Int range from `range.x` inclusive to `range.y` exclusive |
| `RangeInclusive(int min, int max)` / `RangeInclusive(Vector2Int range)` | Both bounds inclusive |

## Gaussian, vectors, rotations, and color

`Gaussian(centerX, widthFactor)` draws from a normal distribution via the Box–Muller transform;
`GaussianAsymmetric(centerX, lowerWidthFactor, upperWidthFactor)` applies a different width
depending on which side of `centerX` the sample lands, useful for skewed distributions.

`UnitVector3` and `UnitVector2` build a direction from three (or two) independent `Gaussian`
samples and normalize the result — sampling from a normal distribution per axis before
normalizing gives a uniformly distributed direction, unlike normalizing a uniform cube/square
sample. `InsideUnitCircle` and `InsideUnitSphere` instead use rejection sampling: draw a point in
the enclosing square/cube and retry until it lands inside the circle/sphere. `InsideUnitCircleVec3`
is `InsideUnitCircle` lifted onto the XZ plane (`y` is always `0`), for spreading points on a
ground plane.

`Rotation` builds Euler angles from three independent `Float` samples; `RotationUniform` builds
them from three `Gaussian` samples instead, per its doc comment intended to distribute more
evenly than `Rotation`.

`ColorHSV(hueMin, hueMax, saturationMin, saturationMax, valueMin, valueMax, alphaMin, alphaMax)`
picks each HSV channel and alpha independently within clamped `[0, 1]` sub-ranges, matching
`UnityEngine.Random.ColorHSV()`'s behavior.

## Custom providers

Replace the algorithm entirely by assigning `Rand.RandomProvider` to your own
`IRandomProvider`. The setter preserves the current seed and resets the iteration counter to
zero, so swapping providers mid-run doesn't require re-seeding:

```csharp
Rand.RandomProvider = new MyRandomProvider();
```

## Scoped reseeding

Use `PushState`/`PopState` to run a section of code under a different seed and then return to
whatever sequence the caller was on, without disturbing it:

| Member | Description |
|---|---|
| `PushState()` | Saves the current seed and iteration count onto an internal stack |
| `PushState(int replacementSeed)` | Pushes, then sets the seed to `replacementSeed` and resets iterations to `0` |
| `PopState()` | Restores the most recently pushed state; logs an error (does not throw) if the stack is empty |
| `StateScope(int replacementSeed)` | `PushState(replacementSeed)` that returns an `IDisposable` — disposing calls `PopState()` |

`StateScope` is the idiomatic form for a deterministic section inside otherwise non-deterministic
code:

```csharp
using (Rand.StateScope(levelSeed)) {
    GenerateLevelLayout(); // every Rand call in here is reproducible for levelSeed
}
```

## One-off seeded values

For a single value under a specific seed without opening a scope, use the `*Seeded` variants —
each is `PushState(seed)`, the equivalent unseeded call, then `PopState()`:

| Member | Equivalent to |
|---|---|
| `RangeSeeded(int min, int max, int seed)` | `Range(min, max)` under `seed` |
| `RangeSeeded(float min, float max, int seed)` | `Range(min, max)` under `seed` |
| `RangeInclusiveSeeded(int min, int max, int seed)` | `RangeInclusive(min, max)` under `seed` |
| `FloatSeeded(int seed)` | `Float` under `seed` |
| `ChanceSeeded(float chance, int seed)` | `Chance(chance)` under `seed` |
| `BytesSeeded(int count, int seed)` | `Bytes(count)` under `seed` |

## WeightedRandom&lt;T&gt;

`WeightedRandom<T>` picks among a fixed set of items with per-item probability, precomputing a
cumulative distribution once at construction so each `Next()` call is a linear scan rather than a
weight recomputation:

```csharp
using Vecerdi.Extensions.UnityCore.Random;

var loot = new WeightedRandom<string>(
    ["common", "rare", "legendary"],
    [0.8f, 0.19f, 0.01f]
);

var drop = loot.Next();
```

The constructor normalizes the supplied weights into a cumulative table (each entry becomes the
running total divided by the sum of all weights). If the weights sum to zero or less, it falls
back to a uniform distribution across all entries instead. It throws `ArgumentException` if no
weights are supplied at all.

`Next()` draws `Rand.Float` — the shared global sequence, not an independent stream — and returns
the first element whose cumulative weight is at or above that draw, falling back to the last
element if none qualifies (a floating-point safety net for a draw landing past the last bucket).

> [!WARNING]
> The constructor does not validate that `elements` and `weights` have the same length. Passing
> mismatched sequences produces a `WeightedRandom<T>` that will throw `ArgumentOutOfRangeException`
> from `Next()` once the draw lands on an index past the shorter list.
