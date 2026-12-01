namespace UaKeyboardSwitcher.Core.Tests;

public class KeyClassifierTests
{
    [Theory]
    [InlineData(0x30u)] // 0
    [InlineData(0x39u)] // 9
    [InlineData(0x41u)] // A
    [InlineData(0x5Au)] // Z
    [InlineData(0xBAu)] // ;
    [InlineData(0xBBu)] // =
    [InlineData(0xBCu)] // ,
    [InlineData(0xBDu)] // -
    [InlineData(0xBEu)] // .
    [InlineData(0xBFu)] // /
    [InlineData(0xC0u)] // `
    [InlineData(0xDBu)] // [
    [InlineData(0xDCu)] // \
    [InlineData(0xDDu)] // ]
    [InlineData(0xDEu)] // '
    [InlineData(0xE2u)] // OEM_102
    public void Classify_MainBlockCharacterKeys_ArePrintable(uint vk)
    {
        Assert.Equal(KeyKind.Printable, KeyClassifier.Classify(vk));
    }

    [Fact]
    public void Classify_Space_IsSpace()
    {
        Assert.Equal(KeyKind.Space, KeyClassifier.Classify(0x20));
    }

    [Fact]
    public void Classify_Backspace_IsBackspace()
    {
        Assert.Equal(KeyKind.Backspace, KeyClassifier.Classify(0x08));
    }

    [Fact]
    public void Classify_Pause_IsHotkey()
    {
        Assert.Equal(KeyKind.Hotkey, KeyClassifier.Classify(0x13));
    }

    [Theory]
    [InlineData(0x0Du)] // Enter
    [InlineData(0x09u)] // Tab
    [InlineData(0x1Bu)] // Esc
    [InlineData(0x25u)] // Left
    [InlineData(0x26u)] // Up
    [InlineData(0x27u)] // Right
    [InlineData(0x28u)] // Down
    [InlineData(0x24u)] // Home
    [InlineData(0x23u)] // End
    [InlineData(0x21u)] // Page Up
    [InlineData(0x22u)] // Page Down
    [InlineData(0x2Du)] // Insert
    [InlineData(0x2Eu)] // Delete
    [InlineData(0x60u)] // Numpad 0
    [InlineData(0x69u)] // Numpad 9
    [InlineData(0x6Bu)] // Numpad +
    [InlineData(0x6Fu)] // Numpad /
    [InlineData(0x70u)] // F1
    [InlineData(0x87u)] // F24
    [InlineData(0x5Du)] // Apps (context menu)
    public void Classify_NavigationAndEditingKeys_AreReset(uint vk)
    {
        Assert.Equal(KeyKind.Reset, KeyClassifier.Classify(vk));
    }

    [Theory]
    [InlineData(0x10u)]
    [InlineData(0xA0u)]
    [InlineData(0xA1u)]
    [InlineData(0x11u)]
    [InlineData(0xA2u)]
    [InlineData(0xA3u)]
    [InlineData(0x12u)]
    [InlineData(0xA4u)]
    [InlineData(0xA5u)]
    [InlineData(0x5Bu)]
    [InlineData(0x5Cu)]
    public void Classify_ShiftCtrlAltWin_AreModifiers(uint vk)
    {
        Assert.Equal(KeyKind.Modifier, KeyClassifier.Classify(vk));
    }

    [Theory]
    [InlineData(0x14u)] // CapsLock
    [InlineData(0x90u)] // NumLock
    [InlineData(0x91u)] // ScrollLock
    [InlineData(0xADu)] // Volume mute
    [InlineData(0xB3u)] // Media play/pause
    public void Classify_StateAndMediaKeys_AreIgnored(uint vk)
    {
        Assert.Equal(KeyKind.Ignored, KeyClassifier.Classify(vk));
    }
}
