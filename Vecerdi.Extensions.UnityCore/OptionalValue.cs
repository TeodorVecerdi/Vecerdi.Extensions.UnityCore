using UnityEngine;

namespace Vecerdi.Extensions.UnityCore;

[Serializable]
public struct OptionalValue<T>(T value, bool enabled = false) {
    [SerializeField] private T m_Value = value;
    [SerializeField] private bool m_Enabled = enabled;

    /// <summary>
    /// Gets or sets the value of the optional.
    /// </summary>
    public T Value {
        readonly get => m_Value;
        set => m_Value = value;
    }

    /// <summary>
    /// Gets or sets a value indicating whether this <see cref="OptionalValue{T}"/> is enabled.
    /// </summary>
    public bool Enabled {
        readonly get => m_Enabled;
        set => m_Enabled = value;
    }

    public readonly T? GetValueOrDefault(T? defaultValue = default) => m_Enabled ? m_Value : defaultValue;

    public static implicit operator OptionalValue<T>(T value) => new(value, true);
}
