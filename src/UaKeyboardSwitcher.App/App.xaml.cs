using System.ComponentModel;
using System.Threading.Channels;
using System.Windows;
using UaKeyboardSwitcher.App.Input;
using UaKeyboardSwitcher.Core;

namespace UaKeyboardSwitcher.App;

public partial class App : Application
{
    private const string SingleInstanceMutexName = @"Local\UaKeyboardSwitcher";
    private const string Title = "UA Keyboard Switcher";

    private Mutex? _singleInstance;
    private InputHookHost? _hooks;
    private ClipboardOwnerWindow? _clipboardOwner;
    private CancellationTokenSource? _stopping;
    private Task? _conversion;
    private HotkeyGate? _hotkeyGate;
    private ChannelWriter<InputEvent>? _eventWriter;
    private TrayIcon? _tray;
    private MainWindow? _mainWindow;
    private readonly AutostartService _autostart = new();

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        if (!TryAcquireSingleInstance())
        {
            MessageBox.Show(
                "UA Keyboard Switcher вже запущено.",
                Title,
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            Shutdown();
            return;
        }

        LoadedSettings settings = SettingsStore.Load();
        if (settings.IsFileInvalid)
        {
            MessageBox.Show(
                $"Не вдалося прочитати файл налаштувань:\n{settings.FilePath}\n\n" +
                "Діє список програм-винятків за замовчуванням. Виправте файл і перезапустіть перемикач.",
                Title,
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }

        Channel<InputEvent> events = Channel.CreateUnbounded<InputEvent>(
            // Two writers: the hook thread and the UI thread (pause changes).
            new UnboundedChannelOptions { SingleReader = true, SingleWriter = false });
        _eventWriter = events.Writer;

        // Created here so the UI thread's message loop serves the clipboard owner window.
        _clipboardOwner = new ClipboardOwnerWindow();

        _hotkeyGate = new HotkeyGate();
        var conversionService = new ConversionService(
            events.Reader,
            new KeyboardLayoutService(),
            new ConversionPlanner(new WindowsKeystrokeTranslator()),
            new InputSender(),
            new ClipboardService(_clipboardOwner.Handle),
            new LayoutConverter(),
            new AppExclusionList(settings.Settings.ExcludedApps),
            _hotkeyGate,
            new FocusInspector());

        conversionService.Initialize();

        _stopping = new CancellationTokenSource();
        _conversion = Task.Run(() => conversionService.RunAsync(_stopping.Token));

        _hooks = new InputHookHost(events.Writer, _hotkeyGate);
        try
        {
            _hooks.Start();
        }
        catch (Win32Exception exception)
        {
            MessageBox.Show(
                $"Не вдалося перехопити клавіатуру: {exception.Message}",
                Title,
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(1);
            return;
        }

        _tray = new TrayIcon();
        _tray.CommandInvoked += OnTrayCommand;
        _tray.MenuStateProvider = _autostart.GetMenuState;
        _tray.Show();

        // Autostart is silent; after a manual start, point the user at the (often hidden) icon.
        if (!e.Args.Contains(AutostartCommand.Argument, StringComparer.OrdinalIgnoreCase))
        {
            _tray.ShowNotification(
                "UA Keyboard Switcher працює",
                "Іконка перемикача — в області сповіщень. Якщо її не видно, натисніть стрілку ˄ на панелі завдань.");
        }
    }

    protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
    {
        // Windows is signing out: let the status window close instead of hiding.
        if (_mainWindow is not null)
        {
            _mainWindow.AllowClose = true;
        }

        base.OnSessionEnding(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        // First, so no stale icon is left in the notification area.
        _tray?.Dispose();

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

    /// <summary>
    /// Takes the single-instance mutex. Returns false when another copy already runs, including
    /// an elevated copy: its mutex denies an unelevated process access (UnauthorizedAccessException).
    /// </summary>
    private bool TryAcquireSingleInstance()
    {
        try
        {
            _singleInstance = new Mutex(initiallyOwned: true, SingleInstanceMutexName, out bool createdNew);
            if (createdNew)
            {
                return true;
            }
        }
        catch (UnauthorizedAccessException)
        {
            // Fall through: treated the same as an existing instance.
        }

        _singleInstance?.Dispose();
        _singleInstance = null;
        return false;
    }

    private void OnTrayCommand(TrayCommand command)
    {
        switch (command)
        {
            case TrayCommand.TogglePause:
                TogglePause();
                break;

            case TrayCommand.OpenSettings:
                if (!SettingsStore.OpenInEditor(SettingsStore.DefaultFilePath))
                {
                    MessageBox.Show(
                        $"Не вдалося відкрити файл налаштувань:\n{SettingsStore.DefaultFilePath}",
                        Title,
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                }

                break;

            case TrayCommand.ToggleAutostart:
                _ = ToggleAutostartAsync(elevated: false);
                break;

            case TrayCommand.ToggleElevatedAutostart:
                _ = ToggleAutostartAsync(elevated: true);
                break;

            case TrayCommand.ShowWindow:
                ShowMainWindow();
                break;

            case TrayCommand.Exit:
                if (_mainWindow is not null)
                {
                    _mainWindow.AllowClose = true;
                }

                Shutdown();
                break;
        }
    }

    private async Task ToggleAutostartAsync(bool elevated)
    {
        // A declined UAC prompt (Cancelled) is the user's choice and is not reported.
        if (await _autostart.ToggleAsync(elevated) == AutostartChange.Failed)
        {
            MessageBox.Show(
                "Не вдалося змінити автозапуск.",
                Title,
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    private void TogglePause()
    {
        if (_hotkeyGate is null || _tray is null)
        {
            return;
        }

        bool paused = !_hotkeyGate.Paused;
        _hotkeyGate.Paused = paused;

        // The consumer drops the buffer, so nothing typed before pausing is converted after resuming.
        _eventWriter?.TryWrite(InputEvent.PauseChanged.Instance);

        _tray.SetPaused(paused);
        _mainWindow?.SetPaused(paused);
    }

    private void ShowMainWindow()
    {
        if (_mainWindow is null)
        {
            _mainWindow = new MainWindow();
            _mainWindow.SetPaused(_hotkeyGate?.Paused ?? false);
        }

        _mainWindow.Show();
        if (_mainWindow.WindowState == WindowState.Minimized)
        {
            _mainWindow.WindowState = WindowState.Normal;
        }

        _mainWindow.Activate();
    }
}
