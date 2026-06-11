using System.Windows;
using System.Windows.Input;
using ClaudeUsageWidget.Core;

namespace ClaudeUsageWidget;

public partial class MainWindow : Window
{
    private readonly MainViewModel _vm;
    private readonly SettingsStore _settings;

    public MainWindow(MainViewModel vm, SettingsStore settings)
    {
        InitializeComponent();
        _vm = vm;
        _settings = settings;
        DataContext = vm;
        if (settings.Current.WindowLeft is double l) Left = l;
        if (settings.Current.WindowTop is double t) Top = t;
    }

    private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState != MouseButtonState.Pressed) return;
        DragMove(); // blocks until release
        _settings.Current.WindowLeft = Left;
        _settings.Current.WindowTop = Top;
        _settings.Save();
    }

    private async void Refresh_Click(object sender, RoutedEventArgs e) => await _vm.RefreshAsync();

    private void Settings_Click(object sender, RoutedEventArgs e)
    {
        // settings live in the tray menu; the gear just reminds the user where
        MessageBox.Show(
            "Setările sunt în meniul iconiței din system tray (click dreapta pe iconiță).",
            "Claude Usage Widget", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Hide();
}
