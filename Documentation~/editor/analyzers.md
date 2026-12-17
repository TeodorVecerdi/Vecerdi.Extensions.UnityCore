---
title: Analyzers
description: The Roslyn analyzer bundled with the package. The diagnostics it reports for [Subscribable], and the warnings from other analyzers that it suppresses in Unity code.
order: 5
tags: [editor, analyzers]
sources:
  - Vecerdi.Extensions.Core/Analyzers/
  - Analyzers~/src/Vecerdi.Extensions.UnityCore.Analyzers/Core/DiagnosticIds.cs
  - Analyzers~/src/Vecerdi.Extensions.UnityCore.Analyzers/Core/DiagnosticDescriptors.cs
  - Analyzers~/src/Vecerdi.Extensions.UnityCore.Analyzers/Core/SuppressionDescriptors.cs
  - Analyzers~/src/Vecerdi.Extensions.UnityCore.Analyzers/Suppressors/
  - Analyzers~/src/Vecerdi.Extensions.UnityCore.Analyzers/FixProviders/MakeClassPartialCodeFixProvider.cs
  - Analyzers~/src/Vecerdi.Extensions.UnityCore.Analyzers/AnalyzerReleases.Shipped.md
  - Analyzers~/src/Vecerdi.Extensions.UnityCore.Analyzers.Tests/Suppressors/SuppressorTests.cs
---

# Analyzers

The package bundles a Roslyn analyzer, `Vecerdi.Extensions.UnityCore.Analyzers.dll`. It does two
things:

- It contains the `[Subscribable]` source generator and reports the generator's diagnostics.
- It suppresses a few warnings from other analyzers in places where following the warning would
  break Unity code.

Unity applies the analyzer to the `Vecerdi.Extensions.Core` assembly and to every assembly that
references it. There is nothing to install or configure. An assembly definition that references
`Vecerdi.Extensions.UnityCore` but not `Vecerdi.Extensions.Core` does not get the analyzer, so
add the Core reference if you want the suppressions below in that assembly.

Its ids start with `VUC`. `VUC0004` is not in use.

## Reported diagnostics

These all concern the `[Subscribable]` attribute. They are explained with the generator, in
[Priority events](../events/priority-events.md#the-subscribable-generator).

| Id | Severity | Reported when |
|---|---|---|
| `VUC0001` | Error | A class with a `[Subscribable]` field is not `partial`. A code fix adds the keyword |
| `VUC0002` | Warning | The property name worked out for a field is the same as the field's name |
| `VUC0003` | Warning | Two fields of a class would generate a property with the same name |
| `VUC0005` | Warning | The field's type is neither a priority event nor an `IReadOnlyNotifiable<T>` |

## Suppressed diagnostics

A suppression removes one warning of another analyzer at one place in the code. The rule stays
active everywhere else. The suppressed rules come from the .NET code analysis and code style
analyzers (`CA` and `IDE` ids) and from Microsoft.Unity.Analyzers (`UNT` ids), so a suppression
has an effect only where the project or the IDE runs that rule.

| Id | Suppresses | Where |
|---|---|---|
| `VUC0006` | `CA1510` (use `ArgumentNullException.ThrowIfNull`) | An `if (x == null) throw` check of a `UnityEngine.Object` |
| `VUC0007` | `IDE0032` (use auto-property) | A `[SerializeField]` or `[SerializeReference]` field, and a property that reads one |
| `VUC0008` | `UNT0029` (`is null` on a Unity object) | Pattern matching on the result of `OrNull()` |
| `VUC0009` | `UNT0007` (`??` on a Unity object) | `??` with the result of `OrNull()` on its left |
| `VUC0010` | `UNT0008` (`?.` on a Unity object) | `?.` on the result of `OrNull()` |
| `VUC0011` | `UNT0023` (`??=` on a Unity object) | `??=` with the result of `OrNull(ref ...)` on its left |
| `VUC0012` | `CA1822` (mark member as static) | A member marked with Odin Inspector's `[ShowInInspector]` |
| `VUC0013` | `IDE0044` (make field readonly) | A field marked with `[ShowInInspector]` |
| `VUC0014` | `CA1823` (unused field) | A field marked with `[ShowInInspector]` |

### VUC0006: null checks of Unity objects

`CA1510` asks for an `if (x == null) throw new ArgumentNullException(...)` statement to be
replaced with `ArgumentNullException.ThrowIfNull(x)`. For a `UnityEngine.Object` the two differ:
Unity's `==` is also true for a destroyed object, and `ThrowIfNull` lets a destroyed object
through. The warning is suppressed when the checked expression is a `UnityEngine.Object` or a
type derived from it, with `null` on either side of the `==`.

```csharp
public void SetTarget(Transform target) {
    if (target == null) throw new ArgumentNullException(nameof(target)); // CA1510 suppressed
    m_Target = target;
}
```

A check written as `target is null` does not see destroyed objects either, so `CA1510` is still
reported for it. It is also still reported for types that are not Unity objects.

### VUC0007: serialized fields

`IDE0032` suggests turning a field and the property that returns it into an auto-property. Unity
would serialize the auto-property's backing field under a different name, and the values saved
in scenes and assets would be lost. The suggestion is suppressed when the field has
`[SerializeField]` or `[SerializeReference]`.

```csharp
[SerializeField] private int m_MaxHealth; // IDE0032 suppressed

public int MaxHealth => m_MaxHealth;
```

### VUC0008 to VUC0011: the result of OrNull

Microsoft.Unity.Analyzers warns when `is null`, `??`, `?.` or `??=` is used on a Unity object,
because these operators do not treat a destroyed object as null.
[`OrNull`](../extensions/object-extensions.md) turns a destroyed object into a real `null`, so
the operators are correct on its result, and the warning is suppressed there.

```csharp
using UnityEngine;
using Vecerdi.Extensions.UnityCore.Extensions;

public sealed class Follower : MonoBehaviour {
    [SerializeField] private Transform? m_Target;
    private Camera? m_Camera;

    private bool HasTarget => m_Target.OrNull() is not null;                             // UNT0029
    private Transform Target => m_Target.OrNull() ?? transform;                          // UNT0007
    private string? TargetName => m_Target.OrNull()?.name;                               // UNT0008
    private Camera ViewCamera => ObjectExtensions.OrNull(ref m_Camera) ??= Camera.main!; // UNT0023
}
```

The call to `OrNull` has to be the operand itself: the expression before `is`, `?.`, `??` or
`??=`. Parentheses around it are allowed. Only the package's
`ObjectExtensions.OrNull` counts. A method of the same name in another class does not suppress
anything.

### VUC0012 to VUC0014: [ShowInInspector]

These three apply only in a project that uses Odin Inspector. Odin's `[ShowInInspector]` draws
members that Unity does not serialize, and reads and writes them through reflection. The
analyzers do not see that use, and report the following on such members:

- `CA1822`: an instance member that uses no instance data should be static. Odin draws static
  members after the instance ones, so making the member static changes its place in the
  inspector.
- `IDE0044`: a field that the code never assigns should be `readonly`. The inspector assigns
  it.
- `CA1823`: a private field that the code never reads is unused. The inspector reads it.

```csharp
[ShowInInspector] private bool m_ShowDebugInfo;         // IDE0044 and CA1823 suppressed
[ShowInInspector] private string BuildLabel => "Local"; // CA1822 suppressed
```

The attribute is recognised by its full name, `Sirenix.OdinInspector.ShowInInspectorAttribute`.
The package does not depend on Odin Inspector.

## See also

- [Priority events](../events/priority-events.md): the `[Subscribable]` generator and its
  diagnostics.
- [Object extensions](../extensions/object-extensions.md): `OrNull` and destroyed Unity objects.
