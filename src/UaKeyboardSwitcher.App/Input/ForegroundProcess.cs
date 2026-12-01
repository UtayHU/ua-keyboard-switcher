using System.IO;
using System.Runtime.InteropServices;
using static UaKeyboardSwitcher.App.Interop.NativeMethods;

namespace UaKeyboardSwitcher.App.Input;

/// <summary>
/// Finds the executable file name of the process that owns a window.
/// </summary>
internal static class ForegroundProcess
{
    private const int ShortPath = 260;
    private const int MaxPath = 32768;

    /// <summary>
    /// The owning process's file name without a path (e.g. <c>notepad.exe</c>),
    /// or <see langword="null"/> when it cannot be determined.
    /// </summary>
    public static string? GetFileName(nint window)
    {
        if (window == 0)
        {
            return null;
        }

        GetWindowThreadProcessId(window, out uint processId);
        if (processId == 0)
        {
            return null;
        }

        nint process = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, processId);
        if (process == 0)
        {
            return null;
        }

        try
        {
            // Most paths fit in MAX_PATH; retry once with the long-path maximum.
            foreach (int capacity in (ReadOnlySpan<int>)[ShortPath, MaxPath])
            {
                var buffer = new char[capacity];
                uint size = (uint)buffer.Length;
                if (QueryFullProcessImageName(process, 0, buffer, ref size))
                {
                    return Path.GetFileName(new string(buffer, 0, (int)size));
                }

                if (Marshal.GetLastWin32Error() != ERROR_INSUFFICIENT_BUFFER)
                {
                    return null;
                }
            }

            return null;
        }
        finally
        {
            CloseHandle(process);
        }
    }
}
