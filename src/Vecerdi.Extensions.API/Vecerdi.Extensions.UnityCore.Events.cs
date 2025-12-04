// ReSharper disable CheckNamespace

namespace Vecerdi.Extensions.UnityCore.Events;

public interface ISubscribable {
    void InvokeEvent();
}

public interface ISubscribable<in T> {
    void InvokeEvent(T arg);
}

public interface ISubscribable<in T1, in T2> {
    void InvokeEvent(T1 arg1, T2 arg2);
}

public class PriorityEvent : ISubscribable {
    public void InvokeEvent() => throw null!;
}

public class PriorityEvent<T> : ISubscribable<T> {
    public void InvokeEvent(T arg) => throw null!;
}

public class PriorityEvent<T1, T2> : ISubscribable<T1, T2> {
    public void InvokeEvent(T1 arg1, T2 arg2) => throw null!;
}
