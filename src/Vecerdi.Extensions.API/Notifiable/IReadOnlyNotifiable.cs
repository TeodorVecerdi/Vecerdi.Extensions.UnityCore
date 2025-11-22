using Vecerdi.Extensions.UnityCore.Events;

namespace Vecerdi.Extensions.UnityCore.Notifiable;

public interface IReadOnlyNotifiable<T> {
    public ISubscribable<T> ValueChanged { get; set; }
    public T Value { get; }
}
