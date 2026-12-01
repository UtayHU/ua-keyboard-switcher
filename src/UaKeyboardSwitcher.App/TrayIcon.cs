using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using static UaKeyboardSwitcher.App.Interop.NativeMethods;

namespace UaKeyboardSwitcher.App;

/// <summary>Commands the user can pick from the tray icon.</summary>
internal enum TrayCommand
{
    TogglePause = 1,
    OpenSettings,
    ToggleAutostart,
    ToggleElevatedAutostart,
    ShowWindow,
    Exit
}

/// <summary>Autostart check marks for the tray menu, read right before it opens.</summary>
internal readonly record struct TrayMenuState(bool Autostart, bool ElevatedAutostart, bool AutostartBusy);

/// <summary>
/// Notification-area icon with a native context menu, built on <c>Shell_NotifyIcon</c>
/// without WinForms. Create and use it on the WPF UI thread: its hidden window is served
/// by the UI thread's message loop and <see cref="CommandInvoked"/> is raised there.
/// </summary>
internal sealed class TrayIcon : IDisposable
{
    private const string AppName = "UA Keyboard Switcher";
    private const uint IconId = 1;
    private const uint CallbackMessage = WM_APP + 1;

    private readonly HwndSource _window;
    private readonly uint _taskbarCreatedMessage;
    private readonly string _iconPath;
    private readonly string _pausedIconPath;

    private nint _icon;
    private nint _pausedIcon;
    private bool _paused;
    private bool _added;
    private bool _disposed;

    public TrayIcon()
    {
        string assets = Path.Combine(AppContext.BaseDirectory, "Assets");
        _iconPath = Path.Combine(assets, "tray.ico");
        _pausedIconPath = Path.Combine(assets, "tray-paused.ico");

        // A hidden top-level window, not message-only: broadcast TaskbarCreated
        // never reaches message-only windows.
        _window = new HwndSource(new HwndSourceParameters("UaKeyboardSwitcher.Tray")
        {
            WindowStyle = 0,
            ExtendedWindowStyle = (int)WS_EX_TOOLWINDOW,
            Width = 0,
            Height = 0
        });
        _window.AddHook(WndProc);

        _taskbarCreatedMessage = RegisterWindowMessage("TaskbarCreated");

        // When running elevated, UIPI would drop these messages coming from Explorer.
        ChangeWindowMessageFilterEx(_window.Handle, _taskbarCreatedMessage, MSGFLT_ALLOW, 0);
        ChangeWindowMessageFilterEx(_window.Handle, CallbackMessage, MSGFLT_ALLOW, 0);
    }

    /// <summary>Raised on the UI thread after the user picks a menu item or double-clicks the icon.</summary>
    public event Action<TrayCommand>? CommandInvoked;

    /// <summary>Supplies the autostart check marks each time the menu opens.</summary>
    public Func<TrayMenuState>? MenuStateProvider { get; set; }

    /// <summary>Adds the icon to the notification area.</summary>
    public void Show()
    {
        LoadIcons();
        Add();
    }

    /// <summary>Switches icon and tooltip between the running and paused look.</summary>
    public void SetPaused(bool paused)
    {
        _paused = paused;
        if (!_added)
        {
            return;
        }

        NOTIFYICONDATAW data = CreateData(NIF_ICON | NIF_TIP | NIF_SHOWTIP);
        Shell_NotifyIcon(NIM_MODIFY, ref data);
    }

    /// <summary>Shows a notification next to the icon. Windows may suppress it (Do not disturb).</summary>
    public void ShowNotification(string title, string text)
    {
        if (!_added)
        {
            return;
        }

        NOTIFYICONDATAW data = CreateData(NIF_INFO);
        data.szInfoTitle = title;
        data.szInfo = text;
        data.dwInfoFlags = NIIF_INFO;
        Shell_NotifyIcon(NIM_MODIFY, ref data);
    }

    /// <summary>Removes the icon first, so no stale icon is left in the notification area.</summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        if (_added)
        {
            NOTIFYICONDATAW data = CreateData(0);
            Shell_NotifyIcon(NIM_DELETE, ref data);
            _added = false;
        }

        _window.RemoveHook(WndProc);
        _window.Dispose();
        DestroyIcons();
    }

    private void Add()
    {
        NOTIFYICONDATAW data = CreateData(NIF_MESSAGE | NIF_ICON | NIF_TIP | NIF_SHOWTIP);

        // Fails while Explorer is not running yet; TaskbarCreated retries later.
        _added = Shell_NotifyIcon(NIM_ADD, ref data);
        if (_added)
        {
            data.uTimeoutOrVersion = NOTIFYICON_VERSION_4;
            Shell_NotifyIcon(NIM_SETVERSION, ref data);
        }
    }

    private NOTIFYICONDATAW CreateData(uint flags) => new()
    {
        cbSize = (uint)Marshal.SizeOf<NOTIFYICONDATAW>(),
        hWnd = _window.Handle,
        uID = IconId,
        uFlags = flags,
        uCallbackMessage = CallbackMessage,
        hIcon = CurrentIcon(),
        szTip = _paused ? $"{AppName} — на паузі" : $"{AppName} — працює",
        szInfo = string.Empty,
        szInfoTitle = string.Empty
    };

    /// <summary>The icon for the current state, falling back to the stock application icon.</summary>
    private nint CurrentIcon()
    {
        nint icon = _paused && _pausedIcon != 0 ? _pausedIcon : _icon;
        return icon != 0 ? icon : LoadIcon(0, IDI_APPLICATION);
    }

    private nint WndProc(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
    {
        if (msg == (int)CallbackMessage)
        {
            // NOTIFYICON_VERSION_4: LOWORD(lParam) is the event, wParam holds the anchor point.
            switch ((int)(lParam & 0xFFFF))
            {
                case WM_CONTEXTMENU:
                    ShowMenu((short)(wParam & 0xFFFF), (short)((wParam >> 16) & 0xFFFF));
                    break;
                case WM_LBUTTONDBLCLK:
                    CommandInvoked?.Invoke(TrayCommand.ShowWindow);
                    break;
            }

            handled = true;
        }
        else if (_taskbarCreatedMessage != 0 && msg == (int)_taskbarCreatedMessage)
        {
            // Explorer restarted (or started after us): the icon must be added again.
            // DPI may have changed too, so reload the icons at the current size.
            LoadIcons();
            Add();
            handled = true;
        }

        return 0;
    }

    private void ShowMenu(int x, int y)
    {
        TrayMenuState state = MenuStateProvider?.Invoke() ?? default;
        uint autostartFlags = state.AutostartBusy ? MF_GRAYED : 0;

        nint menu = CreatePopupMenu();
        if (menu == 0)
        {
            return;
        }

        try
        {
            Append(menu, TrayCommand.TogglePause, _paused ? "Відновити" : "Призупинити");
            Append(menu, TrayCommand.OpenSettings, "Відкрити налаштування");
            AppendMenu(menu, MF_SEPARATOR, 0, null);
            Append(menu, TrayCommand.ToggleAutostart, "Запускати з Windows",
                autostartFlags | (state.Autostart ? MF_CHECKED : 0));
            Append(menu, TrayCommand.ToggleElevatedAutostart, "Запускати з Windows з правами адміністратора",
                autostartFlags | (state.ElevatedAutostart ? MF_CHECKED : 0));
            AppendMenu(menu, MF_SEPARATOR, 0, null);
            Append(menu, TrayCommand.ShowWindow, "Показати вікно");
            Append(menu, TrayCommand.Exit, "Вийти");

            // Without the foreground window the menu would not close on an outside click or Esc.
            SetForegroundWindow(_window.Handle);
            int command = TrackPopupMenuEx(menu, TPM_RETURNCMD | TPM_RIGHTBUTTON, x, y, _window.Handle, 0);
            PostMessage(_window.Handle, WM_NULL, 0, 0);

            if (Enum.IsDefined((TrayCommand)command))
            {
                CommandInvoked?.Invoke((TrayCommand)command);
            }
        }
        finally
        {
            DestroyMenu(menu);
        }
    }

    private static void Append(nint menu, TrayCommand command, string text, uint flags = 0) =>
        AppendMenu(menu, MF_STRING | flags, (nuint)command, text);

    private void LoadIcons()
    {
        DestroyIcons();

        uint dpi = GetDpiForWindow(_window.Handle);
        if (dpi == 0)
        {
            dpi = 96;
        }

        int cx = GetSystemMetricsForDpi(SM_CXSMICON, dpi);
        int cy = GetSystemMetricsForDpi(SM_CYSMICON, dpi);

        _icon = LoadImage(0, _iconPath, IMAGE_ICON, cx, cy, LR_LOADFROMFILE);
        _pausedIcon = LoadImage(0, _pausedIconPath, IMAGE_ICON, cx, cy, LR_LOADFROMFILE);
    }

    private void DestroyIcons()
    {
        // Only icons loaded from file are ours to destroy; the stock fallback is shared.
        if (_icon != 0)
        {
            DestroyIcon(_icon);
        }

        if (_pausedIcon != 0)
        {
            DestroyIcon(_pausedIcon);
        }

        _icon = 0;
        _pausedIcon = 0;
    }
}
