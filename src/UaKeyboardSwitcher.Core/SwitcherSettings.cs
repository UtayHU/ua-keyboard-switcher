using System.Text.Json;
using System.Text.Json.Serialization;

namespace UaKeyboardSwitcher.Core;

/// <summary>
/// User settings stored as JSON. Holds only configuration, never typed text.
/// </summary>
public sealed record SwitcherSettings
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Skip
    };

    /// <summary>Password managers are excluded until the user edits the list.</summary>
    public static SwitcherSettings Default { get; } = new()
    {
        ExcludedApps = ["KeePass.exe", "KeePassXC.exe", "1Password.exe", "Bitwarden.exe"]
    };

    /// <summary>Executable file names (e.g. <c>game.exe</c>) where the switcher is inactive.</summary>
    public IReadOnlyList<string> ExcludedApps { get; init; } = [];

    /// <summary>
    /// Parses the settings file content. A missing <c>excludedApps</c> means an empty list;
    /// unknown properties are ignored.
    /// </summary>
    /// <exception cref="FormatException">The content is not valid settings JSON.</exception>
    public static SwitcherSettings Parse(string json)
    {
        try
        {
            SettingsDocument? document = JsonSerializer.Deserialize<SettingsDocument>(json, SerializerOptions);
            if (document is null)
            {
                throw new FormatException("Settings must be a JSON object.");
            }

            if (document.ExcludedApps is { } apps && apps.Any(app => app is null))
            {
                throw new FormatException("excludedApps must contain only strings.");
            }

            return new SwitcherSettings { ExcludedApps = document.ExcludedApps?.Cast<string>().ToArray() ?? [] };
        }
        catch (JsonException exception)
        {
            // The message never contains settings values, only the JSON position.
            throw new FormatException("Settings JSON is invalid.", exception);
        }
    }

    public string Serialize() =>
        JsonSerializer.Serialize(new SettingsDocument { ExcludedApps = [.. ExcludedApps] }, SerializerOptions);

    public bool Equals(SwitcherSettings? other) =>
        other is not null && ExcludedApps.SequenceEqual(other.ExcludedApps);

    public override int GetHashCode() => ExcludedApps.Count;

    private sealed class SettingsDocument
    {
        public string?[]? ExcludedApps { get; set; }
    }
}
