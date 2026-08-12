namespace UaKeyboardSwitcher.Core.Tests;

public class CoreAssemblySmokeTests
{
    [Fact]
    public void CoreAssemblyIsAccessible()
    {
        Assert.Equal(
            "UaKeyboardSwitcher.Core",
            typeof(CoreAssemblyMarker).Assembly.GetName().Name);
    }
}
