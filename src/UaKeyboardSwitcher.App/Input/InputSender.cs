using System.ComponentModel;
using System.Runtime.InteropServices;
using UaKeyboardSwitcher.Core;
using static UaKeyboardSwitcher.App.Interop.NativeMethods;

namespace UaKeyboardSwitcher.App.Input;

/// <summary>
/// Sends synthetic keyboard input to the focused control: a <see cref="ReplacementPlan"/>
/// or a Ctrl+C / Ctrl+V chord, each with a single SendInput call.
/// </summary>
internal sealed class InputSender
{
    private const ushort BackspaceScanCode = 0x0E;
    private const ushort LeftShiftScanCode = 0x2A;
    private const ushort RightShiftScanCode = 0x36;
    private const ushort LeftControlScanCode = 0x1D;
    private const ushort CScanCode = 0x2E;
    private const ushort VScanCode = 0x2F;
    private const ushort LeftArrowScanCode = 0x4B;
    private const ushort RightArrowScanCode = 0x4D;
    private const ushort VirtualKeyC = 0x43;
    private const ushort VirtualKeyV = 0x56;

    /// <summary>Sends Ctrl+C, first releasing any physically held Shift.</summary>
    public void SendCopy() => SendControlChord(VirtualKeyC, CScanCode);

    /// <summary>Sends Ctrl+V, first releasing any physically held Shift.</summary>
    public void SendPaste() => SendControlChord(VirtualKeyV, VScanCode);

    /// <summary>
    /// Sends key-ups for held Shift keys and Ctrl+<paramref name="virtualKey"/> in one SendInput,
    /// so neither the user's Shift nor its auto-repeat turns the chord into Ctrl+Shift+key.
    /// Shift is not pressed again: the user's physical release later produces a harmless key-up.
    /// </summary>
    private static void SendControlChord(ushort virtualKey, ushort scanCode)
    {
        var inputs = new List<INPUT>(6);

        if (IsPhysicallyDown(VirtualKeyCodes.LeftShift))
        {
            inputs.Add(Key((ushort)VirtualKeyCodes.LeftShift, LeftShiftScanCode, KEYEVENTF_KEYUP));
        }

        if (IsPhysicallyDown(VirtualKeyCodes.RightShift))
        {
            inputs.Add(Key((ushort)VirtualKeyCodes.RightShift, RightShiftScanCode, KEYEVENTF_KEYUP));
        }

        inputs.Add(Key((ushort)VirtualKeyCodes.LeftControl, LeftControlScanCode, 0));
        inputs.Add(Key(virtualKey, scanCode, 0));
        inputs.Add(Key(virtualKey, scanCode, KEYEVENTF_KEYUP));
        inputs.Add(Key((ushort)VirtualKeyCodes.LeftControl, LeftControlScanCode, KEYEVENTF_KEYUP));

        SendAll([.. inputs]);
    }

    /// <summary>
    /// Selects <paramref name="count"/> caret steps to the left of the caret, leaving the caret
    /// at the end of the selection: Left×count, then LShift down, Right×count, LShift up,
    /// all in one SendInput.
    /// </summary>
    public void SelectBeforeCaret(int count)
    {
        if (count <= 0)
        {
            return;
        }

        var inputs = new INPUT[count * 4 + 2];
        int index = 0;

        // Extended flag: the arrow keys, not Numpad 4/6 (which with NumLock on would type digits).
        for (int i = 0; i < count; i++)
        {
            inputs[index++] = Key((ushort)VirtualKeyCodes.Left, LeftArrowScanCode, KEYEVENTF_EXTENDEDKEY);
            inputs[index++] = Key((ushort)VirtualKeyCodes.Left, LeftArrowScanCode, KEYEVENTF_EXTENDEDKEY | KEYEVENTF_KEYUP);
        }

        inputs[index++] = Key((ushort)VirtualKeyCodes.LeftShift, LeftShiftScanCode, 0);

        for (int i = 0; i < count; i++)
        {
            inputs[index++] = Key((ushort)VirtualKeyCodes.Right, RightArrowScanCode, KEYEVENTF_EXTENDEDKEY);
            inputs[index++] = Key((ushort)VirtualKeyCodes.Right, RightArrowScanCode, KEYEVENTF_EXTENDEDKEY | KEYEVENTF_KEYUP);
        }

        inputs[index] = Key((ushort)VirtualKeyCodes.LeftShift, LeftShiftScanCode, KEYEVENTF_KEYUP);

        SendAll(inputs);
    }

    private static bool IsPhysicallyDown(uint virtualKey) => (GetAsyncKeyState((int)virtualKey) & 0x8000) != 0;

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

        SendAll(inputs);
    }

    private static void SendAll(INPUT[] inputs)
    {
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
