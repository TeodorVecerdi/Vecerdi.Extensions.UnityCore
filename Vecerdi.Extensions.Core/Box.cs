namespace Vecerdi.Extensions.UnityCore;

public sealed class Box<T>(T value) {
    public T Value { get; set; } = value;

    public static implicit operator T(Box<T> box) => box.Value;

    public override string ToString() => Value?.ToString() ?? "null";
}
