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
| `GetUInt64(ulong index)` | A random 64-bit word derived from the seed and `index` — the single primitive everything else is built on |

The built-in `DefaultRandomProvider` is a counter-based generator built on **SplitMix64** (the same
well-tested mix used by Java's `SplittableRandom`). It pre-mixes the seed once, then for each draw adds
`index × golden-gamma` to that offset and runs the SplitMix64 finalizer. Pre-mixing means structured or
nearby seeds — sequential level indices, procedural coordinates — map to well-separated streams rather
than shifted copies of one another. This is what makes `Rand` deterministic in the way that matters for
gameplay: `GetUInt64` is a pure function of `(Seed, index)`, so you can compute the value at index 500
without having generated the preceding 499 — handy for procedural generation, where you can seed by
chunk or coordinate and jump straight to any cell. Every property and method that consumes randomness —
`Float`, `Int`, `Range`, `Element`, and so on — reads the shared draw counter and increments it, so
calls compose into one continuous, replayable sequence for the current seed.

Both the seed and the draw counter are 64-bit, so a single seed yields a 2⁶⁴ period — you won't exhaust
it in practice — and the full 2⁶⁴ seed space is addressable.

`Rand`'s *default* seed is not itself deterministic: it is initialized from two `Guid.NewGuid()`
hashes (backed by the OS random source) folded into a 64-bit value, so a fresh process gets a
different sequence every run with no risk of two quick launches colliding on the same seed. Determinism is
something you opt into, by fixing the seed yourself — through `RandomProvider.Seed`, or one of the
scoped-reseeding APIs below.

> [!WARNING]
> `Rand` holds all of this state in `static` fields with no locking. It is not thread-safe —
> concurrent callers will race on the shared iteration counter and produce inconsistent
> sequences. Use `Rand` from a single thread (Unity's main thread is the common case).

## Core API

The instance-free surface covers the common cases directly:

| Member | Description |
|---|---|
| `Float` | A random float in `[0, 1)` — `0` inclusive, `1` exclusive |
| `Double` | A random double in `[0, 1)` — `0` inclusive, `1` exclusive |
| `Int` | A random `int` across its full range |
| `UInt` | A random `uint` across its full range |
| `Long` | A random `long` across its full range, from a single 64-bit draw |
| `ULong` | A random `ulong` across its full range, from a single 64-bit draw |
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
| `Range(float min, float max)` / `Range(float max)` | `min` inclusive, `max` exclusive |
| `Range(Vector2 range)` | Float range from `range.x` inclusive to `range.y` exclusive |
| `Range(Vector2Int range)` | Int range from `range.x` inclusive to `range.y` exclusive |
| `RangeInclusive(int min, int max)` / `RangeInclusive(Vector2Int range)` | Both bounds inclusive |

Integer `Range` is unbiased: it uses rejection sampling (Lemire's method) rather than a modulo fold, so
every value in the span is equally likely, and it covers the full `int` range without overflow. Float
`Range` is a linear map of `Float`, so it inherits the half-open `[min, max)` bound.

## Gaussian, vectors, rotations, and color

`Gaussian()` draws a standard normal sample (mean `0`, standard deviation `1`) via the Box–Muller
transform; `Gaussian(centerX, widthFactor)` shifts and scales that sample to a given mean and standard
deviation. `GaussianAsymmetric(centerX, lowerWidthFactor, upperWidthFactor)` applies a different width
depending on which side of `centerX` the sample lands, useful for skewed distributions.

`UnitVector2` and `UnitVector3` return a uniformly distributed direction, sampled directly: the 2D
case picks a random angle; the 3D case uses Archimedes' method (a uniform `z` plus a uniform angle),
which distributes points evenly over the sphere. `InsideUnitCircle` and `InsideUnitSphere` return a
point uniformly distributed over the disc/ball via inverse-transform sampling — a random angle (and,
for the sphere, a random direction) with the radius drawn as `√u` in 2D and `∛u` in 3D so that area/
volume is covered evenly. All four are branch-free and consume a fixed number of draws (no rejection
loop), which keeps draw counts predictable for the seekable counter. `InsideUnitCircleVec3` is
`InsideUnitCircle` lifted onto the XZ plane (`y` is always `0`), for spreading points on a ground plane.

`Rotation` returns a uniformly distributed random orientation — every rotation is equally likely —
sampled directly as a quaternion with Shoemake's algorithm rather than by composing Euler angles
(which would cluster samples near the poles).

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
| `PushState(long replacementSeed)` | Pushes, then sets the seed to `replacementSeed` and resets the draw counter to `0` |
| `PopState()` | Restores the most recently pushed state; logs an error (does not throw) if the stack is empty |
| `StateScope(long replacementSeed)` | `PushState(replacementSeed)` that returns an `IDisposable` — disposing calls `PopState()` |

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
| `RangeSeeded(int min, int max, long seed)` | `Range(min, max)` under `seed` |
| `RangeSeeded(float min, float max, long seed)` | `Range(min, max)` under `seed` |
| `RangeInclusiveSeeded(int min, int max, long seed)` | `RangeInclusive(min, max)` under `seed` |
| `FloatSeeded(long seed)` | `Float` under `seed` |
| `ChanceSeeded(float chance, long seed)` | `Chance(chance)` under `seed` |
| `BytesSeeded(int count, long seed)` | `Bytes(count)` under `seed` |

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
