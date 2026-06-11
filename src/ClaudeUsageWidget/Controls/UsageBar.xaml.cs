using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace ClaudeUsageWidget.Controls;

public partial class UsageBar : UserControl
{
    public static readonly DependencyProperty PercentProperty = DependencyProperty.Register(
        nameof(Percent), typeof(double), typeof(UsageBar),
        new PropertyMetadata(0.0, (d, _) => ((UsageBar)d).Render(animate: true)));

    public double Percent
    {
        get => (double)GetValue(PercentProperty);
        set => SetValue(PercentProperty, value);
    }

    public UsageBar()
    {
        InitializeComponent();
        SizeChanged += (_, _) => Render(animate: false);
    }

    private void Render(bool animate)
    {
        double pct = Math.Clamp(Percent, 0, 100);
        double target = ActualWidth * pct / 100.0;
        if (double.IsNaN(target) || target < 0) target = 0;
        Fill.Background = BrushFor(pct);

        if (animate && ActualWidth > 0)
        {
            var anim = new DoubleAnimation(target, TimeSpan.FromMilliseconds(400))
            { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } };
            Fill.BeginAnimation(WidthProperty, anim);
        }
        else
        {
            Fill.BeginAnimation(WidthProperty, null);
            Fill.Width = target;
        }
    }

    private static Brush BrushFor(double pct)
    {
        var (from, to) = pct switch
        {
            > 85 => ("#B91C1C", "#F87171"),
            > 60 => ("#B45309", "#FBBF24"),
            _ => ("#15803D", "#4ADE80")
        };
        var brush = new LinearGradientBrush(
            (Color)ColorConverter.ConvertFromString(from),
            (Color)ColorConverter.ConvertFromString(to),
            angle: 0);
        brush.Freeze();
        return brush;
    }
}
