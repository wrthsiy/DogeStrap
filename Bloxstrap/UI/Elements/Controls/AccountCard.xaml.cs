using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Bloxstrap.UI.Elements.Controls;

public partial class AccountCard
{
    public static readonly System.Windows.DependencyProperty ProfileNameProperty =
        System.Windows.DependencyProperty.Register(nameof(ProfileName), typeof(string), typeof(AccountCard),
            new System.Windows.PropertyMetadata("DogeMain", (d, _) => ((AccountCard)d).Refresh()));

    public string ProfileName
    {
        get => (string)GetValue(ProfileNameProperty);
        set => SetValue(ProfileNameProperty, value);
    }
    private int _revision;

    public AccountCard()
    {
        InitializeComponent();
        Loaded += (_, _) => Refresh();
    }

    internal async void Refresh()
    {
        var revision = ++_revision;
        Title.Text = Strings.AccountAvatar;
        var id = RobloxAccount.Read().FirstOrDefault(x => x.ProfileName == ProfileName)?.AvatarUserId ?? 0;
        Handle.ToolTip = null;
        Handle.Text = id == 0 ? Strings.AccountNickname : $"#{id}";
        Face.Fill = null;
        Placeholder.Visibility = Visibility.Visible;
        if (id == 0) return;
        try
        {
            var details = await UserDetails.Fetch(id);
            if (revision != _revision || details.Data.Id != id) return;
            Handle.Text = "@" + details.Data.Name;
            Handle.ToolTip = Handle.Text;
            var image = await LoadFace(details, id);
            if (revision != _revision || image == null) return;
            Face.Fill = image;
            Placeholder.Visibility = Visibility.Collapsed;
        }
        catch (Exception ex) { App.Logger.WriteLine(nameof(AccountCard), ex.GetType().Name); }
    }

    internal static async Task<ImageBrush?> LoadFace(UserDetails details, long id)
    {
        if (details.Thumbnail.TargetId != id ||
            !Uri.TryCreate(details.Thumbnail.ImageUrl, UriKind.Absolute, out var url) ||
            url.Scheme != Uri.UriSchemeHttps || !url.Host.EndsWith(".rbxcdn.com", StringComparison.OrdinalIgnoreCase))
            return null;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(8));
        var buffer = await App.HttpClient.GetByteArrayAsync(url, timeout.Token);
        using var stream = new MemoryStream(buffer);
        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.DecodePixelWidth = 96;
        image.StreamSource = stream;
        image.EndInit();
        image.Freeze();
        return new ImageBrush(image) { Stretch = Stretch.UniformToFill };
    }
}
