using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Bloxstrap.UI;

internal static class LandscapeTheme
{
    internal record Option(string Id, string Name, string Button, string Highlight, BitmapImage? Custom = null)
    {
        public BitmapImage Image { get; } = Custom ?? new BitmapImage(new Uri($"pack://application:,,,/DogeStrap;component/Resources/Landscapes/{Id}.png"));
    }

    public static readonly Option[] Options =
    {
        new("Sunset", Strings.Sunset, "#A53E21", "#FFC786"),
        new("Aurora", Strings.Aurora, "#176363", "#72E5CC"),
        new("Sakura", Strings.Sakura, "#933555", "#FFADCA"),
        new("Peaks", Strings.Peaks, "#285894", "#93CAFF"),
        new("NewYear", Strings.FestiveWinter, "#214B89", "#FFD78D"),
        new("Spring", Strings.FestiveSpring, "#823D65", "#FFB9D4"),
        new("Summer", Strings.FestiveSummer, "#993C46", "#FFC27D"),
        new("Halloween", Strings.FestiveHalloween, "#903709", "#FFAB54")
    };

    internal static string? Season(DateTime date) => (date.Month, date.Day) switch
    {
        (12, >= 15) or (1, <= 10) => "NewYear",
        (3, _) or (4, _) => "Spring",
        (6 or 7 or 8, _) => "Summer",
        (10, >= 15) or (11, 1) => "Halloween",
        _ => null
    };

    private static string? Scheduled => App.Settings.Prop.SeasonalThemes ? Season(DateTime.Today) : null;
    public static Option Current
    {
        get
        {
            string id = Scheduled ?? App.Settings.Prop.Landscape;
            return Options.FirstOrDefault(x => x.Id == id) ?? ThemePack.Find(id) ?? Options[0];
        }
    }

    private static string CustomPath => Path.Combine(Paths.Base, "AppBackground.png");
    private static BitmapImage? _customImage;
    public static BitmapImage? CustomImage => _customImage ??= LoadingBackground.TryLoad(CustomPath);
    public static BitmapImage? ActivePhoto => Scheduled == null && App.Settings.Prop.UseCustomAppBackground ? CustomImage : null;

    public static void ImportPhoto(string source)
    {
        LoadingBackground.Import(source, CustomPath);
        _customImage = null;
    }

    internal static string ResolveEffect(bool enabled, string? style, string? landscape)
    {
        if (!enabled)
            return "";

        static bool IsSeason(string? id) => id is "NewYear" or "Spring" or "Summer" or "Halloween";
        return IsSeason(style) ? style! : IsSeason(landscape) ? landscape! : "";
    }

    public static void Apply()
    {
        var resources = Application.Current.Resources;
        var option = Current;
        bool dark = App.Settings.Prop.Theme.GetFinal() == Theme.Dark;
        var photo = ActivePhoto;
        resources["SeasonEffect"] = ResolveEffect(App.Settings.Prop.SeasonalEffects,
            App.Settings.Prop.EffectStyle, photo == null ? option.Id : null);
        resources["LandscapeImage"] = photo ?? option.Image;
        resources["LandscapeScaling"] = photo == null && option.Custom == null ? BitmapScalingMode.NearestNeighbor : BitmapScalingMode.HighQuality;
        resources["LandscapePanel"] = Brush(dark ? "#E61B1722" : "#EFFFFAF5");
        resources["LandscapeRail"] = Brush(dark ? "#F015121C" : "#F5FFFAF6");
        resources["LandscapeAction"] = Brush(dark ? "#E51B1722" : "#F5FFF9F0");
        resources["LandscapeButton"] = Brush(option.Button);
        resources["LandscapeAccent"] = Brush(dark ? option.Highlight : option.Button);
    }

    private static SolidColorBrush Brush(string hex) => new((Color)ColorConverter.ConvertFromString(hex));
}
