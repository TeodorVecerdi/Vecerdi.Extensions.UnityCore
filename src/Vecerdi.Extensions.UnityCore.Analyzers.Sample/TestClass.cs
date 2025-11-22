using System.Diagnostics.CodeAnalysis;
using Vecerdi.Extensions.UnityCore.Events;

namespace Vecerdi.Extensions.UnityCore.SourceGenerator.Sample;

[SuppressMessage("Performance", "CA1823:Avoid unused private fields")]
[SuppressMessage("Style", "IDE1006:Naming Styles")]
[SuppressMessage("ReSharper", "InconsistentNaming")]
public partial class TestClass {
    [SubscribableProperty]
    private readonly PriorityEvent m_NoArgs = new();

    [SubscribableProperty]
    private readonly PriorityEvent<bool> m_HoverStateChanged = new();

    [SubscribableProperty]
    private readonly PriorityEvent<int> _clickCount = new();

    [SubscribableProperty]
    private readonly PriorityEvent<string> m_Message = new();

    [SubscribableProperty]
    private readonly PriorityEvent<int, string> k_TwoArgs = new();

    // Test camelCase support
    [SubscribableProperty]
    private readonly PriorityEvent<bool> myEvent = new();
}
