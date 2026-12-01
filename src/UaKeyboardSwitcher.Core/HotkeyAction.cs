namespace UaKeyboardSwitcher.Core;

/// <summary>
/// What a press of the conversion hotkey (Pause) should do, given the held modifiers.
/// </summary>
public enum HotkeyAction
{
    /// <summary>Ctrl, Alt or Win is held: do nothing.</summary>
    None,

    /// <summary>No modifiers are held: convert the last typed word.</summary>
    LastWord,

    /// <summary>Only Shift is held: convert the selected text.</summary>
    Selection
}
