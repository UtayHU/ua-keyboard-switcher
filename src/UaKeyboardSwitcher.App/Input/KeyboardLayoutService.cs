using static UaKeyboardSwitcher.App.Interop.NativeMethods;

namespace UaKeyboardSwitcher.App.Input;

/// <summary>
/// Reads and switches the keyboard layout of the foreground window within the EN ⇄ UK pair.
/// </summary>
internal sealed class KeyboardLayoutService
{
    public const ushort EnglishUs = 0x0409;
    public const ushort Ukrainian = 0x0422;

    public nint GetLayout(nint window)
    {
        uint threadId = GetWindowThreadProcessId(window, out _);
        return GetKeyboardLayout(threadId);
    }

    /// <summary>
    /// Returns the installed layout on the other side of the EN ⇄ UK pair,
    /// or <c>null</c> when <paramref name="current"/> is outside the pair or the other side is not installed.
    /// </summary>
    public nint? FindTarget(nint current)
    {
        ushort targetLanguage = LanguageOf(current) switch
        {
            EnglishUs => Ukrainian,
            Ukrainian => EnglishUs,
            _ => 0
        };

        return targetLanguage == 0 ? null : FindLayout(targetLanguage);
    }

    /// <summary>
    /// Returns the first installed layout for <paramref name="language"/> (a LANGID such as
    /// <see cref="EnglishUs"/>), or <c>null</c> when none is installed.
    /// </summary>
    public nint? FindLayout(ushort language)
    {
        foreach (nint layout in GetInstalledLayouts())
        {
            if (LanguageOf(layout) == language)
            {
                return layout;
            }
        }

        return null;
    }

    public void Switch(nint window, nint layout)
    {
        PostMessage(window, WM_INPUTLANGCHANGEREQUEST, 0, layout);
    }

    public static nint[] GetInstalledLayouts()
    {
        int count = GetKeyboardLayoutList(0, null);
        var layouts = new nint[count];
        count = GetKeyboardLayoutList(layouts.Length, layouts);
        return layouts[..count];
    }

    // The low word of an HKL is the input language identifier.
    private static ushort LanguageOf(nint layout) => (ushort)(layout & 0xFFFF);
}
