namespace UaKeyboardSwitcher.Core;

/// <summary>
/// How to replace the last word: erase <see cref="Backspaces"/> characters, then type <see cref="Text"/>.
/// </summary>
public readonly record struct ReplacementPlan(int Backspaces, string Text)
{
    public static ReplacementPlan None { get; } = new(0, string.Empty);

    public bool IsEmpty => Backspaces == 0;

    // The text is private user input: never expose it through ToString().
    public override string ToString() =>
        $"{nameof(ReplacementPlan)}(Backspaces = {Backspaces}, TextLength = {Text.Length})";
}
