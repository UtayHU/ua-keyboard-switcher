using System.Xml.Linq;

namespace UaKeyboardSwitcher.Core.Tests;

public class ScheduledTaskDefinitionTests
{
    private const string ExePath = @"C:\Program Files\UA Switcher\UaKeyboardSwitcher.App.exe";
    private const string UserId = @"PC\user";
    private static readonly XNamespace Ns = "http://schemas.microsoft.com/windows/2004/02/mit/task";

    private static XElement Root() => XDocument.Parse(ScheduledTaskDefinition.Build(ExePath, UserId)).Root!;

    [Fact]
    public void Build_ProducesTaskXml()
    {
        string xml = ScheduledTaskDefinition.Build(ExePath, UserId);

        XDocument document = XDocument.Parse(xml);

        Assert.Equal(Ns + "Task", document.Root!.Name);
        Assert.StartsWith("<?xml version=\"1.0\" encoding=\"utf-16\"", xml, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Build_RunsWithHighestPrivilegesInteractively()
    {
        XElement principal = Root().Element(Ns + "Principals")!.Element(Ns + "Principal")!;

        Assert.Equal("HighestAvailable", principal.Element(Ns + "RunLevel")!.Value);
        Assert.Equal("InteractiveToken", principal.Element(Ns + "LogonType")!.Value);
    }

    [Fact]
    public void Build_TriggersAtLogonOfUser()
    {
        XElement trigger = Root().Element(Ns + "Triggers")!.Element(Ns + "LogonTrigger")!;

        Assert.Equal(UserId, trigger.Element(Ns + "UserId")!.Value);
    }

    [Fact]
    public void Build_SettingsKeepSwitcherRunning()
    {
        XElement settings = Root().Element(Ns + "Settings")!;

        Assert.Equal("4", settings.Element(Ns + "Priority")!.Value);
        Assert.Equal("PT0S", settings.Element(Ns + "ExecutionTimeLimit")!.Value);
        Assert.Equal("false", settings.Element(Ns + "DisallowStartIfOnBatteries")!.Value);
        Assert.Equal("false", settings.Element(Ns + "StopIfGoingOnBatteries")!.Value);
        Assert.Equal("IgnoreNew", settings.Element(Ns + "MultipleInstancesPolicy")!.Value);
    }

    [Fact]
    public void Build_ActionRunsExecutableWithAutostartArgument()
    {
        XElement exec = Root().Element(Ns + "Actions")!.Element(Ns + "Exec")!;

        Assert.Equal(ExePath, exec.Element(Ns + "Command")!.Value);
        Assert.Equal("--autostart", exec.Element(Ns + "Arguments")!.Value);
    }

    [Fact]
    public void Build_EscapesSpecialCharacters()
    {
        const string path = @"C:\R&D <tools>\switcher.exe";

        XElement exec = XDocument.Parse(ScheduledTaskDefinition.Build(path, UserId)).Root!
            .Element(Ns + "Actions")!.Element(Ns + "Exec")!;

        Assert.Equal(path, exec.Element(Ns + "Command")!.Value);
    }

    [Fact]
    public void Describes_BuiltTaskForSameExecutable_ReturnsTrue()
    {
        Assert.True(ScheduledTaskDefinition.Describes(ScheduledTaskDefinition.Build(ExePath, UserId), ExePath));
    }

    [Fact]
    public void Describes_DifferentCase_ReturnsTrue()
    {
        string xml = ScheduledTaskDefinition.Build(ExePath.ToUpperInvariant(), UserId);

        Assert.True(ScheduledTaskDefinition.Describes(xml, ExePath));
    }

    [Fact]
    public void Describes_OtherExecutable_ReturnsFalse()
    {
        string xml = ScheduledTaskDefinition.Build(@"C:\Other\UaKeyboardSwitcher.App.exe", UserId);

        Assert.False(ScheduledTaskDefinition.Describes(xml, ExePath));
    }

    [Fact]
    public void Describes_DisabledTask_ReturnsFalse()
    {
        XElement root = Root();
        root.Element(Ns + "Settings")!.Element(Ns + "Enabled")!.Value = "false";

        Assert.False(ScheduledTaskDefinition.Describes(root.ToString(), ExePath));
    }

    [Fact]
    public void Describes_MissingAutostartArgument_ReturnsFalse()
    {
        string xml = ScheduledTaskDefinition.Build(ExePath, UserId)
            .Replace("<Arguments>--autostart</Arguments>", "<Arguments></Arguments>", StringComparison.Ordinal);

        Assert.False(ScheduledTaskDefinition.Describes(xml, ExePath));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not xml")]
    [InlineData("<Task>")]
    [InlineData("<Other xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\" />")]
    public void Describes_InvalidInput_ReturnsFalse(string? xml)
    {
        Assert.False(ScheduledTaskDefinition.Describes(xml, ExePath));
    }
}
