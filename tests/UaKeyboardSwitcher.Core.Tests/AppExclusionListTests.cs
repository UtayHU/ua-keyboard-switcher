namespace UaKeyboardSwitcher.Core.Tests;

public class AppExclusionListTests
{
    [Theory]
    [InlineData("keepass.exe", "KeePass.exe")]
    [InlineData("KeePassXC", "KeePassXC.exe")]
    [InlineData("  game.exe  ", "game.exe")]
    [InlineData("tool.com", "TOOL.COM")]
    public void IsExcluded_MatchingEntry_ReturnsTrue(string entry, string processFileName)
    {
        var list = new AppExclusionList([entry]);

        Assert.True(list.IsExcluded(processFileName));
    }

    [Theory]
    [InlineData("KeePass.exe", "notepad.exe")]
    [InlineData("KeePassXC", "KeePassXC")]
    [InlineData(@"C:\Tools\game.exe", "game.exe")]
    [InlineData("tools/game.exe", "game.exe")]
    [InlineData("game", "game.com")]
    public void IsExcluded_NonMatchingEntry_ReturnsFalse(string entry, string processFileName)
    {
        var list = new AppExclusionList([entry]);

        Assert.False(list.IsExcluded(processFileName));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void IsExcluded_UnknownProcess_ReturnsFalse(string? processFileName)
    {
        var list = new AppExclusionList(["KeePass.exe"]);

        Assert.False(list.IsExcluded(processFileName));
    }

    [Fact]
    public void Constructor_DropsEmptyAndPathEntries()
    {
        var list = new AppExclusionList(["", "  ", @"C:\game.exe", "KeePass.exe", "keepass"]);

        Assert.Equal(1, list.Count);
    }

    [Fact]
    public void IsExcluded_EmptyList_ExcludesNothing()
    {
        var list = new AppExclusionList([]);

        Assert.False(list.IsExcluded("KeePass.exe"));
    }
}
