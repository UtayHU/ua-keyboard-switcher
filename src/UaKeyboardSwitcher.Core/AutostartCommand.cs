namespace UaKeyboardSwitcher.Core;

/// <summary>
/// Command line stored in the <c>Run</c> registry key for autostart, and the check
/// whether a stored command line launches a given executable.
/// </summary>
public static class AutostartCommand
{
    /// <summary>Argument that marks a launch by autostart (no tray notification).</summary>
    public const string Argument = "--autostart";

    /// <summary>Returns <c>"&lt;exePath&gt;" --autostart</c>.</summary>
    public static string Build(string exePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(exePath);
        return $"\"{exePath}\" {Argument}";
    }

    /// <summary>
    /// True when the first argument of <paramref name="commandLine"/> (quoted or not) is
    /// <paramref name="exePath"/>, compared case-insensitively after path normalization.
    /// Further arguments are ignored. Empty or <see langword="null"/> input never matches.
    /// </summary>
    public static bool PointsTo(string? commandLine, string exePath)
    {
        string? program = FirstArgument(commandLine);
        return program is not null && PathsEqual(program, exePath);
    }

    /// <summary>True when both paths name the same file, ignoring case and redundant segments.</summary>
    internal static bool PathsEqual(string left, string right) =>
        string.Equals(Normalize(left), Normalize(right), StringComparison.OrdinalIgnoreCase);

    private static string? FirstArgument(string? commandLine)
    {
        string trimmed = commandLine?.Trim() ?? string.Empty;
        if (trimmed.Length == 0)
        {
            return null;
        }

        if (trimmed[0] == '"')
        {
            int closing = trimmed.IndexOf('"', 1);
            string quoted = closing < 0 ? trimmed[1..] : trimmed[1..closing];
            return quoted.Length == 0 ? null : quoted;
        }

        int space = trimmed.IndexOf(' ');
        return space < 0 ? trimmed : trimmed[..space];
    }

    private static string Normalize(string path)
    {
        string trimmed = path.Trim();
        if (!Path.IsPathFullyQualified(trimmed))
        {
            return trimmed;
        }

        try
        {
            return Path.GetFullPath(trimmed);
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return trimmed;
        }
    }
}
