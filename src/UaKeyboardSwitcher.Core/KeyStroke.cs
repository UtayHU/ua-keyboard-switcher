namespace UaKeyboardSwitcher.Core;

/// <summary>
/// A physical key press recorded for the current word, independent of the active layout.
/// </summary>
public readonly record struct KeyStroke(ushort ScanCode, uint VirtualKey, bool Shift, bool CapsLock)
{
    // Keystrokes are private user input: never expose them through ToString().
    public override string ToString() => nameof(KeyStroke);
}
