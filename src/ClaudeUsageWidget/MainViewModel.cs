using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using ClaudeUsageWidget.Core;

namespace ClaudeUsageWidget;

public sealed class MainViewModel : INotifyPropertyChanged
{
    private readonly UsageService _service;
    private UsageSnapshot? _snapshot;
    private ServiceStatus _status = ServiceStatus.Offline;
    private string? _subscription;
    private DateTimeOffset? _lastSuccessAt;
    private bool _fetching;

    public MainViewModel(UsageService service) => _service = service;

    public event PropertyChangedEventHandler? PropertyChanged;

    public double FiveHourPercent => _snapshot?.FiveHourPercent ?? 0;
    public string FiveHourPercentText => _snapshot is null ? "—" : $"{_snapshot.FiveHourPercent:0} %";
    public string FiveHourResetText => _snapshot is null || _snapshot.FiveHourResetsAt == DateTimeOffset.MinValue
        ? "" : FormatRelativeReset(_snapshot.FiveHourResetsAt);

    public double WeeklyPercent => _snapshot?.WeeklyPercent ?? 0;
    public string WeeklyPercentText => _snapshot is null ? "—" : $"{_snapshot.WeeklyPercent:0} %";
    public string WeeklyResetText => _snapshot is null || _snapshot.WeeklyResetsAt == DateTimeOffset.MinValue
        ? "" : FormatAbsoluteReset(_snapshot.WeeklyResetsAt);

    public Brush StatusBrush => new SolidColorBrush(_status switch
    {
        ServiceStatus.Ok => Color.FromRgb(0x4A, 0xDE, 0x80),
        ServiceStatus.AuthExpired or ServiceStatus.NotLoggedIn => Color.FromRgb(0xF8, 0x71, 0x71),
        _ => Color.FromRgb(0x6B, 0x72, 0x80)
    });

    public string FooterText => _lastSuccessAt is null
        ? "fără date încă"
        : $"actualizat {FormatAge(DateTimeOffset.UtcNow - _lastSuccessAt.Value)}";

    public string SubscriptionText => _subscription ?? "";

    public string StatusMessage => _status switch
    {
        ServiceStatus.AuthExpired => "Sesiune expirată — rulează /login în Claude Code",
        ServiceStatus.NotLoggedIn => "Claude Code nu pare instalat / autentificat",
        ServiceStatus.FormatChanged => "Răspuns neașteptat de la server",
        _ => ""
    };

    public Visibility StatusMessageVisibility =>
        StatusMessage.Length == 0 ? Visibility.Collapsed : Visibility.Visible;

    public string TrayText => _snapshot is null
        ? "Claude Usage"
        : $"5h: {_snapshot.FiveHourPercent:0}% · Săpt.: {_snapshot.WeeklyPercent:0}%";

    public async Task RefreshAsync()
    {
        if (_fetching) return;
        _fetching = true;
        try
        {
            var result = await _service.GetUsageAsync();
            _status = result.Status;
            if (result.Snapshot is not null)
            {
                _snapshot = result.Snapshot;
                _lastSuccessAt = DateTimeOffset.UtcNow;
            }
            if (result.SubscriptionType is not null) _subscription = result.SubscriptionType;
        }
        finally
        {
            _fetching = false;
            RaiseAll();
        }
    }

    public void Tick() => RaiseAll();

    private void RaiseAll() =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));

    private static string FormatRelativeReset(DateTimeOffset resetsAt)
    {
        var left = resetsAt - DateTimeOffset.UtcNow;
        if (left <= TimeSpan.Zero) return "se resetează acum";
        return left.TotalHours >= 1
            ? $"se resetează în {(int)left.TotalHours}h {left.Minutes:00}m"
            : $"se resetează în {left.Minutes}m {left.Seconds:00}s";
    }

    private static string FormatAbsoluteReset(DateTimeOffset resetsAt)
    {
        var ro = CultureInfo.GetCultureInfo("ro-RO");
        return $"se resetează {resetsAt.ToLocalTime().ToString("dddd, HH:mm", ro)}";
    }

    private static string FormatAge(TimeSpan age) =>
        age.TotalSeconds < 90 ? $"acum {Math.Max(1, (int)age.TotalSeconds)}s" :
        age.TotalMinutes < 90 ? $"acum {(int)age.TotalMinutes} min" :
        $"acum {(int)age.TotalHours}h";
}
