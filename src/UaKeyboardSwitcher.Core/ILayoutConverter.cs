namespace UaKeyboardSwitcher.Core;

/// <summary>
/// Converts text between keyboard layouts while preserving physical key positions.
/// </summary>
public interface ILayoutConverter
{
    string Convert(string text, LayoutConversionDirection direction);
}
