using System.Windows.Media.Imaging;

namespace Bloxstrap.UI;

internal static class LoadingBackground
{
    internal static string DefaultPath => Path.Combine(Paths.Base, "LoadingBackground.png");

    // Decode immediately so the editor can replace a photo while a preview is open.
    internal static BitmapImage Load(string path)
    {
        using var stream = File.OpenRead(path);
        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.StreamSource = stream;
        image.EndInit();
        image.Freeze();
        return image;
    }

    internal static BitmapImage? TryLoad(string path)
    {
        if (!File.Exists(path))
            return null;
        try { return Load(path); }
        catch (Exception ex)
        {
            App.Logger.WriteException("LoadingBackground", ex);
            return null;
        }
    }

    internal static void Import(string source, string destination)
    {
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(Load(source)));
        string temp = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var output = File.Create(temp))
                encoder.Save(output);
            File.Move(temp, destination, true);
        }
        finally
        {
            File.Delete(temp);
        }
    }
}
