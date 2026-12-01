using static UaKeyboardSwitcher.Core.VirtualKeyCodes;

namespace UaKeyboardSwitcher.Core;

/// <summary>
/// Tracks the physical keystrokes of the text typed since the last reset.
/// Not thread-safe: feed it from a single consumer.
/// </summary>
public sealed class TypedWordBuffer
{
    /// <summary>
    /// Upper bound on stored keystrokes; the oldest ones are dropped first.
    /// Only the last word is ever converted, so this only guards memory.
    /// </summary>
    public const int MaxLength = 256;

    private readonly List<KeyStroke> _strokes = [];
    private readonly HashSet<uint> _heldModifiers = [];
    private bool _isRecording = true;

    public IReadOnlyList<KeyStroke> Keystrokes => _strokes;

    /// <summary>
    /// When false (password field, excluded program) typed keys are not stored and the
    /// buffer stays empty, while held modifiers are still tracked so the hotkey resolves
    /// correctly afterwards. Turning recording off clears the buffer.
    /// </summary>
    public bool IsRecording
    {
        get => _isRecording;
        set
        {
            _isRecording = value;
            if (!value)
            {
                Reset();
            }
        }
    }

    public bool IsEmpty => _strokes.Count == 0;

    /// <summary>
    /// Applies a key event to the buffer and returns how the key was classified.
    /// </summary>
    public KeyKind Process(KeyEvent keyEvent)
    {
        KeyKind kind = KeyClassifier.Classify(keyEvent.VirtualKey);

        if (kind == KeyKind.Modifier)
        {
            if (keyEvent.IsKeyDown)
            {
                _heldModifiers.Add(keyEvent.VirtualKey);
            }
            else
            {
                _heldModifiers.Remove(keyEvent.VirtualKey);
            }

            return kind;
        }

        if (!keyEvent.IsKeyDown || kind == KeyKind.Hotkey || !_isRecording)
        {
            return kind;
        }

        // Ctrl/Alt/Win combinations (including AltGr, reported as LCtrl + RAlt)
        // can edit text or move the caret in ways the buffer cannot follow.
        if (IsCommandModifierHeld())
        {
            Reset();
            return kind;
        }

        switch (kind)
        {
            case KeyKind.Printable:
            case KeyKind.Space:
                Append(new KeyStroke(keyEvent.ScanCode, keyEvent.VirtualKey, IsShiftHeld(), keyEvent.CapsLock));
                break;
            case KeyKind.Backspace:
                if (_strokes.Count > 0)
                {
                    _strokes.RemoveAt(_strokes.Count - 1);
                }

                break;
            case KeyKind.Reset:
                Reset();
                break;
        }

        return kind;
    }

    /// <summary>
    /// Decides what the hotkey does from the modifiers held right now:
    /// none → <see cref="HotkeyAction.LastWord"/>, only Shift → <see cref="HotkeyAction.Selection"/>,
    /// any of Ctrl/Alt/Win → <see cref="HotkeyAction.None"/>.
    /// </summary>
    public HotkeyAction ResolveHotkey()
    {
        if (IsCommandModifierHeld())
        {
            return HotkeyAction.None;
        }

        return IsShiftHeld() ? HotkeyAction.Selection : HotkeyAction.LastWord;
    }

    /// <summary>Clears the recorded keystrokes (mouse click, caret moved).</summary>
    public void Reset() => _strokes.Clear();

    /// <summary>
    /// Forgets which modifiers are held. Use when the foreground window changes,
    /// because key-up events can be lost (for example after Win+L).
    /// </summary>
    public void ResetModifiers() => _heldModifiers.Clear();

    private void Append(KeyStroke stroke)
    {
        if (_strokes.Count == MaxLength)
        {
            _strokes.RemoveAt(0);
        }

        _strokes.Add(stroke);
    }

    private bool IsShiftHeld() =>
        _heldModifiers.Contains(LeftShift) ||
        _heldModifiers.Contains(RightShift) ||
        _heldModifiers.Contains(VirtualKeyCodes.Shift);

    private bool IsCommandModifierHeld()
    {
        foreach (uint vk in _heldModifiers)
        {
            if (!KeyClassifier.IsShift(vk))
            {
                return true;
            }
        }

        return false;
    }
}
