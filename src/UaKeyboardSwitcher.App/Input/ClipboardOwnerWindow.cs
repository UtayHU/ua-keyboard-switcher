using System.Windows.Interop;

namespace UaKeyboardSwitcher.App.Input;

/// <summary>
/// Invisible message-only window used as the clipboard owner. Create it on the WPF UI thread:
/// its message loop answers WM_DESTROYCLIPBOARD so other programs' EmptyClipboard never hangs.
/// </summary>
internal sealed class ClipboardOwnerWindow : IDisposable
{
    private static readonly nint HWND_MESSAGE = -3;

    private readonly HwndSource _source = new(new HwndSourceParameters("UaKeyboardSwitcher.ClipboardOwner")
    {
        ParentWindow = HWND_MESSAGE,
        WindowStyle = 0,
        Width = 0,
        Height = 0
    });

    public nint Handle => _source.Handle;

    public void Dispose() => _source.Dispose();
}
