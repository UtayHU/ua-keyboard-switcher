namespace UaKeyboardSwitcher.App.Input;

/// <summary>
/// A byte-for-byte copy of the clipboard's HGLOBAL formats, taken so the user's
/// clipboard can be put back after a conversion. Never log or display its contents.
/// </summary>
internal sealed class ClipboardSnapshot
{
    public ClipboardSnapshot(IReadOnlyList<ClipboardFormatData> formats)
    {
        Formats = formats;
    }

    public IReadOnlyList<ClipboardFormatData> Formats { get; }

    public bool IsEmpty => Formats.Count == 0;

    public override string ToString() => nameof(ClipboardSnapshot);
}

/// <summary>One clipboard format and the raw bytes of its global memory block.</summary>
internal sealed class ClipboardFormatData(uint format, byte[] data)
{
    public uint Format { get; } = format;

    public byte[] Data { get; } = data;

    public override string ToString() => nameof(ClipboardFormatData);
}
