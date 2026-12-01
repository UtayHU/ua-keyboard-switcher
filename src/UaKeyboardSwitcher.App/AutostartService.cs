using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Security;
using System.Security.Principal;
using System.Text;
using Microsoft.Win32;
using UaKeyboardSwitcher.Core;
using static UaKeyboardSwitcher.App.Interop.NativeMethods;

namespace UaKeyboardSwitcher.App;

/// <summary>Outcome of an autostart change requested from the tray menu.</summary>
internal enum AutostartChange
{
    Done,

    /// <summary>The user declined UAC; nothing changed and nothing should be reported.</summary>
    Cancelled,

    Failed
}

/// <summary>
/// Two mutually exclusive autostart variants for the current executable: a <c>Run</c> registry
/// value (no elevation) and a Task Scheduler logon task with highest privileges (changed via
/// <c>schtasks.exe</c> under UAC). State is always read from Windows, never remembered.
/// </summary>
internal sealed class AutostartService
{
    private const string EntryName = "UaKeyboardSwitcher";
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ApprovedKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";

    private readonly string? _exePath = Environment.ProcessPath;

    /// <summary>True while a change runs; further toggles are ignored. UI thread only.</summary>
    public bool IsBusy { get; private set; }

    /// <summary>Reads both variants for the tray menu check marks. Errors read as "off".</summary>
    public TrayMenuState GetMenuState() =>
        IsBusy || _exePath is null
            ? new TrayMenuState(false, false, AutostartBusy: true)
            : new TrayMenuState(IsRegularEnabled(_exePath), IsElevatedEnabled(_exePath), AutostartBusy: false);

    /// <summary>
    /// Turns the chosen variant off if it is on, otherwise turns it on (and the other one off).
    /// Call on the UI thread; the work, including waiting for UAC, runs on the thread pool.
    /// </summary>
    public async Task<AutostartChange> ToggleAsync(bool elevated)
    {
        if (IsBusy || _exePath is null)
        {
            return AutostartChange.Cancelled;
        }

        IsBusy = true;
        try
        {
            string exePath = _exePath;
            return await Task.Run(() => elevated ? ToggleElevated(exePath) : ToggleRegular(exePath));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or SecurityException)
        {
            Debug.WriteLine($"Autostart change error: {exception.GetType().Name}");
            return AutostartChange.Failed;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private static AutostartChange ToggleRegular(string exePath)
    {
        if (IsRegularEnabled(exePath))
        {
            DisableRegular();
            return AutostartChange.Done;
        }

        // Mutually exclusive: remove our task first; if UAC is declined, change nothing.
        if (ReadTaskXml() is not null)
        {
            AutostartChange deleted = RunSchtasksElevated($"/Delete /TN {EntryName} /F");
            if (deleted != AutostartChange.Done)
            {
                return deleted;
            }
        }

        using RegistryKey run = Registry.CurrentUser.CreateSubKey(RunKeyPath);
        run.SetValue(EntryName, AutostartCommand.Build(exePath), RegistryValueKind.String);

        // A previous "Disabled" from Task Manager must not override the user's new choice.
        using RegistryKey? approved = Registry.CurrentUser.OpenSubKey(ApprovedKeyPath, writable: true);
        approved?.DeleteValue(EntryName, throwOnMissingValue: false);

        return AutostartChange.Done;
    }

    private static AutostartChange ToggleElevated(string exePath)
    {
        if (IsElevatedEnabled(exePath))
        {
            return RunSchtasksElevated($"/Delete /TN {EntryName} /F");
        }

        AutostartChange created = CreateTask(exePath);
        if (created == AutostartChange.Done)
        {
            // Only after UAC succeeded, so a declined prompt leaves the regular variant on.
            DisableRegular();
        }

        return created;
    }

    private static bool IsRegularEnabled(string exePath)
    {
        try
        {
            using RegistryKey? run = Registry.CurrentUser.OpenSubKey(RunKeyPath);
            if (!AutostartCommand.PointsTo(run?.GetValue(EntryName) as string, exePath))
            {
                return false;
            }

            using RegistryKey? approved = Registry.CurrentUser.OpenSubKey(ApprovedKeyPath);
            return !StartupApproval.IsDisabled(approved?.GetValue(EntryName) as byte[]);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or SecurityException)
        {
            Debug.WriteLine($"Autostart read error: {exception.GetType().Name}");
            return false;
        }
    }

    private static bool IsElevatedEnabled(string exePath) =>
        ScheduledTaskDefinition.Describes(ReadTaskXml(), exePath);

    private static void DisableRegular()
    {
        using RegistryKey? run = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true);
        run?.DeleteValue(EntryName, throwOnMissingValue: false);

        using RegistryKey? approved = Registry.CurrentUser.OpenSubKey(ApprovedKeyPath, writable: true);
        approved?.DeleteValue(EntryName, throwOnMissingValue: false);
    }

    /// <summary>
    /// Reads our task's XML through the Task Scheduler COM API, which needs no elevation.
    /// Not <c>schtasks /Query /XML</c>: its redirected output is in the OEM code page, which
    /// cannot represent every path (e.g. Ukrainian "і" in CP866). Missing task or error: null.
    /// </summary>
    private static string? ReadTaskXml()
    {
        Type? serviceType = Type.GetTypeFromProgID("Schedule.Service");
        if (serviceType is null)
        {
            return null;
        }

        try
        {
            dynamic? service = Activator.CreateInstance(serviceType);
            if (service is null)
            {
                return null;
            }

            service.Connect();
            return (string)service.GetFolder(@"\").GetTask(EntryName).Xml;
        }
        catch (Exception exception)
        {
            // Most often "task not found". Only the exception type is recorded.
            Debug.WriteLine($"Task read error: {exception.GetType().Name}");
            return null;
        }
    }

    private static AutostartChange CreateTask(string exePath)
    {
        string xml = ScheduledTaskDefinition.Build(exePath, WindowsIdentity.GetCurrent().Name);
        string xmlPath = Path.Combine(Path.GetTempPath(), $"UaKeyboardSwitcher-{Guid.NewGuid():N}.xml");

        // schtasks expects UTF-16 with a BOM, matching the declaration in the XML.
        File.WriteAllText(xmlPath, xml, Encoding.Unicode);
        try
        {
            return RunSchtasksElevated($"/Create /TN {EntryName} /XML \"{xmlPath}\" /F");
        }
        finally
        {
            File.Delete(xmlPath);
        }
    }

    /// <summary>Runs <c>schtasks.exe</c> through UAC and waits for it. Blocks; call off the UI thread.</summary>
    private static AutostartChange RunSchtasksElevated(string arguments)
    {
        var startInfo = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "schtasks.exe"), arguments)
        {
            UseShellExecute = true,
            Verb = "runas",
            WindowStyle = ProcessWindowStyle.Hidden
        };

        try
        {
            using Process? process = Process.Start(startInfo);
            if (process is null)
            {
                return AutostartChange.Failed;
            }

            process.WaitForExit();
            return process.ExitCode == 0 ? AutostartChange.Done : AutostartChange.Failed;
        }
        catch (Win32Exception exception) when (exception.NativeErrorCode == ERROR_CANCELLED)
        {
            return AutostartChange.Cancelled;
        }
        catch (Win32Exception exception)
        {
            Debug.WriteLine($"schtasks start error: {exception.GetType().Name} {exception.NativeErrorCode}");
            return AutostartChange.Failed;
        }
    }
}
