namespace UaKeyboardSwitcher.Core.Tests;

/// <summary>
/// Test helper that emulates typing on a US keyboard: turns text into key events
/// and maps recorded keystrokes back to US characters.
/// </summary>
internal static class UsKeyboard
{
    public const uint LeftShift = 0xA0;
    public const uint LeftControl = 0xA2;
    public const uint RightAlt = 0xA5;

    private const string Unshifted = "`1234567890-=qwertyuiop[]\\asdfghjkl;'zxcvbnm,./ ";
    private const string Shifted = "~!@#$%^&*()_+QWERTYUIOP{}|ASDFGHJKL:\"ZXCVBNM<>? ";

    private static readonly uint[] VirtualKeys =
    [
        0xC0, 0x31, 0x32, 0x33, 0x34, 0x35, 0x36, 0x37, 0x38, 0x39, 0x30, 0xBD, 0xBB,
        0x51, 0x57, 0x45, 0x52, 0x54, 0x59, 0x55, 0x49, 0x4F, 0x50, 0xDB, 0xDD, 0xDC,
        0x41, 0x53, 0x44, 0x46, 0x47, 0x48, 0x4A, 0x4B, 0x4C, 0xBA, 0xDE,
        0x5A, 0x58, 0x43, 0x56, 0x42, 0x4E, 0x4D, 0xBC, 0xBE, 0xBF,
        0x20
    ];

    /// <summary>Types <paramref name="text"/>, pressing Shift where the character needs it.</summary>
    public static void Type(TypedWordBuffer buffer, string text, bool capsLock = false)
    {
        foreach (char character in text)
        {
            (uint vk, bool shift) = KeyFor(character, capsLock);

            if (shift)
            {
                buffer.Process(Down(LeftShift));
            }

            buffer.Process(Down(vk, capsLock));
            buffer.Process(Up(vk, capsLock));

            if (shift)
            {
                buffer.Process(Up(LeftShift));
            }
        }
    }

    public static void Press(TypedWordBuffer buffer, uint vk)
    {
        buffer.Process(Down(vk));
        buffer.Process(Up(vk));
    }

    public static KeyEvent Down(uint vk, bool capsLock = false) => new(vk, ScanCodeFor(vk), true, capsLock);

    public static KeyEvent Up(uint vk, bool capsLock = false) => new(vk, ScanCodeFor(vk), false, capsLock);

    /// <summary>The character a US layout produces for the keystroke.</summary>
    public static char CharacterFor(KeyStroke stroke)
    {
        int index = Array.IndexOf(VirtualKeys, stroke.VirtualKey);
        if (index < 0)
        {
            throw new ArgumentException("Unknown key.", nameof(stroke));
        }

        bool isLetter = char.IsLetter(Unshifted[index]);
        bool upper = isLetter ? stroke.Shift ^ stroke.CapsLock : stroke.Shift;

        return upper ? Shifted[index] : Unshifted[index];
    }

    /// <summary>Text the recorded keystrokes produce on a US layout.</summary>
    public static string TextOf(IEnumerable<KeyStroke> strokes) =>
        new(strokes.Select(CharacterFor).ToArray());

    private static (uint Vk, bool Shift) KeyFor(char character, bool capsLock)
    {
        int index = Unshifted.IndexOf(character);
        bool shifted = false;

        if (index < 0)
        {
            index = Shifted.IndexOf(character);
            shifted = true;
        }

        if (index < 0)
        {
            throw new ArgumentException($"Character U+{(int)character:X4} is not on a US keyboard.", nameof(character));
        }

        if (capsLock && char.IsLetter(character))
        {
            shifted = !shifted;
        }

        return (VirtualKeys[index], shifted);
    }

    // Tests only need a stable, distinct scan code per key.
    private static ushort ScanCodeFor(uint vk) => (ushort)(0x100 + vk);
}
