namespace Vecerdi.Extensions.UnityCore.Input;

/// <summary>
/// Common keyboard modifier keys that can be checked regardless of the specific input system bindings.
/// </summary>
[Flags]
public enum KeyboardModifiers {
    /// <summary>No modifiers are pressed.</summary>
    None = 0,

    /// <summary>The Shift key is pressed.</summary>
    Shift = 1 << 0,

    /// <summary>The Control key is pressed (Ctrl on Windows/Linux, typically Command on macOS).</summary>
    Control = 1 << 1,

    /// <summary>The Alt key is pressed (Alt on Windows/Linux, Option on macOS).</summary>
    Alt = 1 << 2,
}

public static class KeyboardModifiersExtensions {
    extension(KeyboardModifiers value) {
        public bool HasFlagFast(KeyboardModifiers flag) {
            return (value & flag) != 0;
        }
    }
}
