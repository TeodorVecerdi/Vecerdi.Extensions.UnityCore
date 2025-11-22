using Vecerdi.Extensions.UnityCore.Events;

namespace Vecerdi.Extensions.UnityCore.Analyzers.Sample;

public partial class GenericClass<T> where T : class {
    [Subscribable]
    private readonly PriorityEvent<T> m_ValueChanged = new();

    [Subscribable]
    private readonly PriorityEvent<int> m_Count = new();
}
