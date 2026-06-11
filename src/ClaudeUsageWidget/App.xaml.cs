using System.IO;
using System.Net.Http;
using System.Windows;
using System.Windows.Threading;
using ClaudeUsageWidget.Core;

namespace ClaudeUsageWidget;

public partial class App : Application
{
    private MainWindow? _window;
    private DispatcherTimer? _fetchTimer;
    private DispatcherTimer? _tickTimer;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        var settings = new SettingsStore(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "ClaudeUsageWidget", "settings.json"));
        settings.Load();

        var http = new HttpClient();
        var store = new CredentialsStore(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            ".claude", ".credentials.json"));
        var service = new UsageService(store, new TokenRefresher(http), new UsageClient(http));
        var vm = new MainViewModel(service);

        _window = new MainWindow(vm, settings);

        _fetchTimer = new DispatcherTimer
        { Interval = TimeSpan.FromSeconds(settings.Current.RefreshIntervalSeconds) };
        _fetchTimer.Tick += async (_, _) => await vm.RefreshAsync();
        _fetchTimer.Start();

        _tickTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _tickTimer.Tick += (_, _) => vm.Tick();
        _tickTimer.Start();

        _window.Show();
        _ = vm.RefreshAsync();
    }

    public void SetRefreshInterval(int seconds)
    {
        if (_fetchTimer is not null)
            _fetchTimer.Interval = TimeSpan.FromSeconds(seconds);
    }
}
