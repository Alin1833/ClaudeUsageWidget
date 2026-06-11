using System.Text.Json;

namespace ClaudeUsageWidget.Core;

public sealed class AppSettings
{
    public double? WindowLeft { get; set; }
    public double? WindowTop { get; set; }
    public int RefreshIntervalSeconds { get; set; } = 60;
    public bool WidgetVisible { get; set; } = true;
}

public sealed class SettingsStore
{
    private readonly string _path;

    public AppSettings Current { get; private set; } = new();

    public SettingsStore(string path) => _path = path;

    public void Load()
    {
        try
        {
            if (File.Exists(_path))
                Current = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(_path)) ?? new AppSettings();
        }
        catch (JsonException) { Current = new AppSettings(); }
    }

    public void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        File.WriteAllText(_path, JsonSerializer.Serialize(Current,
            new JsonSerializerOptions { WriteIndented = true }));
    }
}
