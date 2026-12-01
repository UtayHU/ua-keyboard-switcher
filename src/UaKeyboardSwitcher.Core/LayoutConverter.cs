namespace UaKeyboardSwitcher.Core;

/// <summary>
/// Converts text between the US English and Ukrainian (Enhanced) Windows layouts.
/// </summary>
public sealed class LayoutConverter : ILayoutConverter
{
    // Characters at matching physical keys in Windows US (00000409) and
    // Ukrainian (Enhanced) (00020422), grouped by unshifted, shifted, and number rows.
    private const string EnglishCharacters =
        "`qwertyuiop[]\\asdfghjkl;'zxcvbnm,./" +
        "~QWERTYUIOP{}|ASDFGHJKL:\"ZXCVBNM<>?" +
        "1234567890-_=+!@#$%^&*()";

    private const string UkrainianCharacters =
        "'йцукенгшщзхї\\фівапролджєячсмитьбю." +
        "₴ЙЦУКЕНГШЩЗХЇ/ФІВАПРОЛДЖЄЯЧСМИТЬБЮ," +
        "1234567890-_=+!\"№;%:?*()";

    private static readonly IReadOnlyDictionary<char, char> EnglishToUkrainian =
        CreateMapping(EnglishCharacters, UkrainianCharacters);

    private static readonly IReadOnlyDictionary<char, char> UkrainianToEnglish =
        CreateMapping(UkrainianCharacters, EnglishCharacters);

    /// <summary>
    /// Picks the direction from the text itself: any Cyrillic character (U+0400–U+04FF)
    /// means Ukrainian → English, otherwise English → Ukrainian.
    /// </summary>
    public static LayoutConversionDirection DetectDirection(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        foreach (char character in text)
        {
            if (character is >= 'Ѐ' and <= 'ӿ')
            {
                return LayoutConversionDirection.UkrainianToEnglish;
            }
        }

        return LayoutConversionDirection.EnglishToUkrainian;
    }

    public string Convert(string text, LayoutConversionDirection direction)
    {
        ArgumentNullException.ThrowIfNull(text);

        IReadOnlyDictionary<char, char> mapping = direction switch
        {
            LayoutConversionDirection.EnglishToUkrainian => EnglishToUkrainian,
            LayoutConversionDirection.UkrainianToEnglish => UkrainianToEnglish,
            _ => throw new ArgumentOutOfRangeException(nameof(direction), direction, "Unknown conversion direction.")
        };

        if (text.Length == 0)
        {
            return string.Empty;
        }

        char[] converted = text.ToCharArray();

        for (int index = 0; index < converted.Length; index++)
        {
            if (mapping.TryGetValue(converted[index], out char replacement))
            {
                converted[index] = replacement;
            }
        }

        return new string(converted);
    }

    private static IReadOnlyDictionary<char, char> CreateMapping(string source, string target)
    {
        if (source.Length != target.Length)
        {
            throw new InvalidOperationException("Keyboard layout mappings must have equal lengths.");
        }

        var mapping = new Dictionary<char, char>(source.Length);

        for (int index = 0; index < source.Length; index++)
        {
            mapping.Add(source[index], target[index]);
        }

        return mapping;
    }
}
