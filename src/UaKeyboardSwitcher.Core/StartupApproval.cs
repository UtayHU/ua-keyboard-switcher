namespace UaKeyboardSwitcher.Core;

/// <summary>
/// Interprets values under <c>Explorer\StartupApproved\Run</c>, which Task Manager's
/// Startup apps page writes when the user enables or disables a <c>Run</c> entry.
/// </summary>
public static class StartupApproval
{
    /// <summary>
    /// True when the value marks the entry as disabled: the first byte is odd (e.g. <c>0x03</c>).
    /// A missing or empty value means the entry is enabled.
    /// </summary>
    public static bool IsDisabled(byte[]? value) => value is { Length: > 0 } && (value[0] & 1) != 0;
}
