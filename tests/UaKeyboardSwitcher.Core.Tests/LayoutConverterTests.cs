namespace UaKeyboardSwitcher.Core.Tests;

public class LayoutConverterTests
{
    private readonly LayoutConverter _converter = new();

    [Fact]
    public void Convert_EnglishToUkrainian_ConvertsApostropheWordByKeyPosition()
    {
        Assert.Equal(
            "комп'ютер",
            _converter.Convert("rjvg`.nth", LayoutConversionDirection.EnglishToUkrainian));
    }

    [Fact]
    public void Convert_EnglishToUkrainian_DoesNotSpecialCaseIncorrectExample()
    {
        Assert.Equal(
            "компєутр",
            _converter.Convert("rjvg'enh", LayoutConversionDirection.EnglishToUkrainian));
    }

    [Theory]
    [InlineData("ghbdsn", "привіт")]
    [InlineData("GHBDSN", "ПРИВІТ")]
    [InlineData("GhBdSn", "ПрИвІт")]
    public void Convert_EnglishToUkrainian_PreservesPerCharacterCase(string source, string expected)
    {
        Assert.Equal(expected, _converter.Convert(source, LayoutConversionDirection.EnglishToUkrainian));
    }

    [Theory]
    [InlineData("руддщ", "hello")]
    [InlineData("РУДДЩ", "HELLO")]
    [InlineData("РуДдЩ", "HeLlO")]
    public void Convert_UkrainianToEnglish_PreservesPerCharacterCase(string source, string expected)
    {
        Assert.Equal(expected, _converter.Convert(source, LayoutConversionDirection.UkrainianToEnglish));
    }

    [Theory]
    [InlineData("s]'", "іїє")]
    [InlineData("S}\"", "ІЇЄ")]
    public void Convert_EnglishToUkrainian_ConvertsUkrainianSpecificLetters(string source, string expected)
    {
        Assert.Equal(expected, _converter.Convert(source, LayoutConversionDirection.EnglishToUkrainian));
    }

    [Theory]
    [InlineData("`", "'")]
    [InlineData("'", "`")]
    public void Convert_ConvertsApostropheKey(string source, string expected)
    {
        LayoutConversionDirection direction = source == "`"
            ? LayoutConversionDirection.EnglishToUkrainian
            : LayoutConversionDirection.UkrainianToEnglish;

        Assert.Equal(expected, _converter.Convert(source, direction));
    }

    [Theory]
    [InlineData("[]{};:'\",.<>/?\\|", "хїХЇжЖєЄбюБЮ.,\\/")]
    [InlineData("!@#$%^&*()", "!\"№;%:?*()")]
    public void Convert_EnglishToUkrainian_ConvertsPunctuationByKeyPosition(string source, string expected)
    {
        Assert.Equal(expected, _converter.Convert(source, LayoutConversionDirection.EnglishToUkrainian));
    }

    [Fact]
    public void Convert_UkrainianToEnglish_ConvertsPunctuationByKeyPosition()
    {
        Assert.Equal(
            "[]{};:'\",.<>/?\\|",
            _converter.Convert("хїХЇжЖєЄбюБЮ.,\\/", LayoutConversionDirection.UkrainianToEnglish));
    }

    [Theory]
    [InlineData(LayoutConversionDirection.EnglishToUkrainian)]
    [InlineData(LayoutConversionDirection.UkrainianToEnglish)]
    public void Convert_PreservesDigitsAndWhitespace(LayoutConversionDirection direction)
    {
        const string text = "0123456789 \t\r\n";

        Assert.Equal(text, _converter.Convert(text, direction));
    }

    [Fact]
    public void Convert_EnglishToUkrainian_ConvertsMultiwordText()
    {
        Assert.Equal(
            "привіт мир",
            _converter.Convert("ghbdsn vbh", LayoutConversionDirection.EnglishToUkrainian));
    }

    [Theory]
    [InlineData(LayoutConversionDirection.EnglishToUkrainian)]
    [InlineData(LayoutConversionDirection.UkrainianToEnglish)]
    public void Convert_EmptyString_ReturnsEmptyString(LayoutConversionDirection direction)
    {
        Assert.Equal(string.Empty, _converter.Convert(string.Empty, direction));
    }

    [Theory]
    [InlineData(LayoutConversionDirection.EnglishToUkrainian)]
    [InlineData(LayoutConversionDirection.UkrainianToEnglish)]
    public void Convert_PreservesCharactersWithoutMapping(LayoutConversionDirection direction)
    {
        const string text = "🙂—ґҐ";

        Assert.Equal(text, _converter.Convert(text, direction));
    }

    [Fact]
    public void Convert_EnglishToUkrainianToEnglish_RoundTripsMappedCharacters()
    {
        const string english = "`~QqWwEeRrTtYyUuIiOoPp[]{}\\|AaSsDdFfGgHhJjKkLl;:'\"ZzXxCcVvBbNnMm,<.>/?1234567890-_=+!@#$%^&*()";

        string ukrainian = _converter.Convert(english, LayoutConversionDirection.EnglishToUkrainian);
        string roundTrip = _converter.Convert(ukrainian, LayoutConversionDirection.UkrainianToEnglish);

        Assert.Equal(english, roundTrip);
    }

    [Fact]
    public void Convert_UkrainianToEnglishToUkrainian_RoundTripsMappedCharacters()
    {
        const string ukrainian = "'₴ЙйЦцУуКкЕеНнГгШшЩщЗзХхЇї\\/ФфІіВвАаПпРрОоЛлДдЖжЄєЯяЧчСсМмИиТтЬьБбЮю.,1234567890-_=+!\"№;%:?*()";

        string english = _converter.Convert(ukrainian, LayoutConversionDirection.UkrainianToEnglish);
        string roundTrip = _converter.Convert(english, LayoutConversionDirection.EnglishToUkrainian);

        Assert.Equal(ukrainian, roundTrip);
    }

    [Theory]
    [InlineData("ghbdsn vbh", LayoutConversionDirection.EnglishToUkrainian)]
    [InlineData("руддщ цщкдв", LayoutConversionDirection.UkrainianToEnglish)]
    [InlineData("руддщ world", LayoutConversionDirection.UkrainianToEnglish)]
    [InlineData("12345", LayoutConversionDirection.EnglishToUkrainian)]
    [InlineData("", LayoutConversionDirection.EnglishToUkrainian)]
    public void DetectDirection_UsesCyrillicPresence(string text, LayoutConversionDirection expected)
    {
        Assert.Equal(expected, LayoutConverter.DetectDirection(text));
    }

    [Theory]
    [InlineData("ghbdsn vbh", "привіт мир")]
    [InlineData("руддщ цщкдв", "hello world")]
    [InlineData("Ghbdsn? ;jdnbq!", "Привіт, жовтий!")]
    [InlineData("ghbdsn\r\nvbh", "привіт\r\nмир")]
    [InlineData("руддщ world", "hello world")]
    [InlineData("12345", "12345")]
    public void DetectDirectionThenConvert_SelectionScenarios(string selection, string expected)
    {
        string converted = _converter.Convert(selection, LayoutConverter.DetectDirection(selection));

        Assert.Equal(expected, converted);
    }

    [Fact]
    public void DetectDirection_NullText_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => LayoutConverter.DetectDirection(null!));
    }

    [Fact]
    public void Convert_NullText_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            _converter.Convert(null!, LayoutConversionDirection.EnglishToUkrainian));
    }

    [Fact]
    public void Convert_UnknownDirection_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _converter.Convert("text", (LayoutConversionDirection)int.MaxValue));
    }
}
