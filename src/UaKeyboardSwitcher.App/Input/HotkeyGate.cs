namespace UaKeyboardSwitcher.App.Input;

/// <summary>
/// Tells the keyboard hook whether to let Pause through to the foreground program.
/// Written by <see cref="ConversionService"/>, read by the hook callback, which
/// cannot afford to look up the foreground process itself.
/// </summary>
internal sealed class HotkeyGate
{
    private volatile bool _passThrough;

    /// <summary>True while the foreground program is in the exclusion list.</summary>
    public bool PassThrough
    {
        get => _passThrough;
        set => _passThrough = value;
    }
}
