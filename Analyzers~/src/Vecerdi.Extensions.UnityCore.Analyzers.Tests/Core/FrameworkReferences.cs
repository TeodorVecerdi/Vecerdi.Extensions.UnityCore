using Microsoft.CodeAnalysis;
using Vecerdi.Extensions.UnityCore.Events;

namespace Vecerdi.Extensions.UnityCore.Analyzers.Tests;

/// <summary>
/// UnityCore's real API (<c>Vecerdi.Extensions.API</c> compiles its <c>Events/</c>, <c>Notifiable/</c> and
/// <c>SubscribableAttribute</c> sources), referenced as metadata so the generator under test only runs on the test's
/// own source, as it does for a Unity assembly that references UnityCore.
/// </summary>
public static class FrameworkReferences {
    public static MetadataReference UnityCore { get; } = MetadataReference.CreateFromFile(typeof(PriorityEvent).Assembly.Location);
}
