using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace Bloxstrap.UI.Elements.Dialogs;

public partial class RobloxBrowser
{
    private readonly string _folder;
    private WebView2? _view;
    private CoreWebView2? Core => _view?.CoreWebView2;
    private bool _alt;
    private long _place;

    internal static void Open(Window owner, bool alt, long placeId) =>
        new RobloxBrowser(alt, placeId) { Owner = owner }.ShowDialog();

    internal RobloxBrowser(bool alt, long placeId, string? userDataFolder = null)
    {
        InitializeComponent();
        _folder = userDataFolder ?? Path.Combine(Paths.LocalAppData, "DogeStrapChromium");
        _place = placeId;
        if (_place > 0) Address.Text = _place.ToString(CultureInfo.InvariantCulture);
        Loaded += (_, _) => Start(alt);
        Closed += (_, _) => ReleaseView();
    }

    private void ReleaseView()
    {
        var old = _view;
        _view = null;
        Host.Content = null;
        old?.Dispose();
    }

    private async void Start(bool alt)
    {
        ReleaseView();
        _alt = alt;
        Main.IsEnabled = Alt.IsEnabled = Go.IsEnabled = Assign.IsEnabled = Previous.IsEnabled = false;
        Forget.IsEnabled = RobloxWeb.Avatar(alt) > 0;
        (alt ? Main : Alt).ClearValue(Control.BackgroundProperty);
        (alt ? Alt : Main).SetResourceReference(Control.BackgroundProperty, "LandscapeButton");
        Status.Text = Message.Text = Strings.WebLoading;
        var view = new WebView2();
        _view = view;
        try
        {
            var environment = await CoreWebView2Environment.CreateAsync(userDataFolder: _folder);
            if (_view != view) return;
            var options = environment.CreateCoreWebView2ControllerOptions();
            options.ProfileName = RobloxWeb.Profile(alt);
            Host.Content = view;
            await view.EnsureCoreWebView2Async(environment, options);
            if (_view != view) return;
            var core = view.CoreWebView2;
            if (!string.Equals(core.Profile.ProfileName, options.ProfileName, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException();
            var settings = core.Settings;
            settings.AreHostObjectsAllowed = false;
            settings.IsWebMessageEnabled = false;
            settings.IsPasswordAutosaveEnabled = false;
            settings.IsGeneralAutofillEnabled = false;
            settings.AreDevToolsEnabled = false;
            settings.AreDefaultContextMenusEnabled = false;
            core.DownloadStarting += (_, e) => e.Cancel = true;
            core.PermissionRequested += (_, e) => e.State = CoreWebView2PermissionState.Deny;
            core.NewWindowRequested += (_, e) =>
            {
                e.Handled = true;
                if (e.IsUserInitiated && RobloxWeb.IsSite(e.Uri)) core.Navigate(e.Uri);
                else Status.Text = Strings.WebBlocked;
            };
            core.NavigationStarting += (_, e) =>
            {
                if (RobloxWeb.IsSite(e.Uri)) Status.Text = Strings.WebLoading;
                else if (!RobloxWeb.IsPlayerLink(e.Uri) || !RobloxWeb.IsSite(core.Source))
                {
                    e.Cancel = true;
                    Status.Text = Strings.WebBlocked;
                }
            };
            // Leave confirmation and protocol handling to WebView2 and Windows.
            core.LaunchingExternalUriScheme += (_, e) =>
            {
                e.Cancel = !RobloxWeb.IsSite(e.InitiatingOrigin) || !RobloxWeb.IsSite(core.Source)
                    || !RobloxWeb.IsPlayerLink(e.Uri);
                Status.Text = e.Cancel ? Strings.WebBlocked : Strings.WebClient;
            };
            core.HistoryChanged += (_, _) => Previous.IsEnabled = core.CanGoBack;
            core.SourceChanged += (_, _) => UpdatePage(core.Source);
            core.NavigationCompleted += (_, e) =>
            {
                if (e.IsSuccess) UpdatePage(core.Source);
                else if (e.WebErrorStatus != CoreWebView2WebErrorStatus.OperationCanceled && Status.Text == Strings.WebLoading)
                    Status.Text = Strings.WebError;
            };
            Go.IsEnabled = true;
            core.Navigate(RobloxWeb.Game(_place));
        }
        catch (Exception ex)
        {
            if (_view != view) return;
            ReleaseView();
            Message.Text = Status.Text = Strings.WebError;
            App.Logger.WriteLine(nameof(RobloxBrowser), ex.GetType().Name);
        }
        finally
        {
            if (IsLoaded) Main.IsEnabled = Alt.IsEnabled = true;
        }
    }

    private void UpdatePage(string url)
    {
        Assign.IsEnabled = RobloxWeb.ParseProfile(url) > 0;
        if (!RobloxWeb.IsSite(url)) return;
        Domain.Text = new Uri(url).Host;
        long place = RobloxWeb.ParseGame(url);
        Status.Text = place > 0 ? Strings.WebReady : Assign.IsEnabled ? Strings.WebAvatarHint : Strings.WebHint;
        if (place > 0)
        {
            _place = place;
            if (!Address.IsKeyboardFocusWithin) Address.Text = place.ToString(CultureInfo.InvariantCulture);
        }
    }

    private void Switch(object sender, RoutedEventArgs e)
    {
        if (_alt != (sender == Alt) || _view == null) Start(sender == Alt);
    }

    private void OpenGame(object sender, RoutedEventArgs e)
    {
        var id = RobloxWeb.ParseGame(Address.Text);
        if (id == 0) { Status.Text = Strings.WebBadAddress; return; }
        _place = id;
        Core?.Navigate(RobloxWeb.Game(id));
    }

    private void GameKey(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || !Go.IsEnabled) return;
        e.Handled = true;
        OpenGame(sender, e);
    }

    private void SignIn(object sender, RoutedEventArgs e) => Core?.Navigate("https://www.roblox.com/login");
    private void Home(object sender, RoutedEventArgs e) => Core?.Navigate(RobloxWeb.Home);
    private void Back(object sender, RoutedEventArgs e) { if (Core?.CanGoBack == true) Core.GoBack(); }
    private void Reload(object sender, RoutedEventArgs e) => Core?.Reload();

    private void SetAvatar(object sender, RoutedEventArgs e)
    {
        long id = RobloxWeb.ParseProfile(Core?.Source ?? "");
        if (id > 0) SaveLabel(id);
    }

    private void ForgetAvatar(object sender, RoutedEventArgs e) => SaveLabel(0);

    private void SaveLabel(long id)
    {
        if (!RobloxWeb.SetAvatar(_alt, id)) { Status.Text = Strings.ProfileSaveError; return; }
        (_alt ? AltCard : MainCard).Refresh();
        Forget.IsEnabled = id > 0;
        Status.Text = id > 0 ? Strings.WebBound : Strings.WebHint;
    }
}
