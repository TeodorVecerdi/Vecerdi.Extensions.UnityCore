using Vecerdi.Extensions.UnityCore.Events;

namespace Vecerdi.Extensions.UnityCore.Notifiable;

public interface IReadOnlyNotifiable<T> {
    ISubscribable<T> ValueChanged { get; set; }
    T Value { get; }
}
