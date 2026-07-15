---
title: Random
description: Rand, a globally seeded and deterministic random API, its IRandomProvider generators (SplitMix64, Xoshiro256++), the stateless RandomHash, and the WeightedRandom<T> picker.
order: 1
tags: [utilities, random]
sources:
  - Random/Rand.cs
  - Random/IRandomProvider.cs
  - Random/RandomState.cs
  - Random/SplitMix64.cs
  - Random/Xoshiro256PlusPlus.cs
  - Random/RandomHash.cs
  - Random/WeightedRandom.cs
---

# Random

`Rand` is the package's random number API: a static class in
`Vecerdi.Extensions.UnityCore.Random` that replaces `UnityEngine.Random` wherever you need
control over the underlying algorithm, or a random sequence you can reproduce on demand. It is a
single global stream backed by a pluggable [`IRandomProvider`](#generators-and-providers) — by
default **xoshiro256++**, a fast, modern generator with excellent statistical quality — and it can
snapshot and restore that stream's state so a fixed seed replays exactly.

```csharp
using Vecerdi.Extensions.UnityCore.Random;

var damage = Rand.Range(10, 20);
var critical = Rand.Chance(0.15f);
var direction = Rand.UnitVector2;
```

## How determinism works

`Rand` delegates value generation to an [`IRandomProvider`](#generators-and-providers), a sequential
generator:

| Member | Description |
|---|---|
| `NextUInt64()` | Advances the generator and returns the next 64-bit word — the single primitive everything else is built on |
| `Seed(ulong seed)` | Re-initializes the generator; the same seed always yields the same subsequent sequence |
| `GetState()` / `RestoreState(in RandomState)` | Snapshot the full generator state and restore it later |

The built-in provider is **`Xoshiro256PlusPlus`**, seeded through **SplitMix64** per the algorithm
authors' recommendation. Every property and method that consumes randomness — `Float`, `Int`,
`Range`, `Element`, and so on — advances this one shared stream, so calls compose into a single
continuous sequence. Fixing the seed makes that whole sequence reproducible, and `GetState`/`RestoreState`
let you rewind it (this is what powers the [scoped reseeding](#scoped-reseeding) APIs).

`Rand`'s *default* seed is not itself deterministic: it is initialized from two `Guid.NewGuid()`
hashes (backed by the OS random source) folded into a 64-bit value, so a fresh process gets a
different sequence every run with no risk of two quick launches colliding. Determinism is something
you opt into, by fixing the seed yourself — through `Rand.Reseed(seed)`, or one of the
[scoped-reseeding](#scoped-reseeding) APIs.

> [!TIP]
> Need a value keyed by a coordinate or index rather than a position in a stream — "the random value
> for grid cell (x, y)", computed independently and in any order? That's [`RandomHash`](#randomhash),
> not `Rand`.

> [!WARNING]
> `Rand` holds its stream in `static` fields with no locking. It is not thread-safe — concurrent
> callers race on the shared generator. Use `Rand` from a single thread (Unity's main thread is the
> common case). The [`*Seeded`](#one-off-seeded-values) helpers and [`RandomHash`](#randomhash) are
> the reentrant, thread-safe alternatives.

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
volume is covered evenly. `InsideUnitCircleVec3` is `InsideUnitCircle` lifted onto the XZ plane
(`y` is always `0`), for spreading points on a ground plane.

`Rotation` returns a uniformly distributed random orientation — every rotation is equally likely —
sampled directly as a quaternion with Shoemake's algorithm rather than by composing Euler angles
(which would cluster samples near the poles).

`ColorHSV(hueMin, hueMax, saturationMin, saturationMax, valueMin, valueMax, alphaMin, alphaMax)`
picks each HSV channel and alpha independently within clamped `[0, 1]` sub-ranges, matching
`UnityEngine.Random.ColorHSV()`'s behavior.

## Generators and providers

Any `IRandomProvider` can back `Rand`, and the same types are usable standalone as local generators.
Two ship in the box:

| Generator | State | Notes |
|---|---|---|
| `Xoshiro256PlusPlus` | 256-bit | The default. Fast, all output bits pass statistical tests; `Jump()`/`LongJump()` derive non-overlapping substreams |
| `SplitMix64` | 64-bit | Small and fast; seeds the xoshiro state and underpins `RandomHash`. Ideal for short, throwaway seeded streams |

Both are **mutable value structs**. Used standalone they allocate nothing and are ideal for tight
loops — pass them by `ref` (a copy silently forks the stream):

```csharp
var rng = new Xoshiro256PlusPlus(seed);
for (var i = 0; i < count; i++) {
    var word = rng.NextUInt64();
    // ...
}
```

For a reproducible, independent set of parallel streams, seed one generator and `Jump()` a clone
between partitions — each jump skips 2^128 draws, so the streams never overlap:

```csharp
var stream = new Xoshiro256PlusPlus(seed);
var worker = stream;   // struct copy
worker.Jump();         // 2^128 draws ahead — a disjoint substream
```

### State snapshots

`GetState()` returns a `RandomState`: an opaque, blittable, zero-allocation snapshot (a 32-byte
payload, enough for xoshiro256). It carries a small algorithm tag and layout version, so
`RestoreState` **throws** if you hand it a snapshot from a different generator or an incompatible
version rather than silently corrupting the stream.

```csharp
var checkpoint = rng.GetState();
// ... draw some values ...
rng.RestoreState(checkpoint); // rewind to the checkpoint
```

### Custom providers

Assign `Rand.RandomProvider` to swap the algorithm globally. This replaces the stream **wholesale** —
seed the provider first if you want determinism — and `Rand.Reseed(seed)` re-seeds whatever provider
is current:

```csharp
Rand.RandomProvider = new SplitMix64(0);
Rand.Reseed(levelSeed);
```

> [!NOTE]
> Assigning `RandomProvider` throws `InvalidOperationException` if any pushed states are outstanding
> (an unbalanced `PushState`, or inside a `StateScope`) — replacing the stream mid-scope would leave a
> snapshot the new provider cannot restore. Pop the states (or exit the scope) first.

## Scoped reseeding

Use `PushState`/`PopState` to run a section of code under a different seed and then return to
whatever sequence the caller was on, without disturbing it:

| Member | Description |
|---|---|
| `Reseed(long seed)` | Re-seeds the current provider |
| `PushState()` | Saves the current generator state onto an internal stack |
| `PushState(long replacementSeed)` | Pushes, then re-seeds the generator with `replacementSeed` |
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

For a single value under a specific seed without opening a scope, use the `*Seeded` variants. Each
draws from a **local** generator seeded with `seed` — so they are pure and reentrant, do not touch
the shared stream, and are safe to call from any thread:

| Member | Equivalent to |
|---|---|
| `RangeSeeded(int min, int max, long seed)` | `Range(min, max)` under `seed` |
| `RangeSeeded(float min, float max, long seed)` | `Range(min, max)` under `seed` |
| `RangeInclusiveSeeded(int min, int max, long seed)` | `RangeInclusive(min, max)` under `seed` |
| `FloatSeeded(long seed)` | `Float` under `seed` |
| `ChanceSeeded(float chance, long seed)` | `Chance(chance)` under `seed` |
| `BytesSeeded(int count, long seed)` | `Bytes(count)` under `seed` |

## RandomHash

`RandomHash` is a stateless companion to `Rand`: it maps `(seed, coordinates)` to a 64-bit word as a
pure function, with no stream to advance. That makes it the right tool for procedural and parallel
generation — "the value for grid cell (x, y)", or an independent stream per entity id — computed
independently, in any order, and safely from multiple threads.

```csharp
using Vecerdi.Extensions.UnityCore.Random;

ulong cell = RandomHash.Hash(worldSeed, x, y);          // deterministic per coordinate
var rng = new Xoshiro256PlusPlus(RandomHash.Hash(worldSeed, chunkId)); // a per-chunk stream
```

| Overload | Keyed by |
|---|---|
| `Hash(ulong seed, ulong index)` | A 1D index |
| `Hash(ulong seed, int x, int y)` / `Hash(ulong seed, int x, int y, int z)` | 2D / 3D integer coordinates |
| `Hash(ulong seed, float x, float y)` / `Hash(ulong seed, float x, float y, float z)` | 2D / 3D float coordinates |

Inputs are full-range — coordinates are hashed by their bits, so signed integers and arbitrary floats
(large, negative, fractional) all work; `-0f` is treated as `+0f`. The output is a full-range 64-bit
word — map it to a unit interval or a range yourself, or use it as a generator seed as above. It is a
*hash*, not smooth noise: adjacent coordinates produce uncorrelated outputs (exactly what you want for
seeding), unlike Perlin/Simplex noise.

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
