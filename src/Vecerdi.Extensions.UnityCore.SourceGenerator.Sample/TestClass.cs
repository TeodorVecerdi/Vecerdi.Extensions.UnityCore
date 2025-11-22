using System.Diagnostics.CodeAnalysis;
using Vecerdi.Extensions.UnityCore.Events;

namespace Vecerdi.Extensions.UnityCore.SourceGenerator.Sample;

[SuppressMessage("Performance", "CA1823:Avoid unused private fields")]
[SuppressMessage("Style", "IDE1006:Naming Styles")]
[SuppressMessage("ReSharper", "InconsistentNaming")]
#pragma warning disable VSP0001
public class TestClass {
#pragma warning restore VSP0001
    [SubscribableProperty]
    private readonly PriorityEvent<bool> m_HoverStateChanged = new();

    [SubscribableProperty]
    private readonly PriorityEvent<int> _clickCount = new();

    [SubscribableProperty]
    private readonly PriorityEvent<string> m_Message = new();
}
