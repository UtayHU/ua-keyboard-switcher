namespace UaKeyboardSwitcher.Core.Tests;

public class TypedWordBufferTests
{
    private const uint Backspace = 0x08;
    private const uint Enter = 0x0D;
    private const uint KeyZ = 0x5A;
    private const uint Pause = 0x13;

    private readonly TypedWordBuffer _buffer = new();

    [Fact]
    public void Type_Word_RecordsPhysicalKeysWithoutShift()
    {
        UsKeyboard.Type(_buffer, "ghbdsn");

        Assert.Equal("ghbdsn", UsKeyboard.TextOf(_buffer.Keystrokes));
        Assert.All(_buffer.Keystrokes, stroke => Assert.False(stroke.Shift));
    }

    [Fact]
    public void Type_CapitalLetter_RecordsShiftOnlyOnThatKeystroke()
    {
        UsKeyboard.Type(_buffer, "Ghbdsn");

        Assert.True(_buffer.Keystrokes[0].Shift);
        Assert.All(_buffer.Keystrokes.Skip(1), stroke => Assert.False(stroke.Shift));
    }

    [Fact]
    public void Type_WithCapsLock_RecordsCapsLockOnEveryKeystroke()
    {
        UsKeyboard.Type(_buffer, "GHBDSN", capsLock: true);

        Assert.Equal(6, _buffer.Keystrokes.Count);
        Assert.All(_buffer.Keystrokes, stroke =>
        {
            Assert.True(stroke.CapsLock);
            Assert.False(stroke.Shift);
        });
    }

    [Fact]
    public void Type_SpaceBetweenWords_IsRecorded()
    {
        UsKeyboard.Type(_buffer, "ghbdsn vbh");

        Assert.Equal("ghbdsn vbh", UsKeyboard.TextOf(_buffer.Keystrokes));
    }

    [Fact]
    public void Backspace_RemovesLastKeystroke()
    {
        UsKeyboard.Type(_buffer, "ghbdx");
        UsKeyboard.Press(_buffer, Backspace);
        UsKeyboard.Type(_buffer, "sn");

        Assert.Equal("ghbdsn", UsKeyboard.TextOf(_buffer.Keystrokes));
    }

    [Fact]
    public void Backspace_OnEmptyBuffer_KeepsBufferEmpty()
    {
        UsKeyboard.Press(_buffer, Backspace);

        Assert.True(_buffer.IsEmpty);
    }

    [Fact]
    public void Enter_ResetsBuffer()
    {
        UsKeyboard.Type(_buffer, "ghbdsn");
        UsKeyboard.Press(_buffer, Enter);

        Assert.True(_buffer.IsEmpty);
    }

    [Fact]
    public void CtrlCombination_ResetsBuffer()
    {
        UsKeyboard.Type(_buffer, "ghbdsn");

        _buffer.Process(UsKeyboard.Down(UsKeyboard.LeftControl));
        UsKeyboard.Press(_buffer, KeyZ);
        _buffer.Process(UsKeyboard.Up(UsKeyboard.LeftControl));

        Assert.True(_buffer.IsEmpty);
    }

    [Fact]
    public void AltGrCombination_ResetsBuffer()
    {
        UsKeyboard.Type(_buffer, "ghbdsn");

        // Windows reports AltGr as a fake LCtrl followed by RAlt.
        _buffer.Process(UsKeyboard.Down(UsKeyboard.LeftControl));
        _buffer.Process(UsKeyboard.Down(UsKeyboard.RightAlt));
        UsKeyboard.Press(_buffer, 0x55); // U
        _buffer.Process(UsKeyboard.Up(UsKeyboard.RightAlt));
        _buffer.Process(UsKeyboard.Up(UsKeyboard.LeftControl));

        Assert.True(_buffer.IsEmpty);
    }

    [Fact]
    public void TypingAfterCtrlReleased_IsRecordedAgain()
    {
        _buffer.Process(UsKeyboard.Down(UsKeyboard.LeftControl));
        UsKeyboard.Press(_buffer, KeyZ);
        _buffer.Process(UsKeyboard.Up(UsKeyboard.LeftControl));

        UsKeyboard.Type(_buffer, "ghbdsn");

        Assert.Equal("ghbdsn", UsKeyboard.TextOf(_buffer.Keystrokes));
    }

    [Fact]
    public void Pause_ReturnsHotkeyAndKeepsBuffer()
    {
        UsKeyboard.Type(_buffer, "ghbdsn");

        KeyKind kind = _buffer.Process(UsKeyboard.Down(0x13));

        Assert.Equal(KeyKind.Hotkey, kind);
        Assert.Equal("ghbdsn", UsKeyboard.TextOf(_buffer.Keystrokes));
    }

    [Fact]
    public void ResolveHotkey_NoModifiers_ReturnsLastWord()
    {
        UsKeyboard.Type(_buffer, "ghbdsn");
        _buffer.Process(UsKeyboard.Down(Pause));

        Assert.Equal(HotkeyAction.LastWord, _buffer.ResolveHotkey());
    }

    [Theory]
    [InlineData(0xA0u)] // LShift
    [InlineData(0xA1u)] // RShift
    public void ResolveHotkey_ShiftHeld_ReturnsSelection(uint shift)
    {
        _buffer.Process(UsKeyboard.Down(shift));
        _buffer.Process(UsKeyboard.Down(Pause));

        Assert.Equal(HotkeyAction.Selection, _buffer.ResolveHotkey());
    }

    [Theory]
    [InlineData(0xA2u)] // LCtrl
    [InlineData(0xA3u)] // RCtrl
    [InlineData(0xA4u)] // LAlt
    [InlineData(0xA5u)] // RAlt
    [InlineData(0x5Bu)] // LWin
    [InlineData(0x5Cu)] // RWin
    public void ResolveHotkey_CommandModifierHeld_ReturnsNone(uint modifier)
    {
        _buffer.Process(UsKeyboard.Down(modifier));
        _buffer.Process(UsKeyboard.Down(Pause));

        Assert.Equal(HotkeyAction.None, _buffer.ResolveHotkey());
    }

    [Theory]
    [InlineData(0xA2u)] // LCtrl
    [InlineData(0xA4u)] // LAlt
    [InlineData(0x5Bu)] // LWin
    public void ResolveHotkey_CommandModifierWithShift_ReturnsNone(uint modifier)
    {
        _buffer.Process(UsKeyboard.Down(UsKeyboard.LeftShift));
        _buffer.Process(UsKeyboard.Down(modifier));
        _buffer.Process(UsKeyboard.Down(Pause));

        Assert.Equal(HotkeyAction.None, _buffer.ResolveHotkey());
    }

    [Fact]
    public void ResolveHotkey_AfterShiftReleased_ReturnsLastWord()
    {
        _buffer.Process(UsKeyboard.Down(UsKeyboard.LeftShift));
        _buffer.Process(UsKeyboard.Up(UsKeyboard.LeftShift));

        Assert.Equal(HotkeyAction.LastWord, _buffer.ResolveHotkey());
    }

    [Fact]
    public void Reset_ClearsBuffer()
    {
        UsKeyboard.Type(_buffer, "ghbdsn");

        _buffer.Reset();

        Assert.True(_buffer.IsEmpty);
    }

    [Fact]
    public void ResetModifiers_ForgetsStuckModifier()
    {
        // Win pressed, key-up lost (e.g. Win+L locked the session).
        _buffer.Process(UsKeyboard.Down(0x5B));
        _buffer.ResetModifiers();

        UsKeyboard.Type(_buffer, "ghbdsn");

        Assert.Equal("ghbdsn", UsKeyboard.TextOf(_buffer.Keystrokes));
    }

    [Fact]
    public void Type_BeyondMaxLength_KeepsMostRecentKeystrokes()
    {
        UsKeyboard.Type(_buffer, new string('a', TypedWordBuffer.MaxLength));
        UsKeyboard.Type(_buffer, "ghbdsn");

        Assert.Equal(TypedWordBuffer.MaxLength, _buffer.Keystrokes.Count);
        Assert.EndsWith("ghbdsn", UsKeyboard.TextOf(_buffer.Keystrokes));
    }

    [Fact]
    public void NotRecording_TypedKeys_AreNotStored()
    {
        _buffer.IsRecording = false;

        UsKeyboard.Type(_buffer, "ghbdsn");
        UsKeyboard.Press(_buffer, Backspace);

        Assert.True(_buffer.IsEmpty);
    }

    [Fact]
    public void NotRecording_TurningOff_ClearsBuffer()
    {
        UsKeyboard.Type(_buffer, "ghbdsn");

        _buffer.IsRecording = false;

        Assert.True(_buffer.IsEmpty);
    }

    [Fact]
    public void NotRecording_ShiftHeldIntoNormalField_IsKept()
    {
        _buffer.IsRecording = false;
        _buffer.Process(UsKeyboard.Down(UsKeyboard.LeftShift));

        _buffer.IsRecording = true;
        _buffer.Process(UsKeyboard.Down(0x47)); // G
        _buffer.Process(UsKeyboard.Up(0x47));
        _buffer.Process(UsKeyboard.Up(UsKeyboard.LeftShift));

        Assert.Equal("G", UsKeyboard.TextOf(_buffer.Keystrokes));
    }

    [Fact]
    public void NotRecording_ShiftHeld_ResolvesSelection()
    {
        _buffer.IsRecording = false;
        _buffer.Process(UsKeyboard.Down(UsKeyboard.LeftShift));
        _buffer.Process(UsKeyboard.Down(Pause));

        Assert.Equal(HotkeyAction.Selection, _buffer.ResolveHotkey());
    }

    [Fact]
    public void NotRecording_TurnedBackOn_RecordsAgain()
    {
        _buffer.IsRecording = false;
        UsKeyboard.Type(_buffer, "qwerty");

        _buffer.IsRecording = true;
        UsKeyboard.Type(_buffer, "ghbdsn");

        Assert.Equal("ghbdsn", UsKeyboard.TextOf(_buffer.Keystrokes));
    }

    [Fact]
    public void KeyStroke_ToString_DoesNotRevealKey()
    {
        UsKeyboard.Type(_buffer, "g");

        Assert.Equal(nameof(KeyStroke), _buffer.Keystrokes[0].ToString());
    }
}
