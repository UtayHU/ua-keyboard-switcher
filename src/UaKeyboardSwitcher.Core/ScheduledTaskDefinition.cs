using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace UaKeyboardSwitcher.Core;

/// <summary>
/// Task Scheduler XML for the "run with highest privileges at logon" autostart,
/// and the check whether a registered task still launches a given executable.
/// </summary>
public static class ScheduledTaskDefinition
{
    private static readonly XNamespace Ns = "http://schemas.microsoft.com/windows/2004/02/mit/task";

    /// <summary>
    /// Builds the task XML: logon trigger for <paramref name="userId"/>, interactive token with
    /// <c>HighestAvailable</c> run level, no time limit, works on battery, normal priority (4).
    /// The default task priority (7, below normal) would slow down the keyboard hook thread.
    /// </summary>
    public static string Build(string exePath, string userId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(exePath);
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);

        var document = new XDocument(
            new XDeclaration("1.0", "UTF-16", null),
            new XElement(Ns + "Task",
                new XAttribute("version", "1.2"),
                new XElement(Ns + "RegistrationInfo",
                    new XElement(Ns + "Description", "UA Keyboard Switcher: EN ⇄ UK layout switcher.")),
                new XElement(Ns + "Triggers",
                    new XElement(Ns + "LogonTrigger",
                        new XElement(Ns + "Enabled", "true"),
                        new XElement(Ns + "UserId", userId))),
                new XElement(Ns + "Principals",
                    new XElement(Ns + "Principal",
                        new XAttribute("id", "Author"),
                        new XElement(Ns + "UserId", userId),
                        new XElement(Ns + "LogonType", "InteractiveToken"),
                        new XElement(Ns + "RunLevel", "HighestAvailable"))),
                new XElement(Ns + "Settings",
                    new XElement(Ns + "MultipleInstancesPolicy", "IgnoreNew"),
                    new XElement(Ns + "DisallowStartIfOnBatteries", "false"),
                    new XElement(Ns + "StopIfGoingOnBatteries", "false"),
                    new XElement(Ns + "AllowHardTerminate", "true"),
                    new XElement(Ns + "AllowStartOnDemand", "true"),
                    new XElement(Ns + "Enabled", "true"),
                    new XElement(Ns + "Hidden", "false"),
                    new XElement(Ns + "ExecutionTimeLimit", "PT0S"),
                    new XElement(Ns + "Priority", "4")),
                new XElement(Ns + "Actions",
                    new XAttribute("Context", "Author"),
                    new XElement(Ns + "Exec",
                        new XElement(Ns + "Command", exePath),
                        new XElement(Ns + "Arguments", AutostartCommand.Argument)))));

        // StringWriter is UTF-16, matching the declaration schtasks expects.
        var builder = new StringBuilder();
        using (var writer = new StringWriter(builder))
        {
            document.Save(writer);
        }

        return builder.ToString();
    }

    /// <summary>
    /// True when <paramref name="taskXml"/> is an enabled task whose first action runs
    /// <paramref name="exePath"/> with the autostart argument. Malformed XML returns false.
    /// </summary>
    public static bool Describes(string? taskXml, string exePath)
    {
        if (string.IsNullOrWhiteSpace(taskXml))
        {
            return false;
        }

        XDocument document;
        try
        {
            document = XDocument.Parse(taskXml);
        }
        catch (XmlException)
        {
            return false;
        }

        XElement? task = document.Root;
        if (task is null || task.Name != Ns + "Task")
        {
            return false;
        }

        // Enabled defaults to true when absent.
        string? enabled = task.Element(Ns + "Settings")?.Element(Ns + "Enabled")?.Value;
        if (enabled is not null && !string.Equals(enabled.Trim(), "true", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        XElement? exec = task.Element(Ns + "Actions")?.Element(Ns + "Exec");
        string? command = exec?.Element(Ns + "Command")?.Value.Trim().Trim('"');
        string arguments = exec?.Element(Ns + "Arguments")?.Value ?? string.Empty;

        return !string.IsNullOrEmpty(command)
            && AutostartCommand.PathsEqual(command, exePath)
            && arguments.Split(' ', StringSplitOptions.RemoveEmptyEntries).Contains(AutostartCommand.Argument);
    }
}
