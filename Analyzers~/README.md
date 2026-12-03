# Vecerdi.Extensions.UnityCore analyzers

The Roslyn generator and code fix that UnityCore ships with. Unity ignores this folder (`~`); the built
`Vecerdi.Extensions.UnityCore.Analyzers.dll` lives in `../Core/Analyzers/`, labeled `RoslynAnalyzer`, so Unity applies it to
the Core assembly and every assembly that references it.

- **`[Subscribable]` generator:** a public, settable `ISubscribable<…>` property for each `[Subscribable]` field
  (`SubscribableAttribute` lives in the Core assembly).
- **Make-partial code fix** for classes that use `[Subscribable]` but are not `partial`.
- **Suppressors** for rules that don't understand Unity, mostly the SDK's analyzers, which Rider's SDK-style IDE
  projects run:
  - CA1510 (`ThrowIfNull`) on `x == null` checks of a `UnityEngine.Object`, which also catch destroyed objects.
  - IDE0032 (auto-property) when the field is `[SerializeField]` or `[SerializeReference]`.
  - UNT0029, UNT0007, UNT0008 and UNT0023 (Microsoft.Unity.Analyzers' null-semantics rules) when the Unity object comes
    from `ObjectExtensions.OrNull()`, which already turns a destroyed object into a real null.
  - CA1822, IDE0044 and CA1823 on members marked with Odin's `[ShowInInspector]`, matched by name.

Build and test from `src/`:

```sh
dotnet test src/Vecerdi.Extensions.UnityCore.slnx
dotnet build src/Vecerdi.Extensions.UnityCore.Analyzers -c Release   # also publishes the DLL into ../Core/Analyzers/
```

`src/Vecerdi.Extensions.API` compiles UnityCore's own `Events/`, `Notifiable/` and `SubscribableAttribute` sources
(they have no Unity dependencies), so the tests run against the real API rather than a copy of it.

Previously a separate repository (github.com/TeodorVecerdi/Vecerdi.Extensions.UnityCore.Analyzers); its history was
imported with `git subtree`.
