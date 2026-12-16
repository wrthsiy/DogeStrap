using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Bloxstrap.UI.Elements.Controls;

public partial class PlayerBadge
{
    private PlayerIdentity? _shown;

    public PlayerBadge()
    {
        InitializeComponent();
        Loaded += (_, _) => Refresh();
        Menu.Opened += (_, _) => Refresh();
        Unloaded += (_, _) => Menu.IsOpen = false;
    }

    private async void Refresh()
    {
        bool tracking = App.Settings.Prop.EnableActivityTracking;
        Remember.IsChecked = PlayerIdentity.Enabled;
        Hint.Text = tracking ? Strings.ProfileHint : Strings.ProfileTracking;
        var identity = tracking ? PlayerIdentity.Read() : null;
        if (identity is not null && identity == _shown)
            return;

        _shown = identity;
        Face.Fill = null;
        Placeholder.Visibility = Visibility.Visible;
        NameLabel.Text = Strings.ProfileTitle;
        StatusLabel.Text = identity is null ? "Roblox" :
            identity.IsLive ? Strings.ProfilePlaying : Strings.ProfileLast;
        if (identity is null) return;

        NameLabel.Text = $"#{identity.UserId}";
        try
        {
            var details = await UserDetails.Fetch(identity.UserId);
            if (!ReferenceEquals(identity, _shown) || details.Data.Id != identity.UserId) return;
            NameLabel.Text = "@" + details.Data.Name;
            if (details.Thumbnail.TargetId != identity.UserId ||
                !Uri.TryCreate(details.Thumbnail.ImageUrl, UriKind.Absolute, out var url) ||
                url.Scheme != Uri.UriSchemeHttps || !url.Host.EndsWith(".rbxcdn.com", StringComparison.OrdinalIgnoreCase))
                return;
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(8));
            var buffer = await App.HttpClient.GetByteArrayAsync(url, timeout.Token);
            if (!ReferenceEquals(identity, _shown)) return;
            using var stream = new MemoryStream(buffer);
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.DecodePixelWidth = 96;
            image.StreamSource = stream;
            image.EndInit();
            image.Freeze();
            Face.Fill = new ImageBrush(image) { Stretch = Stretch.UniformToFill };
            Placeholder.Visibility = Visibility.Collapsed;
        }
        catch (Exception ex)
        {
            if (ReferenceEquals(identity, _shown)) _shown = null;
            App.Logger.WriteLine(nameof(PlayerBadge), $"Avatar unavailable ({ex.GetType().Name})");
        }
    }

    private void ChangePreference(object sender, RoutedEventArgs e)
    {
        bool enable = Remember.IsChecked == true;
        PlayerIdentity.SetEnabled(enable);
        Refresh();
        if (PlayerIdentity.Enabled != enable)
            Hint.Text = Strings.ProfileSaveError;
    }

    private void OpenRoblox(object sender, RoutedEventArgs e)
    {
        try
        {
            var launch = PlayerIdentity.Browser(sender == Alt);
            if (launch is null)
            {
                Hint.Text = Strings.ProfileEdgeError;
                return;
            }
            Process.Start(launch)?.Dispose();
            Menu.IsOpen = false;
        }
        catch (Exception ex)
        {
            App.Logger.WriteLine(nameof(PlayerBadge), ex.GetType().Name);
            Hint.Text = Strings.ProfileEdgeError;
        }
    }
}
