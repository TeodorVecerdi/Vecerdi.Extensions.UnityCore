using Vecerdi.Extensions.UnityCore.Events;

namespace Vecerdi.Extensions.UnityCore.Input;

/// <summary>
/// Provides a generic interface for keyboard shortcut management that can be used
/// without direct dependency on DI infrastructure.
/// </summary>
/// <remarks>
/// This interface is intended for assemblies that need access to keyboard shortcuts
/// but cannot or should not depend on the full DI system. For application-level code
/// that uses DI, prefer using the strongly-typed service interface instead.
/// </remarks>
public interface IKeyboardShortcutsProvider {
    /// <summary>
    /// Gets or sets whether all keyboard shortcuts are currently enabled.
    /// When disabled, no shortcut events will be raised.
    /// </summary>
    bool IsEnabled { get; set; }

    /// <summary>
    /// Gets the subscribable event for when the enabled state changes.
    /// The bool parameter indicates the new enabled state.
    /// </summary>
    ISubscribable<bool> EnabledStateChanged { get; }

    /// <summary>
    /// Subscribes to a keyboard shortcut action by its path (e.g., "UI/Submit", "Player/TogglePlayback").
    /// Throws if the action is not found.
    /// </summary>
    /// <param name="actionPath">The path of the input action (e.g., "UI/Submit").</param>
    /// <param name="handler">The handler to invoke when the action is performed.</param>
    /// <param name="priority">Optional priority for handler ordering (lower values run first).</param>
    /// <exception cref="ArgumentException">Thrown if the action path is not found.</exception>
    void Subscribe(string actionPath, Action handler, int priority = 0);

    /// <summary>
    /// Attempts to subscribe to a keyboard shortcut action by its path.
    /// </summary>
    /// <param name="actionPath">The path of the input action (e.g., "UI/Submit").</param>
    /// <param name="handler">The handler to invoke when the action is performed.</param>
    /// <param name="priority">Optional priority for handler ordering (lower values run first).</param>
    /// <returns>True if the action was found and subscription succeeded; false otherwise.</returns>
    bool TrySubscribe(string actionPath, Action handler, int priority = 0);

    /// <summary>
    /// Unsubscribes from a keyboard shortcut action.
    /// Throws if the action is not found.
    /// </summary>
    /// <param name="actionPath">The path of the input action.</param>
    /// <param name="handler">The handler to remove.</param>
    /// <exception cref="ArgumentException">Thrown if the action path is not found.</exception>
    void Unsubscribe(string actionPath, Action handler);

    /// <summary>
    /// Attempts to unsubscribe from a keyboard shortcut action.
    /// </summary>
    /// <param name="actionPath">The path of the input action.</param>
    /// <param name="handler">The handler to remove.</param>
    /// <returns>True if the action was found and handler removed; false otherwise.</returns>
    bool TryUnsubscribe(string actionPath, Action handler);

    /// <summary>
    /// Checks if a specific modifier (or combination of modifiers) is currently pressed.
    /// </summary>
    /// <param name="modifiers">The modifier(s) to check.</param>
    /// <returns>True if all specified modifiers are pressed; false otherwise.</returns>
    bool IsModifierPressed(KeyboardModifiers modifiers);

    /// <summary>
    /// Gets all currently pressed modifiers as a flags enum.
    /// </summary>
    /// <returns>A <see cref="KeyboardModifiers"/> value representing all currently pressed modifiers.</returns>
    KeyboardModifiers GetPressedModifiers();

    /// <summary>
    /// Checks if a specific modifier is supported by this implementation.
    /// </summary>
    /// <param name="modifier">The modifier to check.</param>
    /// <returns>True if the modifier is supported and can be queried; false otherwise.</returns>
    bool IsModifierSupported(KeyboardModifiers modifier);

    /// <summary>
    /// Temporarily disables a specific action by its path.
    /// </summary>
    /// <param name="actionPath">The path of the input action to disable.</param>
    void DisableAction(string actionPath);

    /// <summary>
    /// Re-enables a previously disabled action.
    /// </summary>
    /// <param name="actionPath">The path of the input action to enable.</param>
    void EnableAction(string actionPath);

    /// <summary>
    /// Checks if a specific action is currently enabled.
    /// </summary>
    /// <param name="actionPath">The path of the input action.</param>
    /// <returns>True if the action is enabled; false if disabled or not found.</returns>
    bool IsActionEnabled(string actionPath);

    /// <summary>
    /// Pushes an input context that disables all actions except those explicitly allowed.
    /// Useful for modal UI or exclusive input modes (e.g., vimium-like navigation).
    /// </summary>
    /// <param name="contextName">A unique name for this context (for debugging/logging).</param>
    /// <param name="allowedActions">Action paths that should remain active in this context.</param>
    /// <returns>A disposable that, when disposed, pops this context.</returns>
    IDisposable PushExclusiveContext(string contextName, params ReadOnlySpan<string> allowedActions);

    /// <summary>
    /// Pushes an input context that disables specific actions while allowing all others.
    /// </summary>
    /// <param name="contextName">A unique name for this context.</param>
    /// <param name="disabledActions">Action paths that should be disabled in this context.</param>
    /// <returns>A disposable that, when disposed, pops this context.</returns>
    IDisposable PushDisabledContext(string contextName, params ReadOnlySpan<string> disabledActions);
}
