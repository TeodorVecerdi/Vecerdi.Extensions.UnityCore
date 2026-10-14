using System.Diagnostics.CodeAnalysis;
using Vecerdi.Extensions.UnityCore.Events;
using Vecerdi.Extensions.UnityCore.Notifiable;

namespace Vecerdi.Extensions.UnityCore.Analyzers.Sample;

[SuppressMessage("Performance", "CA1823:Avoid unused private fields")]
[SuppressMessage("Style", "IDE1006:Naming Styles")]
[SuppressMessage("ReSharper", "InconsistentNaming")]
public partial class TestClass {
    // Test PriorityEvent (original functionality)
    [Subscribable]
    private readonly PriorityEvent m_NoArgs = new();

    [Subscribable]
    private readonly PriorityEvent<bool> m_HoverStateChanged = new();

    [Subscribable]
    private readonly PriorityEvent<int> _clickCount = new();

    [Subscribable]
    private readonly PriorityEvent<string> m_Message = new();

    [Subscribable]
    private readonly PriorityEvent<int, string> k_TwoArgs = new();

    // Test camelCase support
    [Subscribable]
    private readonly PriorityEvent<bool> myEvent = new();

    // Test Notifiable support
    [Subscribable]
    private readonly Notifiable<int> m_CurrentValue = new(0);

    [Subscribable]
    private readonly Notifiable<string> _playerName = new("Player");

    // Test custom property names
    [Subscribable(PropertyName = "CustomName")]
    private readonly PriorityEvent<bool> m_SomeEvent = new();

    [Subscribable(PropertyName = "ValueUpdated")]
    private readonly Notifiable<float> m_Health = new(100f);

    // Test nullable types
    [Subscribable]
    private readonly PriorityEvent<string?> m_NullableString = new();

    [Subscribable]
    private readonly PriorityEvent<int?> m_NullableInt = new();

    [Subscribable]
    private readonly Notifiable<object?> m_NullableObject = new(null);
}
