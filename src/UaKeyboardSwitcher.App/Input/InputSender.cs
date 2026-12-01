using System.ComponentModel;
using System.Runtime.InteropServices;
using UaKeyboardSwitcher.Core;
using static UaKeyboardSwitcher.App.Interop.NativeMethods;

namespace UaKeyboardSwitcher.App.Input;

/// <summary>
/// Applies a <see cref="ReplacementPlan"/> to the focused control with a single SendInput call.
/// </summary>
internal sealed class InputSender
{
    private const ushort BackspaceScanCode = 0x0E;

    public void Send(ReplacementPlan plan)
    {
        if (plan.IsEmpty)
        {
            return;
        }

        var inputs = new INPUT[(plan.Backspaces + plan.Text.Length) * 2];
        int index = 0;

        for (int i = 0; i < plan.Backspaces; i++)
        {
            inputs[index++] = Key((ushort)VirtualKeyCodes.Back, BackspaceScanCode, 0);
            inputs[index++] = Key((ushort)VirtualKeyCodes.Back, BackspaceScanCode, KEYEVENTF_KEYUP);
        }

        // Unicode input does not depend on the active layout.
        foreach (char character in plan.Text)
        {
            inputs[index++] = Key(0, character, KEYEVENTF_UNICODE);
            inputs[index++] = Key(0, character, KEYEVENTF_UNICODE | KEYEVENTF_KEYUP);
        }

        uint sent = SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<INPUT>());
        if (sent != inputs.Length)
        {
            // Typically UIPI: the target window runs with higher integrity.
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }
    }

    private static INPUT Key(ushort virtualKey, ushort scanCode, uint flags) => new()
    {
        type = INPUT_KEYBOARD,
        u = new InputUnion
        {
            ki = new KEYBDINPUT { wVk = virtualKey, wScan = scanCode, dwFlags = flags }
        }
    };
}
