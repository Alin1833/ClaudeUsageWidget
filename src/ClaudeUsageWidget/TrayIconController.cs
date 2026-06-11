using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using ClaudeUsageWidget.Core;

namespace ClaudeUsageWidget;

public sealed class TrayIconController : IDisposable
{
    private readonly NotifyIcon _icon;
    private readonly MainWindow _window;
    private readonly SettingsStore _settings;

    public TrayIconController(MainViewModel vm, MainWindow window, SettingsStore settings, Action exit)
    {
        _window = window;
        _settings = settings;
        _icon = new NotifyIcon { Icon = CreateIcon(), Visible = true, Text = "Claude Usage" };

        var menu = new ContextMenuStrip();
        menu.Items.Add("Arată/Ascunde widget", null, (_, _) => ToggleWindow());
        menu.Items.Add("Refresh acum", null, async (_, _) => await vm.RefreshAsync());

        var interval = new ToolStripMenuItem("Interval refresh");
        foreach (var s in new[] { 30, 60, 120, 300 })
        {
            var item = new ToolStripMenuItem(s < 60 ? $"{s} secunde" : $"{s / 60} minute")
            { Checked = settings.Current.RefreshIntervalSeconds == s };
            item.Click += (_, _) =>
            {
                settings.Current.RefreshIntervalSeconds = s;
                settings.Save();
                ((App)System.Windows.Application.Current).SetRefreshInterval(s);
                foreach (ToolStripMenuItem other in interval.DropDownItems)
                    other.Checked = other == item;
            };
            interval.DropDownItems.Add(item);
        }
        menu.Items.Add(interval);

        var startup = new ToolStripMenuItem("Pornire cu Windows") { Checked = StartupRegistration.IsEnabled() };
        startup.Click += (_, _) =>
        {
            var enable = !StartupRegistration.IsEnabled();
            StartupRegistration.SetEnabled(enable);
            startup.Checked = enable;
        };
        menu.Items.Add(startup);

        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Ieșire", null, (_, _) => exit());

        _icon.ContextMenuStrip = menu;
        _icon.DoubleClick += (_, _) => ToggleWindow();

        vm.PropertyChanged += (_, _) =>
        {
            var text = vm.TrayText;
            _icon.Text = text.Length <= 63 ? text : text[..63];
        };
    }

    private void ToggleWindow()
    {
        if (_window.IsVisible) _window.Hide();
        else { _window.Show(); _window.Activate(); }
        _settings.Current.WidgetVisible = _window.IsVisible;
        _settings.Save();
    }

    private static Icon CreateIcon()
    {
        using var bmp = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using var brush = new SolidBrush(Color.FromArgb(0xD9, 0x77, 0x57));
            g.FillEllipse(brush, 3, 3, 26, 26);
        }
        return Icon.FromHandle(bmp.GetHicon());
    }

    public void Dispose()
    {
        _icon.Visible = false;
        _icon.Dispose();
    }
}
