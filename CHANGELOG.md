# Changelog

All notable changes to this package will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Changed

- **The asset loader takes its options as values.** `TextureOptions` describes a texture and `SpriteOptions` a sprite; both are
  records whose new value has the defaults, which are the same as before. The new overloads are:
  - `LoadTextureAsync(filePath, TextureOptions?, cancellationToken)`
  - `LoadSpriteAsync(filePath, SpriteOptions?, TextureOptions?, cancellationToken)`, which can now also say how the texture
    under the sprite is loaded, for example without mipmaps
  - `textureHandle.CreateSpriteAsync(assetManager, SpriteOptions?, cancellationToken)`
- **Removed the overloads of these three methods with optional parameters.** Each parameter is a property of the same name:
  `LoadTextureAsync(path, nonReadable: false, cancellationToken: token)` is now
  `LoadTextureAsync(path, new TextureOptions { NonReadable = false }, token)`. The overloads that take only a cancellation token
  are unchanged.
- `FileTexture2DKey`, `SpriteFromTexture2DKey` and `SpriteFromTextureHandleKey` take the same options in place of the separate
  constructor parameters, and have them in `Options` in place of one field per setting. Their ids are the same as before.
  `SpriteFromTexture2DKey` throws `ArgumentException` for options without a `Rect`.

## [0.3.0] - 2026-12-17

### Changed

- **Requires Unity 7, compiling with MSBuild (its default).** The assembly definitions are replaced by hand-written
  `Unity.Sdk` projects, one per assembly, each in a folder named after its assembly
  (`Vecerdi.Extensions.Core/Vecerdi.Extensions.Core.csproj`). Unity 6 is no longer supported.
- `Vecerdi.Extensions.Core` is an ordinary .NET 10 library and can be used outside Unity. It references
  `Microsoft.Extensions.Logging.Abstractions` as a NuGet package; a project that manages its package versions centrally has to
  list it.
- The Roslyn analyzers moved with their project, to `Vecerdi.Extensions.Core/Analyzers/`.
- Assembly definitions can reference the package's assemblies, and scripts outside any assembly definition see them, as before
  the move to hand-written projects: the package's `Package.Build.targets` points Unity's generated projects at them.
- **Removed the polyfills**, which .NET 10 has itself: `Guid.CreateVersion7`, the throw helpers, `Enum.GetValues<TEnum>`,
  `Stopwatch.GetElapsedTime`, `Stream.ReadExactly`, `Task.WaitAsync`, `Index`, `DistinctBy`, `MaxBy` and span `Split`. Code that
  calls them compiles unchanged.
- **Removed `HexConverter`.** Use `Convert.ToHexString`, `Convert.ToHexStringLower` and `Convert.FromHexString`.

### Added

- A tutorials section in the documentation, with its first tutorial: a debounced search field
  built from `DelayedCall`, `AsyncHandler` and `ErrorOr<T>`.
- The async LINQ helpers (`ToListAsync`, `WhereAsync`, `SelectAsync` and the rest of
  `EnumerableAsyncExtensions`) can be called on a `ValueTask<IEnumerable<T>>`, a
  `ValueTask<List<T>>` or a `ValueTask<IOrderedEnumerable<T>>`. They return a `UniTask`, as they do
  for the other sources.

## [0.2.0] - 2026-12-04

### Changed

- `Rand` and `WeightedRandom<T>` moved from the `Vecerdi.Extensions.UnityCore` assembly to
  `Vecerdi.Extensions.Core`, which has no engine references. Their namespace is still
  `Vecerdi.Extensions.UnityCore.Random`.
- The members of `Rand` that take or return engine types are now extension members declared in
  `RandUnityExtensions`, in `Vecerdi.Extensions.UnityCore`: `Range(Vector2)`, `Range(Vector2Int)`,
  `RangeInclusive(Vector2Int)`, `UnitVector2`, `UnitVector3`, `InsideUnitCircle`,
  `InsideUnitCircleVec3`, `InsideUnitSphere`, `Rotation` and `ColorHSV`. Calls such as
  `Rand.UnitVector3` compile as before when the `Vecerdi.Extensions.UnityCore.Random` namespace is
  imported. A call that names `Rand` by its full name without importing the namespace no longer
  finds these members.
- In the editor, `Rand` is now reset by play mode hooks when play mode starts and when it ends,
  where it used `[AutoStaticsCleanup]` before.

## [0.1.0] - 2026-12-03

The first version with a package manifest, installable through the Package Manager as
`ai.vecerdi.extensions.unity-core`. Everything the package contains is new in this version; see the
[README](README.md) for an overview and [the documentation](Documentation~/README.md) for each area.
