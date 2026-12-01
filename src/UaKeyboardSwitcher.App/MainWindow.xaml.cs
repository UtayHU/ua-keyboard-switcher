using System.ComponentModel;
using System.Windows;

namespace UaKeyboardSwitcher.App;

/// <summary>
/// Status window, opened from the tray. Closing it only hides it; the switcher keeps
/// running until the user exits from the tray menu.
/// </summary>
public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    /// <summary>When true, closing really closes the window (application exit).</summary>
    public bool AllowClose { get; set; }

    public void SetPaused(bool paused) => StatusText.Text = paused ? "На паузі" : "Працює";

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!AllowClose)
        {
            e.Cancel = true;
            Hide();
        }

        base.OnClosing(e);
    }
}
