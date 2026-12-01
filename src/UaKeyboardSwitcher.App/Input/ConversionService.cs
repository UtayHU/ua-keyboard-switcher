using System.Diagnostics;
using System.Threading.Channels;
using UaKeyboardSwitcher.Core;
using static UaKeyboardSwitcher.App.Interop.NativeMethods;

namespace UaKeyboardSwitcher.App.Input;

/// <summary>
/// Single consumer of hook events: keeps the typed-word buffer and performs the
/// Pause conversion. Never logs keystrokes or converted text.
/// </summary>
internal sealed class ConversionService(
    ChannelReader<InputEvent> events,
    KeyboardLayoutService layouts,
    ConversionPlanner planner,
    InputSender sender)
{
    private readonly TypedWordBuffer _buffer = new();
    private bool _hotkeyHeld;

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
                KeyKind kind = _buffer.Process(keyEvent);
                if (kind == KeyKind.Hotkey)
                {
                    // Ignore auto-repeat while Pause is held: one press, one conversion.
                    bool pressed = keyEvent.IsKeyDown && !_hotkeyHeld;
                    _hotkeyHeld = keyEvent.IsKeyDown;
                    if (pressed)
                    {
                        Convert();
                    }
                }

                break;

            case InputEvent.MouseButtonDown:
                _buffer.Reset();
                break;

            case InputEvent.ForegroundChanged:
                _buffer.Reset();
                _buffer.ResetModifiers();
                break;
        }
    }

    private void Convert()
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
}
