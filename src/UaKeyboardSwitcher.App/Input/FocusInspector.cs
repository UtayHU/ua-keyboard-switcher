using System.Diagnostics;
using System.Windows.Automation;

namespace UaKeyboardSwitcher.App.Input;

/// <summary>What is known about the element that has keyboard focus.</summary>
internal enum FocusState
{
    /// <summary>Focus moved and the element has not been inspected yet.</summary>
    Unknown,

    /// <summary>An ordinary element: typing may be recorded and converted.</summary>
    Normal,

    /// <summary>A password field, or an element that could not be inspected.</summary>
    Password
}

/// <summary>
/// Asks UI Automation whether the focused element is a password field.
/// Call from the conversion consumer thread, never from a hook callback:
/// the query is cross-process and can take a while.
/// </summary>
internal sealed class FocusInspector
{
    public FocusState Inspect()
    {
        try
        {
            AutomationElement? focused = AutomationElement.FocusedElement;
            if (focused is null)
            {
                return FocusState.Normal; // Nothing focused: nothing to hide.
            }

            object value = focused.GetCurrentPropertyValue(AutomationElement.IsPasswordProperty, ignoreDefaultValue: false);
            return value is true ? FocusState.Password : FocusState.Normal;
        }
        catch (Exception exception)
        {
            // Fail closed: an element we cannot inspect is treated as a password field.
            // Only the exception type is logged, never element names or values.
            Debug.WriteLine($"Focus inspection error: {exception.GetType().Name}");
            return FocusState.Password;
        }
    }
}
