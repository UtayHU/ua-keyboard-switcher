using System.ComponentModel;
using System.Threading.Channels;
using System.Windows;
using UaKeyboardSwitcher.App.Input;
using UaKeyboardSwitcher.Core;

namespace UaKeyboardSwitcher.App;

public partial class App : Application
{
    private const string SingleInstanceMutexName = @"Local\UaKeyboardSwitcher";

    private Mutex? _singleInstance;
    private InputHookHost? _hooks;
    private ClipboardOwnerWindow? _clipboardOwner;
    private CancellationTokenSource? _stopping;
    private Task? _conversion;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _singleInstance = new Mutex(initiallyOwned: true, SingleInstanceMutexName, out bool createdNew);
        if (!createdNew)
        {
            _singleInstance.Dispose();
            _singleInstance = null;
            MessageBox.Show(
                "UA Keyboard Switcher вже запущено.",
                "UA Keyboard Switcher",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            Shutdown();
            return;
        }

        Channel<InputEvent> events = Channel.CreateUnbounded<InputEvent>(
            new UnboundedChannelOptions { SingleReader = true, SingleWriter = true });

        // Created here so the UI thread's message loop serves the clipboard owner window.
        _clipboardOwner = new ClipboardOwnerWindow();

        var conversionService = new ConversionService(
            events.Reader,
            new KeyboardLayoutService(),
            new ConversionPlanner(new WindowsKeystrokeTranslator()),
            new InputSender(),
            new ClipboardService(_clipboardOwner.Handle),
            new LayoutConverter());

        _stopping = new CancellationTokenSource();
        _conversion = Task.Run(() => conversionService.RunAsync(_stopping.Token));

        _hooks = new InputHookHost(events.Writer);
        try
        {
            _hooks.Start();
        }
        catch (Win32Exception exception)
        {
            MessageBox.Show(
                $"Не вдалося перехопити клавіатуру: {exception.Message}",
                "UA Keyboard Switcher",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(1);
            return;
        }

        new MainWindow().Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _hooks?.Dispose();
        _stopping?.Cancel();

        try
        {
            _conversion?.Wait(TimeSpan.FromSeconds(2));
        }
        catch (AggregateException)
        {
            // Cancellation of the consumer loop is expected on exit.
        }

        _stopping?.Dispose();
        _clipboardOwner?.Dispose();
        _singleInstance?.ReleaseMutex();
        _singleInstance?.Dispose();

        base.OnExit(e);
    }
}
