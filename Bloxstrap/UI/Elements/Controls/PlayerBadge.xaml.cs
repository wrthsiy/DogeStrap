using System.Windows;
using System.Windows.Controls;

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
        var accounts = RobloxAccount.Read();
        Accounts.ItemsSource = accounts.ToList();
        Add.IsEnabled = accounts.Count < RobloxAccount.Maximum;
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
            var face = await AccountCard.LoadFace(details, identity.UserId);
            if (!ReferenceEquals(identity, _shown) || face == null) return;
            Face.Fill = face;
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

    public GameShortcut? SelectedGame
    {
        get => (GameShortcut?)GetValue(SelectedGameProperty);
        set => SetValue(SelectedGameProperty, value);
    }

    public static readonly DependencyProperty SelectedGameProperty =
        DependencyProperty.Register(nameof(SelectedGame), typeof(GameShortcut), typeof(PlayerBadge));

    private void OpenRoblox(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string profileName }) return;
        Menu.IsOpen = false;
        Dialogs.RobloxBrowser.Open(Window.GetWindow(this), profileName, SelectedGame?.PlaceId ?? 0);
        Refresh();
    }

    private void AddAccount(object sender, RoutedEventArgs e)
    {
        var account = RobloxAccount.Add();
        Refresh();
        if (account is not null)
        {
            Menu.IsOpen = false;
            Dialogs.RobloxBrowser.Open(Window.GetWindow(this), account.ProfileName, SelectedGame?.PlaceId ?? 0);
            Refresh();
        }
    }

    private void RemoveAccount(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string profileName }) return;
        if (RobloxAccount.Remove(profileName)) Refresh();
    }
}
