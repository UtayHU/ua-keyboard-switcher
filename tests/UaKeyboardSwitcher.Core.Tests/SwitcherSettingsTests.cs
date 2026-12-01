namespace UaKeyboardSwitcher.Core.Tests;

public class SwitcherSettingsTests
{
    [Fact]
    public void Default_ExcludesPasswordManagers()
    {
        Assert.Equal(
            ["KeePass.exe", "KeePassXC.exe", "1Password.exe", "Bitwarden.exe"],
            SwitcherSettings.Default.ExcludedApps);
    }

    [Fact]
    public void Parse_SerializedDefault_RoundTrips()
    {
        string json = SwitcherSettings.Default.Serialize();

        Assert.Equal(SwitcherSettings.Default, SwitcherSettings.Parse(json));
        Assert.Contains("\"excludedApps\"", json);
    }

    [Fact]
    public void Parse_EmptyArray_GivesEmptyList()
    {
        SwitcherSettings settings = SwitcherSettings.Parse("""{ "excludedApps": [] }""");

        Assert.Empty(settings.ExcludedApps);
    }

    [Fact]
    public void Parse_MissingProperty_GivesEmptyList()
    {
        SwitcherSettings settings = SwitcherSettings.Parse("{}");

        Assert.Empty(settings.ExcludedApps);
    }

    [Fact]
    public void Parse_UnknownProperties_AreIgnored()
    {
        SwitcherSettings settings = SwitcherSettings.Parse(
            """{ "hotkey": "Pause", "excludedApps": ["game.exe"], "nested": { "a": 1 } }""");

        Assert.Equal(["game.exe"], settings.ExcludedApps);
    }

    [Fact]
    public void Parse_CommentsAndTrailingCommas_AreAccepted()
    {
        SwitcherSettings settings = SwitcherSettings.Parse(
            """
            {
              // games where Pause matters
              "excludedApps": ["game.exe",],
            }
            """);

        Assert.Equal(["game.exe"], settings.ExcludedApps);
    }

    [Theory]
    [InlineData("""{ "excludedApps": ["a.exe" "b.exe"] }""")]
    [InlineData("""{ "excludedApps": "game.exe" }""")]
    [InlineData("""{ "excludedApps": [1, 2] }""")]
    [InlineData("""{ "excludedApps": [null] }""")]
    [InlineData("""[ "game.exe" ]""")]
    [InlineData("null")]
    [InlineData("")]
    public void Parse_InvalidContent_ThrowsFormatException(string json)
    {
        Assert.Throws<FormatException>(() => SwitcherSettings.Parse(json));
    }
}
