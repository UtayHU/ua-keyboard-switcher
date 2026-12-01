using static UaKeyboardSwitcher.Core.VirtualKeyCodes;

namespace UaKeyboardSwitcher.Core;

/// <summary>
/// Classifies virtual keys by their effect on the typed-word buffer.
/// </summary>
public static class KeyClassifier
{
    public static KeyKind Classify(uint virtualKey) => virtualKey switch
    {
        Pause => KeyKind.Hotkey,
        Space => KeyKind.Space,
        Back => KeyKind.Backspace,

        >= Digit0 and <= Digit9 => KeyKind.Printable,
        >= KeyA and <= KeyZ => KeyKind.Printable,
        >= Oem1 and <= Oem3 => KeyKind.Printable,   // ; = , - . / `
        >= Oem4 and <= Oem7 => KeyKind.Printable,   // [ \ ] '
        Oem102 => KeyKind.Printable,

        Shift or LeftShift or RightShift
            or Control or LeftControl or RightControl
            or Menu or LeftMenu or RightMenu
            or LeftWin or RightWin => KeyKind.Modifier,

        Return or Tab or Escape
            or Left or Up or Right or Down
            or Home or End or Prior or Next
            or Insert or Delete => KeyKind.Reset,
        >= Numpad0 and <= Divide => KeyKind.Reset,
        // Function keys and the context-menu key can move focus or edit text,
        // so the buffer can no longer be trusted after them.
        >= F1 and <= F24 => KeyKind.Reset,
        Apps => KeyKind.Reset,

        _ => KeyKind.Ignored
    };

    public static bool IsShift(uint virtualKey) =>
        virtualKey is Shift or LeftShift or RightShift;
}
