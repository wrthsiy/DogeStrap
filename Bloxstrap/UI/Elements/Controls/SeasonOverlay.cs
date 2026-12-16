using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace Bloxstrap.UI.Elements.Controls;

public sealed class SeasonOverlay : FrameworkElement
{
    public static readonly DependencyProperty SeasonProperty = DependencyProperty.Register(
        nameof(Season), typeof(string), typeof(SeasonOverlay),
        new FrameworkPropertyMetadata("", FrameworkPropertyMetadataOptions.AffectsRender,
            (sender, _) => ((SeasonOverlay)sender).UpdateTimer()));

    public string Season
    {
        get => (string)GetValue(SeasonProperty);
        set => SetValue(SeasonProperty, value);
    }

    private readonly DispatcherTimer _timer = new(DispatcherPriority.Background);
    private readonly Stopwatch _clock = new();
    private Window? _window;

    private static readonly Brush Snow = Frozen(new SolidColorBrush(Color.FromArgb(207, 246, 252, 255)));
    private static readonly Brush Petal = Frozen(new SolidColorBrush(Color.FromArgb(220, 255, 184, 205)));
    private static readonly Brush Glow = Frozen(new RadialGradientBrush(
        Color.FromArgb(155, 255, 237, 103), Color.FromArgb(0, 255, 198, 65)));
    private static readonly Brush Ink = Frozen(new SolidColorBrush(Color.FromArgb(210, 21, 9, 33)));
    private static readonly Geometry Bat = Frozen(Geometry.Parse(
        "M0,3 Q-2,-1 -5,1 Q-6,-3 -11,-3 Q-6,-6 -2,-2 L-1,-4 L0,-2 L1,-4 L2,-2 Q6,-6 11,-3 Q6,-3 5,1 Q2,-1 0,3 Z"));

    private static T Frozen<T>(T item) where T : Freezable
    {
        item.Freeze();
        return item;
    }

    public SeasonOverlay()
    {
        IsHitTestVisible = false;
        ClipToBounds = true;
        _timer.Interval = TimeSpan.FromMilliseconds(40);
        _timer.Tick += (_, _) => InvalidateVisual();
        Loaded += (_, _) =>
        {
            _window = Window.GetWindow(this);
            if (_window != null)
                _window.StateChanged += StateChanged;
            SystemParameters.StaticPropertyChanged += MotionChanged;
            UpdateTimer();
        };
        Unloaded += (_, _) =>
        {
            if (_window != null)
                _window.StateChanged -= StateChanged;
            SystemParameters.StaticPropertyChanged -= MotionChanged;
            _window = null;
            UpdateTimer();
        };
        IsVisibleChanged += (_, _) => UpdateTimer();
    }

    private void StateChanged(object? sender, EventArgs args) => UpdateTimer();

    private void MotionChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(SystemParameters.ClientAreaAnimation))
            UpdateTimer();
    }

    private void UpdateTimer()
    {
        bool run = _window != null && _window.WindowState != System.Windows.WindowState.Minimized && IsVisible
            && SystemParameters.ClientAreaAnimation && !string.IsNullOrEmpty(Season);
        _timer.IsEnabled = run;
        if (run)
            _clock.Start();
        else
            _clock.Stop();
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        if (!_timer.IsEnabled || ActualWidth < 1 || ActualHeight < 1)
            return;

        double time = _clock.Elapsed.TotalSeconds;
        double w = ActualWidth + 48, h = ActualHeight + 32;
        string season = Season;
        int density = Math.Clamp((int)(w * h / 4000), 30, 140);
        density = density * Math.Clamp(App.Settings.Prop.EffectDensity, 50, 150) / 100;
        int count = season switch
        {
            "Halloween" => density / 6,
            "Summer" => density / 2,
            "Spring" => density / 2,
            _ => density
        };

        for (int i = 0; i < count; i++)
        {
            double phase = i * 2.39996;
            double depth = (i * 0.754877 + 0.46) % 1;
            double x = (i * 0.618034 % 1) * w;
            double y = (i * 0.414214 % 1) * h;
            double wave = Math.Sin(time * 1.4 + phase);
            switch (season)
            {
                case "NewYear":
                    double r = 0.8 + 1.6 * depth;
                    dc.DrawEllipse(Snow, null, new Point(x + 12 * wave - 24,
                        (y + time * (16 + depth * 32)) % h - 16), r, r);
                    break;
                case "Spring":
                    var center = new Point((x + time * 19 + 15 * wave) % w - 24,
                        (y + time * (18 + depth * 23)) % h - 16);
                    dc.PushTransform(new RotateTransform(phase * 30 + 65 * wave, center.X, center.Y));
                    dc.DrawEllipse(Petal, null, center, 3 + depth * 2, 0.7 + Math.Abs(wave) * 1.6);
                    dc.Pop();
                    break;
                case "Summer":
                    var light = new Point(x - 24 + 13 * wave, y - 16 + 12 * Math.Sin(phase + time * .7));
                    dc.PushOpacity(.55 + .45 * wave);
                    dc.DrawEllipse(Glow, null, light, 10, 10);
                    dc.DrawEllipse(Brushes.LemonChiffon, null, light, 1.6, 1.6);
                    dc.Pop();
                    break;
                case "Halloween":
                    double scale = .55 + depth * .65;
                    dc.PushTransform(new TranslateTransform((x + time * (33 + depth * 37)) % w - 24,
                        y * .65 + wave * 13));
                    dc.PushTransform(new ScaleTransform(scale, scale * (.6 + .55 * Math.Sin(phase + time * 9))));
                    dc.DrawGeometry(Ink, null, Bat);
                    dc.Pop();
                    dc.Pop();
                    break;
            }
        }
    }
}
