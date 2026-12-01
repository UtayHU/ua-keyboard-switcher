using System.Text;

namespace UaKeyboardSwitcher.Core;

/// <summary>
/// Plans retyping of the last word in another keyboard layout.
/// </summary>
public sealed class ConversionPlanner(IKeystrokeTranslator translator)
{
    private readonly IKeystrokeTranslator _translator =
        translator ?? throw new ArgumentNullException(nameof(translator));

    /// <summary>
    /// The last word is the keystrokes after the last space. Spaces typed after it
    /// are erased and retyped so the caret ends up where it was.
    /// </summary>
    /// <returns><see cref="ReplacementPlan.None"/> when there is no word or a key has no character in the target layout.</returns>
    public ReplacementPlan Plan(IReadOnlyList<KeyStroke> strokes, nint targetLayout)
    {
        ArgumentNullException.ThrowIfNull(strokes);

        int wordEnd = strokes.Count;
        while (wordEnd > 0 && IsSpace(strokes[wordEnd - 1]))
        {
            wordEnd--;
        }

        int wordStart = wordEnd;
        while (wordStart > 0 && !IsSpace(strokes[wordStart - 1]))
        {
            wordStart--;
        }

        if (wordStart == wordEnd)
        {
            return ReplacementPlan.None;
        }

        var text = new StringBuilder();

        for (int index = wordStart; index < wordEnd; index++)
        {
            string translated = _translator.Translate(strokes[index], targetLayout);
            if (translated.Length == 0)
            {
                // Erasing a character we cannot retype would lose user text.
                return ReplacementPlan.None;
            }

            text.Append(translated);
        }

        int trailingSpaces = strokes.Count - wordEnd;
        text.Append(' ', trailingSpaces);

        return new ReplacementPlan(strokes.Count - wordStart, text.ToString());
    }

    private static bool IsSpace(KeyStroke stroke) => stroke.VirtualKey == VirtualKeyCodes.Space;
}
