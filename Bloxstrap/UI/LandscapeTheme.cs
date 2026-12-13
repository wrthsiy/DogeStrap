using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Bloxstrap.UI;

internal static class LandscapeTheme
{
    internal record Option(string Id, string Name, string Button, string Highlight)
    {
        public BitmapImage Image { get; } = new(new Uri($"pack://application:,,,/Resources/Landscapes/{Id}.png"));
    }

    public static readonly Option[] Options =
    {
        new("Sunset", Strings.Sunset, "#A53E21", "#FFC786"),
        new("Aurora", Strings.Aurora, "#176363", "#72E5CC"),
        new("Sakura", Strings.Sakura, "#933555", "#FFADCA"),
        new("Peaks", Strings.Peaks, "#285894", "#93CAFF")
    };

    public static Option Current => Options.FirstOrDefault(x => x.Id == App.Settings.Prop.Landscape) ?? Options[0];

    private static string CustomPath => Path.Combine(Paths.Base, "AppBackground.png");
    private static BitmapImage? _customImage;
    public static BitmapImage? CustomImage => _customImage ??= LoadingBackground.TryLoad(CustomPath);
    public static BitmapImage? ActivePhoto => App.Settings.Prop.UseCustomAppBackground ? CustomImage : null;

    public static void ImportPhoto(string source)
    {
        LoadingBackground.Import(source, CustomPath);
        _customImage = null;
    }

    public static void Apply()
    {
        var resources = Application.Current.Resources;
        var option = Current;
        bool dark = App.Settings.Prop.Theme.GetFinal() == Theme.Dark;
        var photo = ActivePhoto;
        resources["LandscapeImage"] = photo ?? option.Image;
        resources["LandscapeScaling"] = photo == null ? BitmapScalingMode.NearestNeighbor : BitmapScalingMode.HighQuality;
        resources["LandscapePanel"] = Brush(dark ? "#E61B1722" : "#EFFFFAF5");
        resources["LandscapeRail"] = Brush(dark ? "#F015121C" : "#F5FFFAF6");
        resources["LandscapeAction"] = Brush(dark ? "#E51B1722" : "#F5FFF9F0");
        resources["LandscapeButton"] = Brush(option.Button);
        resources["LandscapeAccent"] = Brush(dark ? option.Highlight : option.Button);
    }

    private static SolidColorBrush Brush(string hex) => new((Color)ColorConverter.ConvertFromString(hex));
}
