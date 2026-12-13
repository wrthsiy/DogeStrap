using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using Svg;

namespace Bloxstrap.Utility;

internal static class CustomLauncherIcon
{
    private static readonly object Gate = new();
    private static (string Path, DateTime Modified, long Length) _key;
    private static byte[]? _cached;

    static CustomLauncherIcon()
    {
        SvgDocument.DisableDtdProcessing = true;
        SvgDocument.ResolveExternalImages = ExternalType.None;
        SvgDocument.ResolveExternalElements = ExternalType.None;
    }

    public static string Import(string source)
    {
        string extension = Path.GetExtension(source).ToLowerInvariant();
        if (extension is not (".ico" or ".png" or ".svg"))
            throw new NotSupportedException(extension);

        string destination = Path.Combine(Paths.Base, "LoadingIcon" + extension);
        string temporary = Path.Combine(Paths.Base, $"LoadingIcon-{Guid.NewGuid():N}{extension}");
        try
        {
            using (var input = File.OpenRead(source))
            using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write))
                input.CopyTo(output);
            // Validate the copy before replacing a working icon.
            Open(temporary).Dispose();
            File.Move(temporary, destination, true);

            lock (Gate)
                _cached = null;
            return destination;
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    public static void MigrateExisting()
    {
        string source = App.Settings.Prop.BootstrapperIconCustomLocation;
        if (string.IsNullOrWhiteSpace(source))
            return;

        try
        {
            string local = Path.Combine(Paths.Base, "LoadingIcon" + Path.GetExtension(source));
            if (string.Equals(source, local, StringComparison.OrdinalIgnoreCase) || !File.Exists(source))
                return;

            App.Settings.Prop.BootstrapperIconCustomLocation = Import(source);
            App.Settings.Save();
        }
        catch (Exception ex)
        {
            App.Logger.WriteException("CustomLauncherIcon::MigrateExisting", ex);
        }
    }

    public static Icon Open(string path)
    {
        var file = new FileInfo(path);
        if (file.Extension.Equals(".ico", StringComparison.OrdinalIgnoreCase))
            return new Icon(path);

        lock (Gate)
        {
            var key = (file.FullName, file.LastWriteTimeUtc, file.Length);
            if (_cached == null || _key != key)
            {
                using var source = file.Extension.ToLowerInvariant() switch
                {
                    ".png" => new Bitmap(path),
                    ".svg" => RenderSvg(path),
                    _ => throw new NotSupportedException(file.Extension)
                };
                _cached = EncodeIcon(source);
                _key = key;
            }

            using var stream = new MemoryStream(_cached, false);
            return new Icon(stream, 128, 128);
        }
    }

    private static Bitmap RenderSvg(string path)
    {
        using var input = File.OpenRead(path);
        var document = SvgDocument.Open<SvgDocument>(input);
        var size = document.GetDimensions();
        if (!(size.Width > 0 && size.Height > 0))
            throw new InvalidDataException("Invalid SVG dimensions");

        float scale = 256f / Math.Max(size.Width, size.Height);
        return document.Draw(Math.Max(1, (int)Math.Round(size.Width * scale)),
                             Math.Max(1, (int)Math.Round(size.Height * scale)));
    }

    // ICO stores a directory followed by transparent PNG frames.
    private static byte[] EncodeIcon(Bitmap source)
    {
        int[] sizes = [256, 128, 64, 48, 32, 16];
        using var output = new MemoryStream();
        using var writer = new BinaryWriter(output);
        writer.Write((ushort)0);
        writer.Write((ushort)1);
        writer.Write((ushort)sizes.Length);
        int offset = 6 + 16 * sizes.Length;
        foreach (int size in sizes)
        {
            using var frame = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            using (var graphics = Graphics.FromImage(frame))
            {
                float scale = (float)size / Math.Max(source.Width, source.Height);
                float w = source.Width * scale, h = source.Height * scale;
                graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                graphics.DrawImage(source, (size - w) / 2, (size - h) / 2, w, h);
            }

            using var png = new MemoryStream();
            frame.Save(png, ImageFormat.Png);
            writer.Write((byte)(size % 256));
            writer.Write((byte)(size % 256));
            writer.Write((ushort)0);
            writer.Write((ushort)1);
            writer.Write((ushort)32);
            writer.Write((int)png.Length);
            writer.Write(offset);
            long nextEntry = output.Position;
            output.Position = offset;
            png.WriteTo(output);
            offset += (int)png.Length;
            output.Position = nextEntry;
        }
        return output.ToArray();
    }
}
