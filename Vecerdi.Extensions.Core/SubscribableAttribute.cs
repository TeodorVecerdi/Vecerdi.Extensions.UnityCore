namespace Vecerdi.Extensions.UnityCore;

/// <summary>
/// Marks a field to generate a subscribable property wrapper. The containing class must be <c>partial</c>; the
/// generator ships with the package (<c>Core/Analyzers/</c>) and runs on the Core assembly and every assembly that
/// references it.
/// </summary>
/// <example>
/// <code>
/// [Subscribable]
/// private readonly PriorityEvent&lt;bool&gt; m_HoverStateChanged = new();
/// </code>
/// Generates:
/// <code>
/// public ISubscribable&lt;bool&gt; HoverStateChanged {
///     get =&gt; m_HoverStateChanged;
///     set { }
/// }
/// </code>
/// </example>
[AttributeUsage(AttributeTargets.Field, AllowMultiple = false)]
public sealed class SubscribableAttribute : Attribute {
    /// <summary>
    /// Optional custom property name. If not specified, the name is derived from the field name.
    /// </summary>
    public string? PropertyName { get; set; }
}
