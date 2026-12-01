namespace UaKeyboardSwitcher.Core;

/// <summary>
/// How a key affects the typed-word buffer.
/// </summary>
public enum KeyKind
{
    /// <summary>Has no effect on the buffer (for example CapsLock, NumLock, media keys).</summary>
    Ignored,

    /// <summary>Produces a character in the main key block.</summary>
    Printable,

    /// <summary>The space bar; separates words.</summary>
    Space,

    /// <summary>Removes the last recorded keystroke.</summary>
    Backspace,

    /// <summary>Moves the caret or edits text in a way the buffer cannot follow.</summary>
    Reset,

    /// <summary>Shift, Ctrl, Alt or Win.</summary>
    Modifier,

    /// <summary>The conversion hotkey (Pause).</summary>
    Hotkey
}
