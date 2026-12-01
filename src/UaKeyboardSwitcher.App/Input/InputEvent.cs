using UaKeyboardSwitcher.Core;

namespace UaKeyboardSwitcher.App.Input;

/// <summary>
/// An input notification passed from the hook thread (or, for <see cref="PauseChanged"/>,
/// the UI thread) to <see cref="ConversionService"/>.
/// </summary>
internal abstract record InputEvent
{
    public sealed record Key(KeyEvent Event) : InputEvent;

    public sealed record MouseButtonDown : InputEvent
    {
        public static MouseButtonDown Instance { get; } = new();
    }

    public sealed record ForegroundChanged : InputEvent
    {
        public static ForegroundChanged Instance { get; } = new();
    }

    /// <summary>Keyboard focus moved to another element (possibly within the same window).</summary>
    public sealed record FocusChanged : InputEvent
    {
        public static FocusChanged Instance { get; } = new();
    }

    /// <summary>The user paused or resumed the switcher; <see cref="HotkeyGate.Paused"/> holds the new state.</summary>
    public sealed record PauseChanged : InputEvent
    {
        public static PauseChanged Instance { get; } = new();
    }
}
