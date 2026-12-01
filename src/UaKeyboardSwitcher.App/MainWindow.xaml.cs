using System.Windows;

namespace UaKeyboardSwitcher.App;

/// <summary>
/// Status window. Closing it shuts the application down and removes the hooks.
/// </summary>
public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }
}
