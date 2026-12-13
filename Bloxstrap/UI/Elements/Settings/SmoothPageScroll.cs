using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Wpf.Ui.Controls;

namespace Bloxstrap.UI.Elements.Settings;

internal sealed class SmoothPageScroll
{
    private ScrollViewer? _viewer;
    private double _start;
    private double _target;
    private long _started;
    private const double DurationMs = 235;
    private double _initialSlope;
    private double _slope;

    public static void Attach(Frame frame)
    {
        var scroll = new SmoothPageScroll();
        frame.PreviewMouseWheel += scroll.OnWheel;
        frame.PreviewMouseDown += (_, _) => scroll.Stop();
        frame.PreviewKeyDown += (_, _) => scroll.Stop();
        frame.Navigated += (_, _) => scroll.Stop();
        frame.Unloaded += (_, _) => scroll.Stop();
    }

    private void OnWheel(object sender, MouseWheelEventArgs e)
    {
        if (((Frame)sender).Content is not UiPage { Scrollable: true, ScrollHost: { } page }
            || page.ScrollableHeight <= 0 || Keyboard.Modifiers != ModifierKeys.None)
            return;

        // A list that fits its viewport should pass the wheel through to the page.
        DependencyObject? node = e.OriginalSource as DependencyObject;
        while (node is Visual && node != page)
        {
            if (node is ScrollViewer inner && inner.ScrollableHeight > 0 &&
                (e.Delta < 0 ? inner.VerticalOffset < inner.ScrollableHeight : inner.VerticalOffset > 0))
                return;
            node = VisualTreeHelper.GetParent(node);
        }

        e.Handled = true;
        int lines = SystemParameters.WheelScrollLines;
        if (lines == 0 || e.Delta == 0)
            return;

        double step = lines < 0 ? page.ViewportHeight : Math.Min(page.ViewportHeight, lines * 20d);
        double delta = -e.Delta / 120d * step;
        _start = page.VerticalOffset;
        bool continuing = _viewer == page && Math.Sign(_target - _start) == Math.Sign(delta);
        _target = Math.Clamp((continuing ? _target : _start) + delta, 0, page.ScrollableHeight);
        // Carry momentum across wheel ticks, keeping the curve monotone near the edges.
        double limit = 3 * Math.Abs(_target - _start);
        _initialSlope = continuing ? Math.Clamp(_slope, -limit, limit) : 0;
        _slope = _initialSlope;
        Stop();
        if (!SystemParameters.ClientAreaAnimation || _start == _target)
        {
            page.ScrollToVerticalOffset(_target);
            return;
        }

        _viewer = page;
        _started = Stopwatch.GetTimestamp();
        CompositionTarget.Rendering += Render;
    }

    private void Render(object? sender, EventArgs e)
    {
        if (_viewer is not { IsLoaded: true } viewer)
        {
            Stop();
            return;
        }

        double t = Math.Min(1, Stopwatch.GetElapsedTime(_started).TotalMilliseconds / DurationMs);
        double remaining = 1 - t;
        double distance = _target - _start;
        double offset = distance * t * t * (3 - 2 * t) + _initialSlope * t * remaining * remaining;
        _slope = remaining * (6 * distance * t + _initialSlope * (1 - 3 * t));
        viewer.ScrollToVerticalOffset(_start + offset);
        if (t >= 1)
            Stop();
    }

    private void Stop()
    {
        CompositionTarget.Rendering -= Render;
        _viewer = null;
    }
}
