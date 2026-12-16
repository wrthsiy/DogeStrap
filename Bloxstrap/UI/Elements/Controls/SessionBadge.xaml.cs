using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Bloxstrap.UI.Elements.Controls;

public partial class SessionBadge
{
    private readonly List<(TextBlock Label, string Template)> _labels = [];

    public SessionBadge()
    {
        InitializeComponent();
        Configure(new OverlayLayout());
    }

    internal static string FormatTime(TimeSpan time) =>
        $"{(int)time.TotalHours:00}:{time.Minutes:00}:{time.Seconds:00}";

    internal void Configure(OverlayLayout layout)
    {
        Rows.Children.Clear();
        _labels.Clear();
        var text = new SolidColorBrush((Color)ColorConverter.ConvertFromString(layout.Color));
        Frame.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(layout.Background))
            { Opacity = layout.Opacity / 100d };
        Frame.BorderThickness = new Thickness(layout.Opacity == 0 ? 0 : 1);
        LayoutTransform = new ScaleTransform(layout.Scale / 100d, layout.Scale / 100d);
        foreach (var group in layout.Widgets.Chunk(layout.Columns))
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
            Rows.Children.Add(row);
            foreach (var widget in group)
            {
                if (row.Children.Count > 0)
                    row.Children.Add(new Border { Width = 1, Height = 16, Background = text, Opacity = .22 });

                var cell = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(9, 5, 9, 5) };
                row.Children.Add(cell);
                if (widget.Kind is "Session" or "RAM" or "Image")
                {
                    string name = widget.Kind == "Session" ? "clock" : "memory-stick";
                    var icon = new Image
                    {
                        Height = 24, MaxWidth = 90, Stretch = Stretch.Uniform,
                        Source = widget.Kind == "Image" ? widget.Decode() :
                            new BitmapImage(new Uri($"pack://application:,,,/DogeStrap;component/Resources/TheSVG/{name}.png"))
                    };
                    RenderOptions.SetBitmapScalingMode(icon, BitmapScalingMode.HighQuality);
                    cell.Children.Add(icon);
                    if (widget.Kind == "Image")
                        continue;
                    icon.Margin = new Thickness(0, 0, 6, 0);
                }

                var label = new TextBlock
                {
                    FontFamily = new System.Windows.Media.FontFamily(widget.Kind == "Text" ? "Segoe UI" : "Consolas"),
                    FontSize = 15, Foreground = text, VerticalAlignment = VerticalAlignment.Center,
                    MaxWidth = 330, TextTrimming = TextTrimming.CharacterEllipsis,
                    MinWidth = widget.Kind switch { "RAM" => 65, "CPU" => 65, _ => 0 }
                };
                cell.Children.Add(label);
                _labels.Add((label, widget.Template));
            }
        }
        Update(OverlaySample.Example);
    }

    internal void Update(OverlaySample sample)
    {
        foreach (var (label, template) in _labels)
            label.Text = sample.Format(template);
    }
}
