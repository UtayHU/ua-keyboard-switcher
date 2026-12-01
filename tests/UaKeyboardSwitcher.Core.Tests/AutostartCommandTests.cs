namespace UaKeyboardSwitcher.Core.Tests;

public class AutostartCommandTests
{
    private const string ExePath = @"C:\Program Files\UA Switcher\UaKeyboardSwitcher.App.exe";

    [Fact]
    public void Build_QuotesPathAndAddsAutostartArgument()
    {
        Assert.Equal(
            "\"C:\\Program Files\\UA Switcher\\UaKeyboardSwitcher.App.exe\" --autostart",
            AutostartCommand.Build(ExePath));
    }

    [Fact]
    public void PointsTo_BuiltCommand_ReturnsTrue()
    {
        Assert.True(AutostartCommand.PointsTo(AutostartCommand.Build(ExePath), ExePath));
    }

    [Theory]
    [InlineData("\"C:\\Program Files\\UA Switcher\\UaKeyboardSwitcher.App.exe\"")]
    [InlineData("\"c:\\program files\\ua switcher\\uakeyboardswitcher.app.exe\" --autostart")]
    [InlineData("  \"C:\\Program Files\\UA Switcher\\UaKeyboardSwitcher.App.exe\" --autostart --extra  ")]
    [InlineData("\"C:\\Program Files\\UA Switcher\\..\\UA Switcher\\UaKeyboardSwitcher.App.exe\" --autostart")]
    public void PointsTo_SameExecutable_ReturnsTrue(string commandLine)
    {
        Assert.True(AutostartCommand.PointsTo(commandLine, ExePath));
    }

    [Theory]
    [InlineData(@"C:\Tools\switcher.exe", @"C:\Tools\switcher.exe")]
    [InlineData(@"C:\Tools\switcher.exe --autostart", @"C:\Tools\switcher.exe")]
    [InlineData(@"C:\TOOLS\Switcher.EXE --autostart extra", @"C:\Tools\switcher.exe")]
    public void PointsTo_UnquotedPathWithoutSpaces_ReturnsTrue(string commandLine, string exePath)
    {
        Assert.True(AutostartCommand.PointsTo(commandLine, exePath));
    }

    [Theory]
    [InlineData("\"C:\\Other\\UaKeyboardSwitcher.App.exe\" --autostart")]
    [InlineData("\"C:\\Program Files\\UA Switcher\\Other.exe\" --autostart")]
    [InlineData("C:\\Program Files\\UA Switcher\\UaKeyboardSwitcher.App.exe --autostart")]
    [InlineData("\"\"")]
    [InlineData("--autostart")]
    public void PointsTo_OtherExecutable_ReturnsFalse(string commandLine)
    {
        Assert.False(AutostartCommand.PointsTo(commandLine, ExePath));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void PointsTo_EmptyCommandLine_ReturnsFalse(string? commandLine)
    {
        Assert.False(AutostartCommand.PointsTo(commandLine, ExePath));
    }
}

public class StartupApprovalTests
{
    [Theory]
    [InlineData(new byte[] { 0x02, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00 })]
    [InlineData(new byte[] { 0x06, 0x00, 0x00, 0x00 })]
    [InlineData(new byte[0])]
    public void IsDisabled_EnabledValue_ReturnsFalse(byte[] value)
    {
        Assert.False(StartupApproval.IsDisabled(value));
    }

    [Fact]
    public void IsDisabled_MissingValue_ReturnsFalse()
    {
        Assert.False(StartupApproval.IsDisabled(null));
    }

    [Theory]
    [InlineData(new byte[] { 0x03, 0x00, 0x00, 0x00, 0x10, 0x2A, 0x7B, 0x3C, 0x00, 0x00, 0x00, 0x00 })]
    [InlineData(new byte[] { 0x01 })]
    public void IsDisabled_DisabledValue_ReturnsTrue(byte[] value)
    {
        Assert.True(StartupApproval.IsDisabled(value));
    }
}
