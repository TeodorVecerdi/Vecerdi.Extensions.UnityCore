using Vecerdi.Extensions.UnityCore.Events;

namespace Vecerdi.Extensions.UnityCore.Analyzers.Sample;

public partial class MultiGenericClass<TKey, TValue> where TKey : notnull where TValue : class, new() {
    [Subscribable]
    private readonly PriorityEvent<TKey> m_KeyChanged = new();

    [Subscribable]
    private readonly PriorityEvent<TValue> m_ValueChanged = new();
}
