# Vecerdi.Extensions.UnityCore

The foundation layer of the Vecerdi.* Unity packages: results instead of exceptions, a ref-counted asset manager,
ordered events with generated subscriptions, and the extensions, collections and editor tooling everything else builds
on.

## At a glance

| Area | What you get | Docs |
|---|---|---|
| Errors | `ErrorOr<T>` results: expected failures in the signature, `TryGetError` early returns, `Map`/`Discard`/`Unwrap` | [errors](Documentation~/errors/README.md) |
| Asset management | Ref-counted, deduplicated async loading with a keep-alive window; one-call textures and sprites | [asset management](Documentation~/asset-management/README.md) |
| Events | `PriorityEvent` (ordered subscribers), `Notifiable<T>`, and `[Subscribable]` generating the public side | [events](Documentation~/events/README.md) |
| Async | `AsyncHandler` (latest call wins), `DelayedCall` / `ThrottledCall`, awaited-LINQ helpers | [async](Documentation~/async/README.md) |
| Tweening | `WithDefaults` for LitMotion, callbacks, motions tied to object lifetime | [tweening](Documentation~/tweening/README.md) |
| Collections | `CircularBuffer<T>`, `ChunkedList<T>` | [collections](Documentation~/collections/README.md) |
| Extensions | Unity fake-null (`OrNull`), strings, allocation-free span splitting, and more | [extensions](Documentation~/extensions/README.md) |
| UI | `IFadeable` / `IScaleable` over `CanvasGroup` and `Transform`, `MatchRectTransform` | [UI](Documentation~/ui/README.md) |
| Utilities | Seeded random, TTL caches, keyboard shortcuts, language codes, polyfills | [utilities](Documentation~/utilities/README.md) |
| Editor | Object templates, editor resources, menu items, drawers | [editor](Documentation~/editor/README.md) |

## A taste

```csharp
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using Vecerdi.Extensions.UnityCore;
using Vecerdi.Extensions.UnityCore.AssetManagement;
using Vecerdi.Extensions.UnityCore.AssetManagement.Extensions;
using Vecerdi.Extensions.UnityCore.Errors;
using Vecerdi.Extensions.UnityCore.Events;

public sealed partial class PosterView : MonoBehaviour {
    [SerializeField] private Image m_Image = null!;
    [Subscribable] private readonly PriorityEvent m_PosterShown = new(); // generates a public ISubscribable PosterShown

    private AssetHandle<Sprite>? m_Poster;

    public async UniTask<ErrorOrVoid> ShowAsync(IAssetManager assets, ErrorOr<string> posterPath, CancellationToken cancellationToken) {
        if (posterPath.TryGetError(out var error)) {
            return error; // failures are values: the caller decides what to do
        }

        m_Poster?.Dispose(); // releases the previous poster; destroyed once nothing else holds it
        m_Poster = await assets.LoadSpriteAsync(posterPath.Value, cancellationToken);
        m_Image.sprite = m_Poster.Asset;

        m_PosterShown.InvokeEvent();
        return ErrorOrVoid.Success;
    }

    private void OnDestroy() => m_Poster?.Dispose();
}
```

## Getting started

UnityCore is an embedded package: add it under `Assets/` (typically as a git submodule) with its dependencies, and
start from [Getting started](Documentation~/getting-started/README.md).

- **Requires** LitMotion, UniTask, the Input System and Odin Inspector, plus C# preview features (extension members,
  `field`) through a patched compiler setup. The full list is in
  [Installation](Documentation~/getting-started/installation.md).
- **Bundled:** the `[Subscribable]` generator (`Analyzers/`, built from `Analyzers~/`), applied to every assembly that
  references UnityCore. The Microsoft.Extensions abstractions it uses ship with Unity 6000.6+; no NuGet packages.
- **Tutorials:** a debounced search, a ref-counted artwork cache, ability cooldowns, loot tables and more in
  [tutorials](Documentation~/tutorials/README.md).

## License

[MIT NON-AI License](LICENSE): MIT terms plus a prohibition on use in AI/ML training.
