using ClaudeUsageWidget.Core;

namespace ClaudeUsageWidget.Tests;

public sealed class SettingsStoreTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), $"cuw-{Guid.NewGuid():N}");
    private string SettingsPath => Path.Combine(_dir, "settings.json");

    public void Dispose() { if (Directory.Exists(_dir)) Directory.Delete(_dir, recursive: true); }

    [Fact]
    public void Load_MissingFile_GivesDefaults()
    {
        var store = new SettingsStore(SettingsPath);
        store.Load();
        Assert.Equal(60, store.Current.RefreshIntervalSeconds);
        Assert.True(store.Current.WidgetVisible);
        Assert.Null(store.Current.WindowLeft);
    }

    [Fact]
    public void SaveThenLoad_RoundTrips()
    {
        var store = new SettingsStore(SettingsPath);
        store.Load();
        store.Current.WindowLeft = 100.5;
        store.Current.WindowTop = 200.25;
        store.Current.RefreshIntervalSeconds = 120;
        store.Current.WidgetVisible = false;
        store.Save();

        var reloaded = new SettingsStore(SettingsPath);
        reloaded.Load();
        Assert.Equal(100.5, reloaded.Current.WindowLeft);
        Assert.Equal(200.25, reloaded.Current.WindowTop);
        Assert.Equal(120, reloaded.Current.RefreshIntervalSeconds);
        Assert.False(reloaded.Current.WidgetVisible);
    }

    [Fact]
    public void Load_CorruptFile_FallsBackToDefaults()
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(SettingsPath, "{broken");
        var store = new SettingsStore(SettingsPath);
        store.Load();
        Assert.Equal(60, store.Current.RefreshIntervalSeconds);
    }
}
