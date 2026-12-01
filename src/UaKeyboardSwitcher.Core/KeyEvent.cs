namespace UaKeyboardSwitcher.Core;

/// <summary>
/// A raw key-down or key-up event observed by the keyboard hook.
/// </summary>
public readonly record struct KeyEvent(uint VirtualKey, ushort ScanCode, bool IsKeyDown, bool CapsLock)
{
    public override string ToString() => nameof(KeyEvent);
}
