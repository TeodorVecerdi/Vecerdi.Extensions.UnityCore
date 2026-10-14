# Vecerdi.Extensions.UnityCore analyzers

The Roslyn generator, code fix and suppressor that UnityCore ships with. Unity ignores this folder (`~`); the built
`Vecerdi.Extensions.UnityCore.Analyzers.dll` lives in `../Analyzers/`, labeled `RoslynAnalyzer`, so Unity applies it to
UnityCore and every assembly that references it.

- **`[Subscribable]` generator:** a public, settable `ISubscribable<…>` property for each `[Subscribable]` field
  (`SubscribableAttribute` lives in UnityCore).
- **Make-partial code fix** for classes that use `[Subscribable]` but are not `partial`.
- **`MotionHandle` await suppressor:** silences CS4014 for unawaited LitMotion `MotionHandle`s.

Build and test from `src/`:

```sh
dotnet test src/Vecerdi.Extensions.UnityCore.slnx
dotnet build src/Vecerdi.Extensions.UnityCore.Analyzers -c Release   # also publishes the DLL into ../Analyzers/
```

`src/Vecerdi.Extensions.API` compiles UnityCore's own `Events/`, `Notifiable/` and `SubscribableAttribute` sources
(they have no Unity dependencies), so the tests run against the real API rather than a copy of it.

Previously a separate repository (github.com/TeodorVecerdi/Vecerdi.Extensions.UnityCore.Analyzers); its history was
imported with `git subtree`.
