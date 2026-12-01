using System.ComponentModel;
using System.Runtime.InteropServices;
using static UaKeyboardSwitcher.App.Interop.NativeMethods;

namespace UaKeyboardSwitcher.App.Input;

/// <summary>
/// Raw Win32 clipboard access for selection conversion: snapshot and restore, temporary
/// text kept out of clipboard history, and the change counter.
/// </summary>
/// <remarks>
/// <paramref name="owner"/> must be a window whose thread pumps messages (the WPF UI thread's
/// message-only window), because the clipboard owner receives synchronous WM_DESTROYCLIPBOARD.
/// The methods themselves may be called from any thread. Never logs clipboard contents.
/// </remarks>
internal sealed class ClipboardService(nint owner)
{
    private const int OpenAttempts = 10;
    private static readonly TimeSpan OpenRetryDelay = TimeSpan.FromMilliseconds(20);

    // Formats that tell clipboard history (Win+V), cloud sync and clipboard monitors to skip content.
    // https://learn.microsoft.com/windows/win32/dataxchg/clipboard-formats#cloud-clipboard-and-clipboard-history-formats
    private static readonly uint ExcludeFromMonitorFormat =
        RegisterClipboardFormat("ExcludeClipboardContentFromMonitorProcessing");
    private static readonly uint CanIncludeInHistoryFormat =
        RegisterClipboardFormat("CanIncludeInClipboardHistory");
    private static readonly uint CanUploadToCloudFormat =
        RegisterClipboardFormat("CanUploadToCloudClipboard");

    private static readonly byte[] DwordZero = new byte[sizeof(uint)];

    public uint SequenceNumber => GetClipboardSequenceNumber();

    /// <summary>Copies every format whose data is an HGLOBAL (GDI-handle formats are skipped).</summary>
    public ClipboardSnapshot Capture()
    {
        var formats = new List<ClipboardFormatData>();

        using (Open())
        {
            uint format = 0;
            while ((format = EnumClipboardFormats(format)) != 0)
            {
                if (!IsGlobalMemoryFormat(format))
                {
                    continue;
                }

                byte[]? data = ReadGlobal(GetClipboardData(format));
                if (data is not null)
                {
                    formats.Add(new ClipboardFormatData(format, data));
                }
            }
        }

        return new ClipboardSnapshot(formats);
    }

    /// <summary>
    /// Replaces the clipboard with <paramref name="snapshot"/>, marked so clipboard history
    /// does not record the restored content a second time.
    /// </summary>
    public void Restore(ClipboardSnapshot snapshot)
    {
        using (Open())
        {
            Empty();

            if (snapshot.IsEmpty)
            {
                return;
            }

            foreach (ClipboardFormatData item in snapshot.Formats)
            {
                if (item.Format != CanIncludeInHistoryFormat)
                {
                    SetGlobal(item.Format, item.Data);
                }
            }

            SetGlobal(CanIncludeInHistoryFormat, DwordZero);
        }
    }

    /// <summary>Returns the clipboard's Unicode text, or <c>null</c> when it has none.</summary>
    public string? ReadText()
    {
        using (Open())
        {
            byte[]? data = ReadGlobal(GetClipboardData(CF_UNICODETEXT));
            if (data is null)
            {
                return null;
            }

            string text = System.Text.Encoding.Unicode.GetString(data, 0, data.Length & ~1);
            int terminator = text.IndexOf('\0');
            return terminator >= 0 ? text[..terminator] : text;
        }
    }

    /// <summary>
    /// Puts <paramref name="text"/> on the clipboard, excluded from clipboard history,
    /// cloud clipboard and clipboard monitors.
    /// </summary>
    public void WriteTemporaryText(string text)
    {
        byte[] data = new byte[(text.Length + 1) * sizeof(char)];
        System.Text.Encoding.Unicode.GetBytes(text, 0, text.Length, data, 0);

        using (Open())
        {
            Empty();
            SetGlobal(CF_UNICODETEXT, data);
            SetGlobal(ExcludeFromMonitorFormat, DwordZero);
            SetGlobal(CanIncludeInHistoryFormat, DwordZero);
            SetGlobal(CanUploadToCloudFormat, DwordZero);
        }
    }

    // Standard formats backed by GDI handles, owner-display formats, private formats
    // (the handle type is defined by the owner) and GDI object formats are not HGLOBAL.
    private static bool IsGlobalMemoryFormat(uint format) =>
        format is not (CF_BITMAP or CF_METAFILEPICT or CF_PALETTE or CF_ENHMETAFILE
            or CF_OWNERDISPLAY or CF_DSPTEXT or CF_DSPBITMAP or CF_DSPMETAFILEPICT or CF_DSPENHMETAFILE)
        && format is not (>= CF_PRIVATEFIRST and <= CF_GDIOBJLAST);

    private static byte[]? ReadGlobal(nint handle)
    {
        if (handle == 0)
        {
            return null;
        }

        nuint size = GlobalSize(handle);
        if (size == 0 || size > int.MaxValue)
        {
            return null;
        }

        nint pointer = GlobalLock(handle);
        if (pointer == 0)
        {
            return null;
        }

        try
        {
            var data = new byte[(int)size];
            Marshal.Copy(pointer, data, 0, data.Length);
            return data;
        }
        finally
        {
            GlobalUnlock(handle);
        }
    }

    private static void SetGlobal(uint format, byte[] data)
    {
        nint handle = GlobalAlloc(GMEM_MOVEABLE, (nuint)Math.Max(data.Length, 1));
        if (handle == 0)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }

        try
        {
            nint pointer = GlobalLock(handle);
            if (pointer == 0)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error());
            }

            Marshal.Copy(data, 0, pointer, data.Length);
            GlobalUnlock(handle);

            if (SetClipboardData(format, handle) == 0)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error());
            }
        }
        catch
        {
            // On success the system owns the memory; on failure it is still ours.
            GlobalFree(handle);
            throw;
        }
    }

    private static void Empty()
    {
        if (!EmptyClipboard())
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }
    }

    private ClipboardScope Open()
    {
        for (int attempt = 1; ; attempt++)
        {
            if (OpenClipboard(owner))
            {
                return new ClipboardScope();
            }

            // Another program may hold the clipboard open for a moment.
            if (attempt == OpenAttempts)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "The clipboard is busy.");
            }

            Thread.Sleep(OpenRetryDelay);
        }
    }

    private readonly struct ClipboardScope : IDisposable
    {
        public void Dispose() => CloseClipboard();
    }
}
