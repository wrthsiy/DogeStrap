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


}

public sealed class OverlayLayout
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

    internal static OverlayLayout Current() =>
        new() { Anchor = Math.Clamp(App.Settings.Prop.SessionOverlayCorner, 0, 5) };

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
