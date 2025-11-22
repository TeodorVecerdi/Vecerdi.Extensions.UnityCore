using System.Diagnostics.CodeAnalysis;
using Vecerdi.Extensions.UnityCore.Events;

namespace Vecerdi.Extensions.UnityCore.SourceGenerator.Sample;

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
    private readonly PriorityEvent<int> clickCount = new();

    [SubscribableProperty]
    private readonly PriorityEvent<string> m_Message = new();

    [SubscribableProperty]
    private readonly PriorityEvent<int, string> k_TwoArgs = new();

    // Test various prefix patterns
    [SubscribableProperty]
    private readonly PriorityEvent<bool> s_StaticStyle = new();

    [SubscribableProperty]
    private readonly PriorityEvent<int> __doubleUnderscore = new();

    [SubscribableProperty]
    private readonly PriorityEvent<int> m___tripleUnderscore = new();

    [SubscribableProperty]
    private readonly PriorityEvent<int> ____justUnderscores = new();
}
