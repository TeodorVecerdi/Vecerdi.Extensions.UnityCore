using UnityEngine;
using UnityEngine.InputSystem;
using Vecerdi.Extensions.UnityCore.Events;
using Vecerdi.Extensions.UnityCore.Notifiable;

namespace Vecerdi.Extensions.UnityCore.Input;

/// <summary>
/// A simple implementation of <see cref="IKeyboardShortcutsProvider"/> that can be used
/// by applications that don't need the full DI infrastructure.
/// </summary>
/// <remarks>
/// <para>
/// This implementation auto-registers actions from <see cref="InputSystem.actions"/> on demand.
/// Actions are lazily created when first subscribed to via <see cref="Subscribe"/> or <see cref="TrySubscribe"/>.
/// </para>
/// <para>
/// To use this provider, add the component to a GameObject and it will automatically register
/// itself with <see cref="KeyboardShortcuts.SetProvider"/> on Awake.
/// </para>
/// </remarks>
public sealed partial class SimpleKeyboardShortcutsProvider : MonoBehaviour, IKeyboardShortcutsProvider {
    [Subscribable] private readonly Notifiable<bool> m_EnabledState = new(true);
    private readonly Dictionary<string, ManagedInputAction> m_ManagedActions = new();
    private readonly Stack<InputContext> m_ContextStack = new();

    public bool IsEnabled {
        get => m_EnabledState.Value;
        set => m_EnabledState.Value = value;
    }

    private void Awake() {
        KeyboardShortcuts.SetProvider(this);
    }

    private void OnDestroy() {
        // Cleanup all managed actions
        foreach (var managed in m_ManagedActions.Values) {
            managed.Dispose();
        }

        m_ManagedActions.Clear();

        KeyboardShortcuts.ResetProvider();
    }

    public void Subscribe(string actionPath, Action handler, int priority = 0) {
        var managed = GetOrCreateManagedAction(actionPath);
        if (managed is null) {
            throw new ArgumentException($"Action '{actionPath}' was not found in InputSystem.actions.", nameof(actionPath));
        }

        managed.Handlers.Subscribe(handler, priority);
    }

    public bool TrySubscribe(string actionPath, Action handler, int priority = 0) {
        var managed = GetOrCreateManagedAction(actionPath);
        if (managed is null) {
            return false;
        }

        managed.Handlers.Subscribe(handler, priority);
        return true;
    }

    public void Unsubscribe(string actionPath, Action handler) {
        if (!m_ManagedActions.TryGetValue(actionPath, out var managed)) {
            throw new ArgumentException($"Action '{actionPath}' is not registered.", nameof(actionPath));
        }

        managed.Handlers.Unsubscribe(handler);
    }

    public bool TryUnsubscribe(string actionPath, Action handler) {
        if (!m_ManagedActions.TryGetValue(actionPath, out var managed)) {
            return false;
        }

        managed.Handlers.Unsubscribe(handler);
        return true;
    }

    public bool IsModifierPressed(KeyboardModifiers modifiers) {
        if (modifiers == KeyboardModifiers.None) return true;

        var pressed = GetPressedModifiers();
        return (pressed & modifiers) == modifiers;
    }

    public KeyboardModifiers GetPressedModifiers() {
        var modifiers = KeyboardModifiers.None;
        var keyboard = Keyboard.current;
        if (keyboard is null) return modifiers;

        if (keyboard.shiftKey.isPressed) modifiers |= KeyboardModifiers.Shift;
        if (keyboard.ctrlKey.isPressed) modifiers |= KeyboardModifiers.Control;
        if (keyboard.altKey.isPressed) modifiers |= KeyboardModifiers.Alt;

        return modifiers;
    }

    public bool IsModifierSupported(KeyboardModifiers modifier) => true;

    public void DisableAction(string actionPath) {
        if (m_ManagedActions.TryGetValue(actionPath, out var managed)) {
            managed.ManuallyDisabled = true;
        }
    }

    public void EnableAction(string actionPath) {
        if (m_ManagedActions.TryGetValue(actionPath, out var managed)) {
            managed.ManuallyDisabled = false;
        }
    }

    public bool IsActionEnabled(string actionPath) {
        if (!m_ManagedActions.TryGetValue(actionPath, out var managed)) {
            return false;
        }

        return !managed.IsDisabled;
    }

    public IDisposable PushExclusiveContext(string contextName, params ReadOnlySpan<string> allowedActions) {
        var context = new InputContext(contextName, InputContextMode.Exclusive, [..allowedActions], this);
        m_ContextStack.Push(context);
        ApplyContextStack();
        return context;
    }

    public IDisposable PushDisabledContext(string contextName, params ReadOnlySpan<string> disabledActions) {
        var context = new InputContext(contextName, InputContextMode.DisableSpecific, [..disabledActions], this);
        m_ContextStack.Push(context);
        ApplyContextStack();
        return context;
    }

    private ManagedInputAction? GetOrCreateManagedAction(string actionPath) {
        if (m_ManagedActions.TryGetValue(actionPath, out var existing)) {
            return existing;
        }

        var action = InputSystem.actions?.FindAction(actionPath);
        if (action is null) {
            return null;
        }

        action.Enable();
        var managed = new ManagedInputAction(actionPath, action, this);
        m_ManagedActions.Add(actionPath, managed);
        return managed;
    }

    private void OnActionPerformed(ManagedInputAction managed) {
        if (!m_EnabledState.Value) return;
        if (managed.ManuallyDisabled || managed.ContextDisabled) return;

        managed.Handlers.InvokeEvent();
    }

    private void ApplyContextStack() {
        // Reset all context-disabled states
        foreach (var managed in m_ManagedActions.Values) {
            managed.ContextDisabled = false;
        }

        // Apply contexts from bottom to top of stack
        foreach (var context in m_ContextStack.Reverse()) {
            switch (context.Mode) {
                case InputContextMode.Exclusive:
                    // Disable everything except allowed actions
                    foreach (var (path, managed) in m_ManagedActions) {
                        if (!context.ActionPaths.Contains(path)) {
                            managed.ContextDisabled = true;
                        }
                    }

                    break;

                case InputContextMode.DisableSpecific:
                    // Only disable specified actions
                    foreach (var path in context.ActionPaths) {
                        if (m_ManagedActions.TryGetValue(path, out var managed)) {
                            managed.ContextDisabled = true;
                        }
                    }

                    break;
            }
        }
    }

    private void PopContext(InputContext context) {
        // Rebuild stack without the context being removed
        var remainingContexts = m_ContextStack.Where(c => c != context).ToList();
        m_ContextStack.Clear();
        foreach (var ctx in Enumerable.Reverse(remainingContexts)) {
            m_ContextStack.Push(ctx);
        }

        ApplyContextStack();
    }

    private sealed class ManagedInputAction : IDisposable {
        private readonly Action<InputAction.CallbackContext> m_PerformedHandler;

        public string ActionPath { get; }
        public InputAction Action { get; }
        public PriorityEvent Handlers { get; } = new();
        public bool ManuallyDisabled { get; set; }
        public bool ContextDisabled { get; set; }
        public bool IsDisabled => ManuallyDisabled || ContextDisabled || !Action.enabled;

        public ManagedInputAction(string actionPath, InputAction action, SimpleKeyboardShortcutsProvider provider) {
            ActionPath = actionPath;
            Action = action;

            m_PerformedHandler = _ => provider.OnActionPerformed(this);
            Action.performed += m_PerformedHandler;
        }

        public void Dispose() {
            Action.performed -= m_PerformedHandler;
        }
    }

    private enum InputContextMode {
        /// <summary>Only allowed actions are enabled; all others disabled.</summary>
        Exclusive,

        /// <summary>Only specified actions are disabled; all others remain as-is.</summary>
        DisableSpecific,
    }

    private sealed class InputContext(string name, InputContextMode mode, HashSet<string> actionPaths, SimpleKeyboardShortcutsProvider provider) : IDisposable {
        private bool m_Disposed;

        public string Name { get; } = name;
        public InputContextMode Mode { get; } = mode;
        public HashSet<string> ActionPaths { get; } = actionPaths;

        public void Dispose() {
            if (m_Disposed) return;
            m_Disposed = true;
            provider.PopContext(this);
        }
    }
}
