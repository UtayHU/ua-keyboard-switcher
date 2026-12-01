namespace UaKeyboardSwitcher.Core;

/// <summary>
/// Programs in which the switcher stays out of the way, matched by executable file name.
/// </summary>
public sealed class AppExclusionList
{
    private const string ExecutableExtension = ".exe";

    private readonly HashSet<string> _fileNames = new(StringComparer.OrdinalIgnoreCase);

    public AppExclusionList(IEnumerable<string> entries)
    {
        foreach (string entry in entries)
        {
            if (Normalize(entry) is { } fileName)
            {
                _fileNames.Add(fileName);
            }
        }
    }

    public int Count => _fileNames.Count;

    /// <summary>
    /// True when <paramref name="processFileName"/> (file name without a path, e.g. <c>KeePass.exe</c>)
    /// is in the list. An unknown process (<see langword="null"/> or empty) is never excluded.
    /// </summary>
    public bool IsExcluded(string? processFileName) =>
        !string.IsNullOrWhiteSpace(processFileName) && _fileNames.Contains(processFileName.Trim());

    /// <summary>
    /// Trims the entry and appends <c>.exe</c> when it has no extension.
    /// Empty entries and entries with a path match nothing and are dropped.
    /// </summary>
    private static string? Normalize(string? entry)
    {
        string trimmed = entry?.Trim() ?? string.Empty;
        if (trimmed.Length == 0 || trimmed.Contains('\\') || trimmed.Contains('/'))
        {
            return null;
        }

        return Path.HasExtension(trimmed) ? trimmed : trimmed + ExecutableExtension;
    }
}
