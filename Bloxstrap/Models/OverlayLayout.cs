using System.Buffers.Binary;
using System.Windows.Media.Imaging;

namespace Bloxstrap.Models;

public sealed record OverlayWidget(string Kind, string? Text = null, byte[]? Png = null)
{
    internal static readonly string[] Kinds = ["Session", "RAM", "Clock", "CPU", "Date", "Place", "Text", "Image"];
    internal string Template => Kind switch
    {
        "Session" => "{time}", "RAM" => "{ram}", "Clock" => "{clock}",
        "CPU" => "CPU {cpu}%", "Date" => "{date}", "Place" => "#{place}", "Text" => Text ?? "", _ => ""
    };

    internal BitmapImage Decode()
    {
        if (Png is not { Length: >= 33 and <= 65536 } ||
            BinaryPrimitives.ReadUInt64BigEndian(Png) != 0x89504e470d0a1a0aUL ||
            BinaryPrimitives.ReadUInt32BigEndian(Png.AsSpan(16)) is 0 or > 256 ||
            BinaryPrimitives.ReadUInt32BigEndian(Png.AsSpan(20)) is 0 or > 256)
            throw new InvalidDataException();
        using var stream = new MemoryStream(Png);
        return Load(stream);
    }

    private static BitmapImage Load(Stream stream)
    {
        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.StreamSource = stream;
        image.EndInit();
        image.Freeze();
        return image;
    }

    internal static OverlayWidget FromImage(string path)
    {
        using var file = File.OpenRead(path);
        if (file.Length > 12 * 1024 * 1024)
            throw new InvalidDataException();
        var frame = BitmapFrame.Create(file, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
        if (frame.PixelWidth is < 1 or > 8192 || frame.PixelHeight is < 1 or > 8192)
            throw new InvalidDataException();
        double scale = Math.Min(1, 112d / Math.Max(frame.PixelWidth, frame.PixelHeight));
        var bitmap = new TransformedBitmap(frame, new System.Windows.Media.ScaleTransform(scale, scale));
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var output = new MemoryStream();
        encoder.Save(output);
        var result = new OverlayWidget("Image", Png: output.ToArray());
        result.Decode();
        return result;
    }
}

public sealed class OverlayLayout : IJsonOnDeserialized
{
    public int Version { get; set; } = 1;
    public int Anchor { get; set; } = 1;
    public double X { get; set; } = .5;
    public double Y { get; set; } = .5;
    public int Scale { get; set; } = 100;
    public int Opacity { get; set; } = 90;
    public string Color { get; set; } = "#F1F6FF";
    public string Background { get; set; } = "#111421";
    public int Columns { get; set; } = 4;
    public List<OverlayWidget> Widgets { get; set; } =
        [new("Session"), new("RAM"), new("Clock"), new("CPU")];

    void IJsonOnDeserialized.OnDeserialized()
    {
        // Older settings and shared layouts may still contain the retired widget.
        if (Version == 1 && Widgets is { Count: >= 1 and <= 12 }
            && Widgets.RemoveAll(widget => widget?.Kind == "FPS") > 0 && Widgets.Count == 0)
            Widgets.Add(new("Session"));
    }

    internal static bool IsColor(string? hex) => Regex.IsMatch(hex ?? "", @"\A#[a-fA-F0-9]{6}\z");

    internal void Validate()
    {
        if (Version != 1 || Anchor is < 0 or > 6 || !(X >= 0 && X <= 1 && Y >= 0 && Y <= 1)
            || Scale is < 60 or > 180 || Opacity is < 0 or > 100 || Columns is < 1 or > 6
            || !IsColor(Color) || !IsColor(Background) || Widgets is not { Count: >= 1 and <= 12 })
            throw new InvalidDataException();
        foreach (var widget in Widgets)
        {
            if (widget == null || !OverlayWidget.Kinds.Contains(widget.Kind)
                || widget.Text is { Length: > 160 } || widget.Text?.Any(char.IsControl) == true
                || (widget.Kind == "Text" && string.IsNullOrWhiteSpace(widget.Text))
                || (widget.Kind != "Image" && widget.Png != null))
                throw new InvalidDataException();
            if (widget.Kind == "Image")
                widget.Decode();
        }
    }

    internal static OverlayLayout Current()
    {
        if (App.Settings.Prop.Overlay is { } layout)
        {
            try
            {
                layout.Validate();
                return layout.Copy();
            }
            catch (Exception ex) { App.Logger.WriteException("OverlayLayout", ex); }
        }
        return new() { Anchor = Math.Clamp(App.Settings.Prop.SessionOverlayCorner, 0, 5) };
    }

    private OverlayLayout Copy()
    {
        var copy = (OverlayLayout)MemberwiseClone();
        copy.Widgets = [.. Widgets];
        return copy;
    }

    internal (double X, double Y) Location => Anchor switch
    {
        0 => (0, 0), 2 => (0, 1), 3 => (1, 1), 4 => (.5, 0),
        5 => (.5, 1), 6 => (X, Y), _ => (1, 0)
    };

    internal void Move(double x, double y)
    {
        Anchor = 6;
        X = Math.Clamp(x, 0, 1);
        Y = Math.Clamp(y, 0, 1);
    }
}
