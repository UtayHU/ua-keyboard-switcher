namespace UaKeyboardSwitcher.Core;

/// <summary>
/// Produces the text a physical keystroke types in a given keyboard layout.
/// </summary>
public interface IKeystrokeTranslator
{
    /// <param name="stroke">The recorded physical key press.</param>
    /// <param name="layout">Target layout handle (Windows HKL).</param>
    /// <returns>The produced text, or an empty string if the key produces nothing.</returns>
    string Translate(KeyStroke stroke, nint layout);
}
