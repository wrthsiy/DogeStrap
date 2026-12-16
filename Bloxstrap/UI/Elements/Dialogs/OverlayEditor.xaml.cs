using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;

namespace Bloxstrap.UI.Elements.Dialogs;

public partial class OverlayEditor
{
    private OverlayLayout _layout = OverlayLayout.Current();
    private bool _sync;
    private Point? _drag;

    public OverlayEditor()
    {
        InitializeComponent();
        Anchor.ItemsSource = new[] { Strings.UpperLeft, Strings.UpperRight, Strings.LowerLeft, Strings.LowerRight,
            Strings.OverlayTop, Strings.OverlayBottom, Strings.OverlayFree };
        Columns.ItemsSource = Enumerable.Range(1, 6);
        Kinds.ItemsSource = OverlayWidget.Kinds.Select(Label).ToList();
        Kinds.SelectedIndex = Array.IndexOf(OverlayWidget.Kinds, "CPU");
        Anchor.SelectionChanged += (_, _) =>
        {
            if (_sync) return;
            _layout.Anchor = Anchor.SelectedIndex;
            Draw();
        };
        Columns.SelectionChanged += (_, _) =>
        {
            if (_sync) return;
            _layout.Columns = Columns.SelectedIndex + 1;
            Draw();
        };
        Scale.ValueChanged += (_, _) => { if (!_sync) { _layout.Scale = (int)Scale.Value; Draw(); } };
        Alpha.ValueChanged += (_, _) => { if (!_sync) { _layout.Opacity = (int)Alpha.Value; Draw(); } };
        LoadLayout(_layout);
    }

    private static string Label(string kind) => kind switch
    {
        "Text" => Strings.OverlayCustom, "Image" => Strings.OverlayImage, "Place" => "Place ID",
        "Clock" => Strings.OverlayClock, "Session" => Strings.OverlaySession, "Date" => Strings.OverlayDate,
        _ => kind
    };

    private void LoadLayout(OverlayLayout layout)
    {
        _layout = layout;
        _sync = true;
        Anchor.SelectedIndex = layout.Anchor;
        Scale.Value = layout.Scale;
        Alpha.Value = layout.Opacity;
        Columns.SelectedIndex = layout.Columns - 1;
        _sync = false;
        UpdateList(0);
    }

    private void UpdateList(int index)
    {
        Widgets.Items.Clear();
        foreach (var widget in _layout.Widgets)
        {
            var row = new DockPanel { Margin = new Thickness(3, 4, 3, 4) };
            var value = new TextBlock { Opacity = .72, FontFamily = new System.Windows.Media.FontFamily("Consolas") };
            DockPanel.SetDock(value, Dock.Right);
            row.Children.Add(value);
            row.Children.Add(new TextBlock { Text = Label(widget.Kind) });
            Widgets.Items.Add(row);
        }
        Count.Text = $"{Widgets.Items.Count} / 12";
        Widgets.SelectedIndex = index;
        AddButton.IsEnabled = Widgets.Items.Count < 12;
        RemoveButton.IsEnabled = Widgets.Items.Count > 1;
        Draw();
    }

    private void Draw()
    {
        PreviewBadge.Configure(_layout);
        PaintSwatch(Ink, _layout.Color);
        PaintSwatch(Paper, _layout.Background);
        for (int i = 0; i < Widgets.Items.Count; i++)
        {
            var row = (DockPanel)Widgets.Items[i];
            var value = OverlaySample.Example.Format(_layout.Widgets[i].Template);
            ((TextBlock)row.Children[0]).Text = value.Length <= 14 ? value : value[..13] + "…";
        }
        PlacePreview();
    }

    private static void PaintSwatch(Button button, string hex)
    {
        var color = (Color)ColorConverter.ConvertFromString(hex);
        button.Background = new SolidColorBrush(color);
        button.Foreground = color.R * .299 + color.G * .587 + color.B * .114 > 150 ? Brushes.Black : Brushes.White;
        button.Content = hex;
    }

    private void ResizePreview(object sender, SizeChangedEventArgs e) => PlacePreview();

    private void PlacePreview()
    {
        if (Stage.ActualWidth < 1 || Stage.ActualHeight < 1)
            return;
        PreviewBadge.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var size = PreviewBadge.DesiredSize;
        double scale = Math.Min(.86, Math.Min(Stage.ActualWidth * .90 / size.Width, Stage.ActualHeight * .85 / size.Height));
        Handle.Width = size.Width * scale;
        Handle.Height = size.Height * scale;
        var (x, y) = _layout.Location;
        Canvas.SetLeft(Handle, (Stage.ActualWidth - Handle.Width) * x);
        Canvas.SetTop(Handle, (Stage.ActualHeight - Handle.Height) * y);
    }

    private void BeginDrag(object sender, MouseButtonEventArgs e)
    {
        _drag = e.GetPosition(Handle);
        Handle.CaptureMouse();
    }

    private void Drag(object sender, MouseEventArgs e)
    {
        if (_drag is not Point grip || !Handle.IsMouseCaptured)
            return;
        var cursor = e.GetPosition(Stage);
        _layout.Move((cursor.X - grip.X) / Math.Max(1, Stage.ActualWidth - Handle.Width),
                     (cursor.Y - grip.Y) / Math.Max(1, Stage.ActualHeight - Handle.Height));
        Anchor.SelectedIndex = 6;
        PlacePreview();
    }

    private void EndDrag(object sender, MouseButtonEventArgs e)
    {
        _drag = null;
        Handle.ReleaseMouseCapture();
    }

    private void SelectWidget(object sender, SelectionChangedEventArgs e)
    {
        int i = Widgets.SelectedIndex;
        if (i < 0) return;
        var widget = _layout.Widgets[i];
        Up.IsEnabled = i > 0;
        Down.IsEnabled = i < Widgets.Items.Count - 1;
        _sync = true;
        Formula.IsEnabled = widget.Kind == "Text";
        Formula.Text = widget.Template;
        _sync = false;
    }

    private void EditText(object sender, TextChangedEventArgs e)
    {
        int i = Widgets.SelectedIndex;
        if (_sync || i < 0 || _layout.Widgets[i].Kind != "Text")
            return;
        _layout.Widgets[i] = new("Text", Formula.Text);
        Draw();
    }

    private void Add(object sender, RoutedEventArgs e)
    {
        if (Kinds.SelectedIndex < 0 || _layout.Widgets.Count >= 12) return;
        string kind = OverlayWidget.Kinds[Kinds.SelectedIndex];
        OverlayWidget widget = new(kind, kind == "Text" ? "DogeStrap · {clock}" : null);
        if (kind == "Image")
        {
            var picker = new OpenFileDialog { Filter = "PNG, JPEG, BMP|*.png;*.jpg;*.jpeg;*.bmp" };
            if (picker.ShowDialog(this) != true) return;
            try { widget = OverlayWidget.FromImage(picker.FileName); }
            catch (Exception ex) { Error(ex); return; }
        }
        _layout.Widgets.Add(widget);
        UpdateList(_layout.Widgets.Count - 1);
        Widgets.ScrollIntoView(Widgets.SelectedItem);
        if (kind == "Text") { Formula.Focus(); Formula.SelectAll(); }
    }

    private void Remove(object sender, RoutedEventArgs e)
    {
        int i = Widgets.SelectedIndex;
        if (i < 0 || _layout.Widgets.Count <= 1) return;
        _layout.Widgets.RemoveAt(i);
        UpdateList(Math.Min(i, _layout.Widgets.Count - 1));
    }

    private void Reorder(object sender, RoutedEventArgs e)
    {
        int i = Widgets.SelectedIndex;
        int j = i + (sender == Up ? -1 : 1);
        var items = _layout.Widgets;
        if (i < 0 || j < 0 || j >= items.Count) return;
        (items[j], items[i]) = (items[i], items[j]);
        UpdateList(j);
        Widgets.ScrollIntoView(Widgets.SelectedItem);
    }

    private void PickColor(object sender, RoutedEventArgs e)
    {
        using var picker = new System.Windows.Forms.ColorDialog
        {
            Color = System.Drawing.ColorTranslator.FromHtml(sender == Ink ? _layout.Color : _layout.Background),
            FullOpen = true
        };
        if (picker.ShowDialog() != System.Windows.Forms.DialogResult.OK) return;
        var color = $"#{picker.Color.R:X2}{picker.Color.G:X2}{picker.Color.B:X2}";
        if (sender == Ink) _layout.Color = color;
        else _layout.Background = color;
        Draw();
    }

    private void Error(Exception ex)
    {
        App.Logger.WriteException("OverlayEditor", ex);
        Frontend.ShowMessageBox(Strings.OverlayConfigError, MessageBoxImage.Warning);
    }

    private void Reset(object sender, RoutedEventArgs e) => LoadLayout(new());

    private void Apply(object sender, RoutedEventArgs e)
    {
        try { _layout.Validate(); }
        catch (Exception ex) { Error(ex); return; }
        App.Settings.Prop.Overlay = _layout;
        App.Settings.Prop.SessionOverlayCorner = _layout.Anchor;
        DialogResult = true;
    }
}
