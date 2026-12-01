using UaKeyboardSwitcher.Core;
using static UaKeyboardSwitcher.App.Interop.NativeMethods;

namespace UaKeyboardSwitcher.App.Input;

/// <summary>
/// Asks Windows what a physical key types in the given installed layout.
/// </summary>
internal sealed class WindowsKeystrokeTranslator : IKeystrokeTranslator
{
    private const int KeyPressed = 0x80;
    private const int KeyToggled = 0x01;

    public string Translate(KeyStroke stroke, nint layout)
    {
        uint virtualKey = MapVirtualKeyEx(stroke.ScanCode, MAPVK_VSC_TO_VK, layout);
        if (virtualKey == 0)
        {
            return string.Empty;
        }

        var keyState = new byte[256];
        if (stroke.Shift)
        {
            keyState[VirtualKeyCodes.Shift] = KeyPressed;
        }

        if (stroke.CapsLock)
        {
            keyState[VirtualKeyCodes.Capital] = KeyToggled;
        }

        var buffer = new char[8];
        int count = ToUnicodeEx(
            virtualKey, stroke.ScanCode, keyState, buffer, buffer.Length, TOUNICODE_NO_STATE_CHANGE, layout);

        // Negative count = dead key; zero = no character. Neither can be retyped.
        return count > 0 ? new string(buffer, 0, count) : string.Empty;
    }
}
