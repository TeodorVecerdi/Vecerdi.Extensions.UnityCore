namespace Vecerdi.Extensions.UnityCore.Notifiable;

public interface INotifiable<T> : IReadOnlyNotifiable<T> {
    new T Value { get; set; }
    void SetValueWithoutNotify(T value);
    void SetValueAndForceNotify(T value);
}
