using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading.Channels;
using UaKeyboardSwitcher.Core;
using static UaKeyboardSwitcher.App.Interop.NativeMethods;

namespace UaKeyboardSwitcher.App.Input;

/// <summary>
/// Owns the low-level keyboard/mouse hooks and the foreground WinEvent hook on a dedicated
/// thread with its own message loop. Callbacks only filter and enqueue events so Windows
/// never removes the hooks for being slow.
/// </summary>
internal sealed class InputHookHost : IDisposable
{
    private readonly ChannelWriter<InputEvent> _events;
    private readonly HotkeyGate _hotkeyGate;

    // Delegates must stay referenced while the hooks are installed.
    private readonly LowLevelHookProc _keyboardProc;
    private readonly LowLevelHookProc _mouseProc;
    private readonly WinEventProc _foregroundProc;
    private readonly WinEventProc _focusProc;

    private Thread? _thread;
    private uint _threadId;

    public InputHookHost(ChannelWriter<InputEvent> events, HotkeyGate hotkeyGate)
    {
        _events = events;
        _hotkeyGate = hotkeyGate;
        _keyboardProc = OnKeyboard;
        _mouseProc = OnMouse;
        _foregroundProc = OnForegroundChanged;
        _focusProc = OnFocusChanged;
    }

    /// <summary>Installs the hooks; throws if Windows refuses them.</summary>
    public void Start()
    {
        if (_thread is not null)
        {
            throw new InvalidOperationException("Hooks are already running.");
        }

        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        _thread = new Thread(() => Run(started))
        {
            IsBackground = true,
            Name = "Input hooks"
        };
        _thread.Start();

        started.Task.GetAwaiter().GetResult();
    }

    /// <summary>Removes the hooks and stops the hook thread.</summary>
    public void Dispose()
    {
        if (_thread is null)
        {
            return;
        }

        PostThreadMessage(_threadId, WM_QUIT, 0, 0);
        _thread.Join();
        _thread = null;
    }

    private void Run(TaskCompletionSource started)
    {
        _threadId = GetCurrentThreadId();
        nint module = GetModuleHandle(null);

        nint keyboardHook = SetWindowsHookEx(WH_KEYBOARD_LL, _keyboardProc, module, 0);
        int keyboardError = Marshal.GetLastWin32Error();
        nint mouseHook = SetWindowsHookEx(WH_MOUSE_LL, _mouseProc, module, 0);
        int mouseError = Marshal.GetLastWin32Error();
        nint foregroundHook = SetWinEventHook(
            EVENT_SYSTEM_FOREGROUND, EVENT_SYSTEM_FOREGROUND, 0, _foregroundProc, 0, 0, WINEVENT_OUTOFCONTEXT);
        nint focusHook = SetWinEventHook(
            EVENT_OBJECT_FOCUS, EVENT_OBJECT_FOCUS, 0, _focusProc, 0, 0, WINEVENT_OUTOFCONTEXT);

        try
        {
            if (keyboardHook == 0 || mouseHook == 0 || foregroundHook == 0 || focusHook == 0)
            {
                int error = keyboardHook == 0 ? keyboardError : mouseError;
                started.SetException(new Win32Exception(error, "Failed to install input hooks."));
                return;
            }

            started.SetResult();

            while (GetMessage(out MSG message, 0, 0, 0) > 0)
            {
                TranslateMessage(in message);
                DispatchMessage(in message);
            }
        }
        finally
        {
            if (keyboardHook != 0)
            {
                UnhookWindowsHookEx(keyboardHook);
            }

            if (mouseHook != 0)
            {
                UnhookWindowsHookEx(mouseHook);
            }

            if (foregroundHook != 0)
            {
                UnhookWinEvent(foregroundHook);
            }

            if (focusHook != 0)
            {
                UnhookWinEvent(focusHook);
            }
        }
    }

    private nint OnKeyboard(int nCode, nint wParam, nint lParam)
    {
        try
        {
            if (nCode >= 0)
            {
                var data = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam);

                // Our own SendInput (and other programs' synthetic input) is not user typing.
                if ((data.flags & LLKHF_INJECTED) == 0)
                {
                    bool isKeyDown = wParam == WM_KEYDOWN || wParam == WM_SYSKEYDOWN;
                    bool capsLock = (GetKeyState((int)VirtualKeyCodes.Capital) & 1) != 0;

                    _events.TryWrite(new InputEvent.Key(
                        new KeyEvent(data.vkCode, (ushort)data.scanCode, isKeyDown, capsLock)));

                    // Swallow: the focused program never sees Pause, unless it is excluded.
                    if (data.vkCode == VirtualKeyCodes.Pause && !_hotkeyGate.PassThrough)
                    {
                        return 1;
                    }
                }
            }
        }
        catch (Exception exception)
        {
            // Never let an exception cross into native code; never log key data.
            Debug.WriteLine($"Keyboard hook error: {exception.GetType().Name}");
        }

        return CallNextHookEx(0, nCode, wParam, lParam);
    }

    private nint OnMouse(int nCode, nint wParam, nint lParam)
    {
        if (nCode >= 0 && wParam is WM_LBUTTONDOWN or WM_RBUTTONDOWN or WM_MBUTTONDOWN or WM_XBUTTONDOWN)
        {
            _events.TryWrite(InputEvent.MouseButtonDown.Instance);
        }

        return CallNextHookEx(0, nCode, wParam, lParam);
    }

    private void OnForegroundChanged(
        nint hWinEventHook, uint eventType, nint hwnd, int idObject, int idChild, uint idEventThread, uint dwmsEventTime)
    {
        _events.TryWrite(InputEvent.ForegroundChanged.Instance);
    }

    private void OnFocusChanged(
        nint hWinEventHook, uint eventType, nint hwnd, int idObject, int idChild, uint idEventThread, uint dwmsEventTime)
    {
        _events.TryWrite(InputEvent.FocusChanged.Instance);
    }
}
