# Vecerdi.Extensions.UnityCore

The foundation layer of the Vecerdi.* Unity packages: result-based error handling, a
ref-counted async asset manager, priority-ordered events with source-generated subscriptions,
fixed-capacity collections, LitMotion tweening conventions, and a broad set of extensions,
polyfills, and editor tooling. Everything built on top — including
[Vecerdi.Extensions.UI](../Vecerdi.Extensions.UI/) — consumes these primitives. Originally built
for [MediaVault](https://github.com/TeodorVecerdi), a Unity-based desktop media app; now
maintained as a standalone library.

Full documentation lives in [`Documentation~/`](Documentation~/README.md), starting with
[Getting Started](Documentation~/getting-started/README.md).

## What's inside

**Failures as values.** [`ErrorOr<T>`](Documentation~/errors/error-or.md) and `ErrorOrVoid`
make expected failure part of the method signature: services return
`UniTask<ErrorOr<T>>`, callers handle errors with `TryGetError` early returns, and the
[`Error` record](Documentation~/errors/error-model.md) carries description, severity, code,
timestamp, and the originating exception. `Map`, `Discard`, `Unwrap`, and `WrapExceptions`
compose results and convert at the exception boundary.

**Ref-counted asset loading.** [`IAssetManager`](Documentation~/asset-management/README.md)
deduplicates concurrent loads by key identity, hands out disposable ref-counted handles,
keeps released assets alive through a configurable grace window (fast scroll-out/scroll-in
never reloads), and destroys Unity objects safely on the main thread. Custom sources plug in
through the [key/loader contract](Documentation~/asset-management/keys-and-loaders.md);
textures and sprites have a [one-call convenience layer](Documentation~/asset-management/textures-and-sprites.md).

**Ordered, generator-backed events.** [`PriorityEvent`](Documentation~/events/priority-events.md)
invokes subscribers in declared priority order (lower first), and
[`Notifiable<T>`](Documentation~/events/notifiable.md) wraps a value with change notification.
The bundled `Vecerdi.Extensions.UnityCore.Analyzers` source generator turns
`[Subscribable]` private fields into typed public event surfaces.

**Latest-wins async.** [`AsyncHandler`](Documentation~/async/async-handler.md) cancels the
previous run the moment you start a new one — the search-as-you-type primitive —
with [`DelayedCall` and `ThrottledCall`](Documentation~/async/delayed-and-throttled-calls.md)
for debounce/throttle on top, and [awaited-LINQ helpers](Documentation~/async/async-linq.md)
for shaping `UniTask<IEnumerable<T>>` pipelines.

**One tweening idiom.** [`WithDefaults`](Documentation~/tweening/motion-defaults.md) applies
the package family's standard ease and cancel-on-error to any LitMotion builder — every
animation track in Vecerdi.Extensions.UI runs through it — alongside
[callback scheduling, layout rebuilds, and destroy-tied motion lifetime](Documentation~/tweening/callbacks-and-lifetime.md).

**Fade and scale primitives.** [`IFadeable`/`IScaleable`](Documentation~/ui/fadeable-and-scaleable.md)
abstract "this can fade/scale" over `CanvasGroup` and `Transform`, with `BaseUIBehaviour`
handing out cached instances via `AsFadeable()`/`AsScaleable()`.

**Collections and extensions.** [`CircularBuffer<T>`](Documentation~/collections/circular-buffer.md)
(fixed-capacity ring with zero-copy segment access), [`ChunkedList<T>`](Documentation~/collections/chunked-list.md)
(allocation-free batching), and [extension methods](Documentation~/extensions/README.md) for
Unity fake-null (`OrNull`), strings (`ToSlug`), zero-allocation span splitting, and more.

**Utilities.** [Deterministic seeded random](Documentation~/utilities/random.md) with a state
stack, [TTL caches](Documentation~/utilities/caching.md),
[keyboard shortcut contexts](Documentation~/utilities/keyboard-shortcuts.md),
[play-mode cleanup for domain-reload-disabled projects](Documentation~/utilities/play-mode.md),
[text utilities](Documentation~/utilities/text-utilities.md),
[ISO language-code conversion](Documentation~/utilities/language-codes.md), and
[BCL polyfills](Documentation~/utilities/polyfills.md) (Guid v7, throw helpers, span APIs).

**Editor tooling.** [Object templates](Documentation~/editor/object-templates.md) in the
GameObject menu, [label-based editor resource discovery](Documentation~/editor/editor-resources.md),
[utility menu items](Documentation~/editor/menu-items.md), an
[angle-knob drawer and a TMP font save lock](Documentation~/editor/drawers-and-inspectors.md).

## Installation

This is an embedded package, not a UPM package: no registry, no `package.json`. It lives as a
folder (typically a git submodule at `Assets/Scripts/Vecerdi.Extensions.UnityCore` in the host
project) with its own runtime, Editor, and Tests asmdefs. Dependencies: LitMotion, UniTask, Input
System and Odin Inspector (precompiled, paid). The `Vecerdi.Extensions.UnityCore.Analyzers` DLL it
requires (it generates the `[Subscribable]` surface the package itself uses) ships inside the
package, in `Analyzers/`, built from the source in `Analyzers~/`. The Microsoft.Extensions logging
and DI abstractions it uses ship with Unity (6000.6+), so no NuGet package is needed. The source uses
C# preview features (extension members, the `field` keyword) behind the host repository's patched
compiler setup; it will not build in a vanilla Unity project. The full audited story is in
[Installation](Documentation~/getting-started/installation.md).

## Repository layout

| Folder | Contents |
|---|---|
| `Errors/` | `ErrorOr<T>`, `ErrorOrVoid`, the `Error` record, composition extensions |
| `AssetManagement/` | The asset manager, handles, keys, loaders, DI registration |
| `Async/` | `AsyncHandler`, `DelayedCall`, `ThrottledCall` |
| `Events/`, `Notifiable/` | `PriorityEvent` family, `Notifiable<T>` |
| `Collections/` | `CircularBuffer<T>`, `ChunkedList<T>` |
| `Extensions/` | Object/string/span/collection/Unity extension methods |
| `Tweening/` | LitMotion helpers: `WithDefaults`, `LCallback`, handle lifetime |
| `UI/` | `IFadeable`/`IScaleable` and implementations, `MatchRectTransform` |
| `Input/` | Keyboard shortcut provider model |
| `Caching/`, `Random/`, `Text/`, `Utilities/`, `Polyfills/`, `PlayMode/` | Small self-contained utilities |
| `Editor/` | Editor-only tooling (own asmdef) |
| `Tests/` | NUnit edit-mode tests (own asmdef) |
| `Documentation~/` | This documentation corpus |

## Tutorials

Cross-feature walkthroughs live in [`Documentation~/tutorials/`](Documentation~/tutorials/README.md):
a debounced search controller, a ref-counted artwork cache for scrolling lists, and a reactive
settings-panel state model.

## License

[MIT NON-AI License](LICENSE) — MIT terms plus a prohibition on use in AI/ML training.
