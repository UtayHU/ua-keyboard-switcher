using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text;
using UaKeyboardSwitcher.Core;

namespace UaKeyboardSwitcher.App;

/// <summary>Settings loaded at startup, plus whether the user should be warned about the file.</summary>
internal sealed record LoadedSettings(SwitcherSettings Settings, bool IsFileInvalid, string FilePath);

/// <summary>
/// Reads <c>%AppData%\UaKeyboardSwitcher\settings.json</c>, creating it with defaults
/// on first run. An existing file is never rewritten.
/// </summary>
internal static class SettingsStore
{
    public static string DefaultFilePath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "UaKeyboardSwitcher",
        "settings.json");

    public static LoadedSettings Load() => Load(DefaultFilePath);

    public static LoadedSettings Load(string filePath)
    {
        if (!File.Exists(filePath))
        {
            CreateDefault(filePath);
            return new LoadedSettings(SwitcherSettings.Default, IsFileInvalid: false, filePath);
        }

        try
        {
            string json = File.ReadAllText(filePath, Encoding.UTF8);
            return new LoadedSettings(SwitcherSettings.Parse(json), IsFileInvalid: false, filePath);
        }
        catch (Exception exception) when (exception is FormatException or IOException or UnauthorizedAccessException)
        {
            Debug.WriteLine($"Settings load error: {exception.GetType().Name}");
            return new LoadedSettings(SwitcherSettings.Default, IsFileInvalid: true, filePath);
        }
    }

    /// <summary>Creates the file with defaults when it is missing; an existing file is left as is.</summary>
    public static void EnsureExists(string filePath)
    {
        if (!File.Exists(filePath))
        {
            CreateDefault(filePath);
        }
    }

    /// <summary>
    /// Opens the settings file (created first if missing) with the program associated with
    /// <c>.json</c>, or in Notepad when there is none. Returns false if neither could start.
    /// </summary>
    public static bool OpenInEditor(string filePath)
    {
        EnsureExists(filePath);

        try
        {
            Process.Start(new ProcessStartInfo(filePath) { UseShellExecute = true })?.Dispose();
            return true;
        }
        catch (Win32Exception exception)
        {
            // Typically ERROR_NO_ASSOCIATION: nothing is registered for .json files.
            Debug.WriteLine($"Settings open error: {exception.GetType().Name} {exception.NativeErrorCode}");
        }

        try
        {
            Process.Start(new ProcessStartInfo("notepad.exe") { ArgumentList = { filePath } })?.Dispose();
            return true;
        }
        catch (Win32Exception exception)
        {
            Debug.WriteLine($"Notepad start error: {exception.GetType().Name} {exception.NativeErrorCode}");
            return false;
        }
    }

    private static void CreateDefault(string filePath)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);

            // CreateNew: never overwrite a file that appeared in the meantime.
            using var stream = new FileStream(filePath, FileMode.CreateNew, FileAccess.Write);
            using var writer = new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            writer.Write(SwitcherSettings.Default.Serialize());
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Defaults still apply; the file will be created on a later start.
            Debug.WriteLine($"Settings create error: {exception.GetType().Name}");
        }
    }
}
