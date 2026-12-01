namespace UaKeyboardSwitcher.App.Input;

/// <summary>
/// Tells the keyboard hook whether to let Pause through to the foreground program, and
/// <see cref="ConversionService"/> whether the switcher is paused. The hook callback
/// cannot afford to look up the foreground process itself.
/// </summary>
internal sealed class HotkeyGate
{
    private volatile bool _foregroundExcluded;
    private volatile bool _paused;

    /// <summary>True while the foreground program is in the exclusion list. Written by <see cref="ConversionService"/>.</summary>
    public bool ForegroundExcluded
    {
        get => _foregroundExcluded;
        set => _foregroundExcluded = value;
    }

    /// <summary>True while the user has paused the switcher from the tray. Written by the UI thread.</summary>
    public bool Paused
    {
        get => _paused;
        set => _paused = value;
    }

    /// <summary>True when Pause must reach the foreground program unchanged.</summary>
    public bool PassThrough => _foregroundExcluded || _paused;
}
