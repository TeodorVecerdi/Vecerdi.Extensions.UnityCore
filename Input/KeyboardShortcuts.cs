using Unity.Scripting.LifecycleManagement;

namespace Vecerdi.Extensions.UnityCore.Input;

/// <summary>
/// Static accessor for the keyboard shortcuts system.
/// Provides DI-free access to keyboard shortcut functionality for assemblies
/// that cannot depend on the DI infrastructure.
/// </summary>
/// <remarks>
/// The provider must be set during application initialization, typically as part
/// of registering the keyboard shortcuts service in the DI container.
/// </remarks>
[NoAutoStaticsCleanup]
public static class KeyboardShortcuts {
    private static IKeyboardShortcutsProvider? s_Provider;

    /// <summary>
    /// Gets whether the keyboard shortcuts provider has been initialized.
    /// </summary>
    public static bool IsInitialized => s_Provider is not null;

    /// <summary>
    /// Gets the current keyboard shortcuts provider.
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown if the provider has not been set.</exception>
    public static IKeyboardShortcutsProvider Provider => s_Provider ?? throw new InvalidOperationException("KeyboardShortcuts provider has not been initialized. Ensure the keyboard shortcuts service is registered and initialized before accessing this property.");

    /// <summary>
    /// Sets the keyboard shortcuts provider. This should be called during service initialization.
    /// </summary>
    /// <param name="provider">The provider instance to use.</param>
    /// <exception cref="InvalidOperationException">Thrown if a provider has already been set.</exception>
    public static void SetProvider(IKeyboardShortcutsProvider provider) {
        ArgumentNullException.ThrowIfNull(provider);
        if (s_Provider is not null) {
            throw new InvalidOperationException("KeyboardShortcuts provider has already been set. The provider can only be set once during application initialization.");
        }

        s_Provider = provider;
    }

    /// <summary>
    /// Resets the provider. This is primarily intended for testing or hot-reload scenarios.
    /// </summary>
    public static void ResetProvider() {
        s_Provider = null;
    }
}
