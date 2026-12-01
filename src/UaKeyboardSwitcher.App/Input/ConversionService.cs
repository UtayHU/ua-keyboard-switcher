using System.Diagnostics;
using System.Globalization;
using System.Threading.Channels;
using UaKeyboardSwitcher.Core;
using static UaKeyboardSwitcher.App.Interop.NativeMethods;

namespace UaKeyboardSwitcher.App.Input;

/// <summary>
/// Single consumer of hook events: keeps the typed-word buffer and performs the
/// Pause (last word) and Shift+Pause (selection) conversions. Stays inactive while
/// paused, in excluded programs and in password fields.
/// Never logs keystrokes, selected or converted text, or clipboard contents.
/// </summary>
internal sealed class ConversionService(
    ChannelReader<InputEvent> events,
    KeyboardLayoutService layouts,
    ConversionPlanner planner,
    InputSender sender,
    ClipboardService clipboard,
    ILayoutConverter converter,
    AppExclusionList exclusions,
    HotkeyGate hotkeyGate,
    FocusInspector focusInspector)
{
    private static readonly TimeSpan CopyTimeout = TimeSpan.FromMilliseconds(500);
    private static readonly TimeSpan CopyPollInterval = TimeSpan.FromMilliseconds(10);
    private static readonly TimeSpan PasteDelay = TimeSpan.FromMilliseconds(300);

    /// <summary>Longer pasted text is not reselected, so as not to flood the input queue.</summary>
    private const int MaxReselectLength = 2000;

    private readonly TypedWordBuffer _buffer = new();
    private bool _hotkeyHeld;
    private bool _foregroundExcluded;
    private FocusState _focusState = FocusState.Unknown;

    /// <summary>
    /// Decides whether the current foreground window belongs to an excluded program.
    /// Call once before <see cref="RunAsync"/> so the hook knows about Pause from the start.
    /// </summary>
    public void Initialize() => UpdateForeground();

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        await foreach (InputEvent inputEvent in events.ReadAllAsync(cancellationToken))
        {
            try
            {
                Handle(inputEvent);
            }
            catch (Exception exception)
            {
                Debug.WriteLine($"Conversion error: {exception.GetType().Name}");
            }
        }
    }

    private void Handle(InputEvent inputEvent)
    {
        switch (inputEvent)
        {
            case InputEvent.Key { Event: var keyEvent }:
                if (keyEvent.IsKeyDown && KeyClassifier.Classify(keyEvent.VirtualKey) is KeyKind.Printable or KeyKind.Space)
                {
                    // Decided before the key reaches the buffer, so password keys never enter it.
                    _buffer.IsRecording = IsActiveHere();
                }

                KeyKind kind = _buffer.Process(keyEvent);
                if (kind == KeyKind.Hotkey)
                {
                    // Ignore auto-repeat while Pause is held: one press, one conversion.
                    bool pressed = keyEvent.IsKeyDown && !_hotkeyHeld;
                    _hotkeyHeld = keyEvent.IsKeyDown;
                    if (pressed)
                    {
                        OnHotkey();
                    }
                }

                break;

            case InputEvent.MouseButtonDown:
                _buffer.Reset();
                break;

            case InputEvent.ForegroundChanged:
                _buffer.Reset();
                _buffer.ResetModifiers();
                _focusState = FocusState.Unknown;
                UpdateForeground();
                break;

            case InputEvent.FocusChanged:
                // Same window, so key-up events are not lost: modifiers stay tracked.
                _buffer.Reset();
                _focusState = FocusState.Unknown;
                break;

            case InputEvent.PauseChanged:
                // Nothing typed before pausing may be converted after resuming.
                _buffer.Reset();
                break;
        }
    }

    /// <summary>
    /// True when typing may be recorded and hotkeys acted on: the switcher is not paused,
    /// the foreground program is not excluded and the focused element is not a password
    /// field. The focused element is inspected lazily, once per focus change.
    /// </summary>
    private bool IsActiveHere()
    {
        if (hotkeyGate.Paused || _foregroundExcluded)
        {
            return false;
        }

        if (_focusState == FocusState.Unknown)
        {
            _focusState = focusInspector.Inspect();
        }

        return _focusState != FocusState.Password;
    }

    private void UpdateForeground()
    {
        string? processFileName = ForegroundProcess.GetFileName(GetForegroundWindow());
        _foregroundExcluded = exclusions.IsExcluded(processFileName);
        hotkeyGate.ForegroundExcluded = _foregroundExcluded;
    }

    private void OnHotkey()
    {
        if (!IsActiveHere())
        {
            return; // Paused, excluded program or password field: change nothing.
        }

        switch (_buffer.ResolveHotkey())
        {
            case HotkeyAction.LastWord:
                ConvertLastWord();
                break;
            case HotkeyAction.Selection:
                ConvertSelection();
                break;
        }
    }

    private void ConvertLastWord()
    {
        nint window = GetForegroundWindow();
        if (window == 0)
        {
            return;
        }

        nint? target = layouts.FindTarget(layouts.GetLayout(window));
        if (target is null)
        {
            return;
        }

        ReplacementPlan plan = planner.Plan(_buffer.Keystrokes, target.Value);
        if (plan.IsEmpty)
        {
            return;
        }

        sender.Send(plan);
        layouts.Switch(window, target.Value);
    }

    private void ConvertSelection()
    {
        nint window = GetForegroundWindow();
        if (window == 0)
        {
            return;
        }

        // Snapshot before Ctrl+C, so the user's own clipboard content is what comes back.
        ClipboardSnapshot snapshot = clipboard.Capture();
        uint sequence = clipboard.SequenceNumber;

        sender.SendCopy();
        if (!WaitForClipboardChange(sequence))
        {
            return; // Nothing was copied, the clipboard was not touched.
        }

        LayoutConversionDirection direction;
        string converted;
        try
        {
            string? text = clipboard.ReadText();
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            direction = LayoutConverter.DetectDirection(text);
            converted = converter.Convert(text, direction);
            if (converted == text)
            {
                return;
            }

            clipboard.WriteTemporaryText(converted);
            sender.SendPaste();

            // The target reads the clipboard while handling Ctrl+V; give it time before restoring.
            Thread.Sleep(PasteDelay);
        }
        finally
        {
            clipboard.Restore(snapshot);
        }

        // Select the pasted text, so a second Shift+Pause converts it back instead of
        // copying the whole line (VS Code with an empty selection). Done after the paste
        // delay: VS Code reads the clipboard asynchronously and could see Shift+Left first.
        // \r\n and emoji are one caret step each, hence text elements rather than chars.
        int caretSteps = new StringInfo(converted).LengthInTextElements;
        if (caretSteps <= MaxReselectLength)
        {
            sender.SelectBeforeCaret(caretSteps);
        }

        ushort targetLanguage = direction == LayoutConversionDirection.EnglishToUkrainian
            ? KeyboardLayoutService.Ukrainian
            : KeyboardLayoutService.EnglishUs;

        if (layouts.FindLayout(targetLanguage) is nint target)
        {
            layouts.Switch(window, target);
        }

        // Injected input is invisible to the hook, so the buffer no longer matches the field.
        _buffer.Reset();
    }

    private bool WaitForClipboardChange(uint sequence)
    {
        var stopwatch = Stopwatch.StartNew();

        while (stopwatch.Elapsed < CopyTimeout)
        {
            if (clipboard.SequenceNumber != sequence)
            {
                return true;
            }

            Thread.Sleep(CopyPollInterval);
        }

        return clipboard.SequenceNumber != sequence;
    }
}
