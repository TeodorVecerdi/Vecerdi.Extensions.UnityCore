# Vecerdi.Extensions.UnityCore

A Unity package with building blocks for application code: results for methods that can fail, a reference-counted asset
manager, events whose handlers run in a set order, and a collection of extensions, utilities and editor helpers. The
other Vecerdi.* packages build on it.

## What is in it

| Area | Contents | Docs |
|---|---|---|
| Errors | `ErrorOr<T>` and `ErrorOrVoid`, results that hold a value or an error | [errors](Documentation~/errors/README.md) |
| Asset management | An async asset manager that shares loads and counts references, with helpers for textures and sprites | [asset management](Documentation~/asset-management/README.md) |
| Events | `PriorityEvent`, `Notifiable<T>`, and the `[Subscribable]` generator that writes their public properties | [events](Documentation~/events/README.md) |
| Async | `AsyncHandler` (a new call cancels the previous one), `DelayedCall`, `ThrottledCall`, and LINQ-style helpers for awaited sequences | [async](Documentation~/async/README.md) |
| Collections | `CircularBuffer<T>`, `ChunkedList<T>`, and extension methods for lists, sequences and hash sets | [collections](Documentation~/collections/README.md) |
| Extensions | `OrNull` for destroyed Unity objects, and string, span and vector helpers | [extensions](Documentation~/extensions/README.md) |
| Utilities | Seeded random numbers, caches with expiry, language codes, loggers, polyfills | [utilities](Documentation~/utilities/README.md) |
| Editor | Editor resources, menu items, drawers for `[Angle]` and `OptionalValue<T>`, the bundled analyzer | [editor](Documentation~/editor/README.md) |

## Example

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
    [Subscribable] private readonly PriorityEvent m_PosterShown = new(); // generates the PosterShown property

    private AssetHandle<Sprite>? m_Poster;

    public async UniTask<ErrorOrVoid> ShowAsync(IAssetManager assets, ErrorOr<string> posterPath, CancellationToken cancellationToken) {
        if (posterPath.TryGetError(out var error)) {
            return error; // pass the failure on to the caller
        }

        m_Poster?.Dispose(); // releases the previous poster
        m_Poster = await assets.LoadSpriteAsync(posterPath.Value, cancellationToken);
        m_Image.sprite = m_Poster.Asset;

        m_PosterShown.InvokeEvent();
        return ErrorOrVoid.Success;
    }

    private void OnDestroy() => m_Poster?.Dispose();
}
```

## Getting started

It needs Unity 7, compiling scripts with MSBuild (its default): its projects are hand-written, not assembly
definitions, and Unity 6 can't build them (0.2.0 is the last version with assembly definitions). Install the package
through the Package Manager from its git URL. Its id is
`ai.vecerdi.extensions.unity-core`. It can also be embedded under `Assets/`, typically as a git submodule.

- **UniTask** is required and has to be installed separately.
- **The `[Subscribable]` generator** is bundled in `Vecerdi.Extensions.Core/Analyzers/` and runs on every assembly that references
  `Vecerdi.Extensions.Core`.

[Installation](Documentation~/getting-started/installation.md) has the steps, and
[Your first service](Documentation~/getting-started/first-service.md) is a short walkthrough. The
[tutorials](Documentation~/tutorials/README.md) each build one complete piece, starting with a debounced search
field. The full documentation starts at [Documentation~/README.md](Documentation~/README.md).

## License

[MIT](LICENSE).
