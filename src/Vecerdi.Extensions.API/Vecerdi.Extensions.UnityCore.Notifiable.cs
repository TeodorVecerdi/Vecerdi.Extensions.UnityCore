using Vecerdi.Extensions.UnityCore.Events;

// ReSharper disable CheckNamespace
// ReSharper disable UnusedParameter.Local

namespace Vecerdi.Extensions.UnityCore.Notifiable;

public interface INotifiable<T> : IReadOnlyNotifiable<T> {
    new T Value { get; set; }
    void SetValueWithoutNotify(T value);
}

public interface IReadOnlyNotifiable<T> {
    ISubscribable<T> ValueChanged { get; set; }
    T Value { get; }
}

public class Notifiable<T> : INotifiable<T> {
    public ISubscribable<T> ValueChanged {
        get => throw null!;
        set => throw null!;
    }

    public T Value {
        get => throw null!;
        set => throw null!;
    }

    public Notifiable(T initialValue) => throw null!;
    public void SetValueWithoutNotify(T value) => throw null!;
}
