namespace UaKeyboardSwitcher.Core.Tests;

public class ConversionPlannerTests
{
    private static readonly nint English = 0x04090409;
    private static readonly nint Ukrainian = 0x04220422;

    private readonly TypedWordBuffer _buffer = new();
    private readonly FakeTranslator _translator = new();
    private readonly ConversionPlanner _planner;

    public ConversionPlannerTests()
    {
        _planner = new ConversionPlanner(_translator);
    }

    [Theory]
    [InlineData("ghbdsn", "привіт")]
    [InlineData("Ghbdsn", "Привіт")]
    [InlineData(";jdnbq", "жовтий")]
    [InlineData("rjvg`.nth", "комп'ютер")]
    public void Plan_EnglishKeystrokesToUkrainian_ConvertsWord(string typed, string expected)
    {
        UsKeyboard.Type(_buffer, typed);

        ReplacementPlan plan = _planner.Plan(_buffer.Keystrokes, Ukrainian);

        Assert.Equal(new ReplacementPlan(typed.Length, expected), plan);
    }

    [Fact]
    public void Plan_UkrainianKeystrokesToEnglish_ConvertsWord()
    {
        // "руддщ" typed on a Ukrainian layout uses the same keys as "hello".
        UsKeyboard.Type(_buffer, "hello");

        ReplacementPlan plan = _planner.Plan(_buffer.Keystrokes, English);

        Assert.Equal(new ReplacementPlan(5, "hello"), plan);
    }

    [Fact]
    public void Plan_WithCapsLock_KeepsUppercase()
    {
        UsKeyboard.Type(_buffer, "GHBDSN", capsLock: true);

        ReplacementPlan plan = _planner.Plan(_buffer.Keystrokes, Ukrainian);

        Assert.Equal(new ReplacementPlan(6, "ПРИВІТ"), plan);
    }

    [Fact]
    public void Plan_SeveralWords_ConvertsOnlyLastWord()
    {
        UsKeyboard.Type(_buffer, "ghbdsn vbh");

        ReplacementPlan plan = _planner.Plan(_buffer.Keystrokes, Ukrainian);

        Assert.Equal(new ReplacementPlan(3, "мир"), plan);
    }

    [Fact]
    public void Plan_TrailingSpaces_AreErasedAndRetyped()
    {
        UsKeyboard.Type(_buffer, "ghbdsn  ");

        ReplacementPlan plan = _planner.Plan(_buffer.Keystrokes, Ukrainian);

        Assert.Equal(new ReplacementPlan(8, "привіт  "), plan);
    }

    [Fact]
    public void Plan_SameKeystrokesBackToSourceLayout_RestoresOriginalWord()
    {
        UsKeyboard.Type(_buffer, "ghbdsn");

        ReplacementPlan forward = _planner.Plan(_buffer.Keystrokes, Ukrainian);
        ReplacementPlan back = _planner.Plan(_buffer.Keystrokes, English);

        Assert.Equal("привіт", forward.Text);
        Assert.Equal(new ReplacementPlan(6, "ghbdsn"), back);
    }

    [Fact]
    public void Plan_EmptyBuffer_ReturnsNone()
    {
        Assert.True(_planner.Plan(_buffer.Keystrokes, Ukrainian).IsEmpty);
    }

    [Fact]
    public void Plan_OnlySpaces_ReturnsNone()
    {
        UsKeyboard.Type(_buffer, "   ");

        Assert.True(_planner.Plan(_buffer.Keystrokes, Ukrainian).IsEmpty);
    }

    [Fact]
    public void Plan_KeyWithoutCharacterInTargetLayout_ReturnsNone()
    {
        UsKeyboard.Type(_buffer, "ghbdsn");
        _translator.Untranslatable = 'd';

        Assert.True(_planner.Plan(_buffer.Keystrokes, Ukrainian).IsEmpty);
    }

    [Fact]
    public void ReplacementPlan_ToString_DoesNotRevealText()
    {
        var plan = new ReplacementPlan(6, "привіт");

        Assert.DoesNotContain("привіт", plan.ToString());
    }

    /// <summary>
    /// Translates keystrokes as a US keyboard would, then converts to Ukrainian
    /// with the table-based <see cref="LayoutConverter"/> when the target is Ukrainian.
    /// </summary>
    private sealed class FakeTranslator : IKeystrokeTranslator
    {
        private readonly LayoutConverter _converter = new();

        public char? Untranslatable { get; set; }

        public string Translate(KeyStroke stroke, nint layout)
        {
            char english = UsKeyboard.CharacterFor(stroke);

            if (english == Untranslatable)
            {
                return string.Empty;
            }

            string text = english.ToString();

            return layout == Ukrainian
                ? _converter.Convert(text, LayoutConversionDirection.EnglishToUkrainian)
                : text;
        }
    }
}
