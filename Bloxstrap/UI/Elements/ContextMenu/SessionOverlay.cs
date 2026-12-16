using System.ComponentModel;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Bloxstrap.UI.Elements.Controls;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.WindowsAndMessaging;

namespace Bloxstrap.UI.Elements.ContextMenu;

// Separate, non-activating window. All measurements come from the Windows desktop.
internal sealed class SessionOverlay : Window
{
    private readonly SessionBadge _badge = new();
    private readonly OverlayLayout _layout = OverlayLayout.Current();
    private TimeSpan? _previousCpu;
    private TimeSpan _previousSample;
    private Size _badgeSize;
    private DateTime _moveUntil;
    private Point? _drag;
    private (int X, int Y, int Width, int Height) _area;
    internal long PlaceId { get; set; }
    private readonly DispatcherTimer _timer = new(DispatcherPriority.Background);
    private readonly Stopwatch _session;
    private readonly int _pid;
    private Process? _player;
    private long _lastSecond = -1;
    private HWND _handle;
    private (int X, int Y)? _position;

    internal SessionOverlay(int pid, Stopwatch session)
    {
        _pid = pid;
        _session = session;
        _badge.Configure(_layout);
        Content = new Viewbox { Child = _badge, Stretch = Stretch.Uniform };
        MouseLeftButtonDown += (_, e) =>
        {
            if (CanMove && CaptureMouse())
                _drag = PointToScreen(e.GetPosition(this));
        };
        MouseMove += Drag;
        MouseLeftButtonUp += (_, _) => EndMove();
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = ShowActivated = Focusable = IsHitTestVisible = false;
        Topmost = true;
        WindowStartupLocation = WindowStartupLocation.Manual;
        _timer.Interval = TimeSpan.FromMilliseconds(250);
        _timer.Tick += Refresh;
        _timer.Start();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        _handle = (HWND)new WindowInteropHelper(this).Handle;
        const WINDOW_LONG_PTR_INDEX index = WINDOW_LONG_PTR_INDEX.GWL_EXSTYLE;
        const int transparent = 0x20, toolWindow = 0x80, noActivate = 0x08000000;
        PInvoke.SetWindowLong(_handle, index, PInvoke.GetWindowLong(_handle, index) | transparent | toolWindow | noActivate);
    }

    internal static (int X, int Y)? Position(int corner, int w, int h, int width, int height, int inset)
    {
        return Position(new OverlayLayout { Anchor = corner }, w, h, width, height, inset);
    }

    internal static (int X, int Y)? Position(OverlayLayout layout, int w, int h, int width, int height, int inset)
    {
        if (layout.Anchor == 6)
            inset = 0;
        int dx = w - width - 2 * inset, dy = h - height - 2 * inset;
        if (dx < 0 || dy < 0)
            return null;
        var (x, y) = layout.Location;
        return (inset + (int)Math.Round(dx * x), inset + (int)Math.Round(dy * y));
    }

    private bool CanMove => DateTime.UtcNow < _moveUntil;

    internal void BeginMove()
    {
        _moveUntil = DateTime.UtcNow.AddSeconds(20);
        SetInteractive(true);
    }

    private void EndMove()
    {
        _moveUntil = default;
        _drag = null;
        ReleaseMouseCapture();
        SetInteractive(false);
    }

    private void SetInteractive(bool interactive)
    {
        IsHitTestVisible = interactive;
        Cursor = interactive ? Cursors.SizeAll : null;
        if (_handle == HWND.Null)
            return;
        const WINDOW_LONG_PTR_INDEX index = WINDOW_LONG_PTR_INDEX.GWL_EXSTYLE;
        int style = PInvoke.GetWindowLong(_handle, index);
        const int transparent = 0x20;
        PInvoke.SetWindowLong(_handle, index, interactive ? style & ~transparent : style | transparent);
    }

    private void Drag(object sender, MouseEventArgs e)
    {
        if (_drag is not Point start || _position is not { } old || !IsMouseCaptured)
            return;
        var point = PointToScreen(e.GetPosition(this));
        _layout.Move((old.X + point.X - start.X - _area.X) / Math.Max(1, _area.Width),
                     (old.Y + point.Y - start.Y - _area.Y) / Math.Max(1, _area.Height));
        _drag = point;
        var next = (_area.X + (int)Math.Round(_layout.X * _area.Width),
                    _area.Y + (int)Math.Round(_layout.Y * _area.Height));
        MoveTo(next);
    }

    private bool MoveTo((int X, int Y) point)
    {
        if (_position == point)
            return true;
        if (!PInvoke.SetWindowPos(_handle, default, point.X, point.Y, 0, 0,
            SET_WINDOW_POS_FLAGS.SWP_NOSIZE | SET_WINDOW_POS_FLAGS.SWP_NOZORDER | SET_WINDOW_POS_FLAGS.SWP_NOACTIVATE))
            return false;
        _position = point;
        return true;
    }

    private void Sample()
    {
        var elapsed = _session.Elapsed;
        if ((long)elapsed.TotalSeconds == _lastSecond)
            return;
        long? bytes = null;
        int? cpu = null;
        try
        {
            _player ??= Process.GetProcessById(_pid);
            _player.Refresh();
            bytes = _player.WorkingSet64;
            var current = _player.TotalProcessorTime;
            if (_previousCpu.HasValue && elapsed > _previousSample)
                cpu = Math.Clamp((int)Math.Round(100 * (current - _previousCpu.Value).TotalSeconds
                    / (elapsed - _previousSample).TotalSeconds / Environment.ProcessorCount), 0, 100);
            _previousCpu = current;
            _previousSample = elapsed;
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or ArgumentException)
        {
            // Limited process access should not hide the clock and other widgets.
        }
        _badge.Update(new(elapsed, bytes, cpu, DateTime.Now, PlaceId));
        _badge.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        _badgeSize = _badge.DesiredSize;
        _lastSecond = (long)elapsed.TotalSeconds;
    }

    private unsafe bool IsPlayerWindow(HWND window)
    {
        uint pid = 0;
        return window != HWND.Null && PInvoke.GetWindowThreadProcessId(window, &pid) != 0 && pid == _pid;
    }

    private void Refresh(object? sender, EventArgs e)
    {
        try
        {
            if (IsHitTestVisible && !CanMove)
                EndMove();
            // The active Player window may differ from Process.MainWindowHandle.
            var target = PInvoke.GetForegroundWindow();
            if (!IsPlayerWindow(target) || PInvoke.IsIconic(target) || !PInvoke.GetClientRect(target, out var client))
            {
                Conceal();
                return;
            }

            if (_handle == HWND.Null)
            {
                new WindowInteropHelper(this).EnsureHandle();
                SetInteractive(CanMove);
            }
            Sample();
            var dpi = VisualTreeHelper.GetDpi(this);
            int inset = (int)Math.Round(16 * dpi.DpiScaleX);
            double fit = Math.Min(1, Math.Min((client.right - 2 * inset) / (_badgeSize.Width * dpi.DpiScaleX),
                                              (client.bottom - 2 * inset) / (_badgeSize.Height * dpi.DpiScaleY)));
            if (fit < .35 || _badgeSize.IsEmpty)
            {
                Conceal();
                return;
            }
            Width = _badgeSize.Width * fit;
            Height = _badgeSize.Height * fit;
            int width = (int)Math.Ceiling(Width * dpi.DpiScaleX);
            int height = (int)Math.Ceiling(Height * dpi.DpiScaleY);
            var offset = Position(_layout, client.right, client.bottom, width, height, inset);
            var origin = new System.Drawing.Point();
            if (offset == null || !PInvoke.ClientToScreen(target, ref origin)
                || !MoveTo((origin.X + offset.Value.X, origin.Y + offset.Value.Y)))
            {
                Conceal();
                return;
            }
            _area = (origin.X, origin.Y, client.right - width, client.bottom - height);
            if (!IsVisible)
                Show();
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or ArgumentException)
        {
            Conceal();
            _timer.Stop();
            App.Logger.WriteException(nameof(SessionOverlay), ex);
        }
    }

    private void Conceal()
    {
        if (IsVisible)
            Hide();
        _position = null;
    }

    protected override void OnClosed(EventArgs e)
    {
        _timer.Stop();
        _timer.Tick -= Refresh;
        _player?.Dispose();
        base.OnClosed(e);
    }
}
