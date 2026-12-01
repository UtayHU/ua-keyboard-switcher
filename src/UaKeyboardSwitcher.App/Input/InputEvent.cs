using UaKeyboardSwitcher.Core;

namespace UaKeyboardSwitcher.App.Input;

/// <summary>
/// An input notification passed from the hook thread to <see cref="ConversionService"/>.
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
}
