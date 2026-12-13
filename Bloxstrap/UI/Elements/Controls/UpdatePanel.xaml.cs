using System.Windows;
using System.Windows.Controls;

namespace Bloxstrap.UI.Elements.Controls;

public partial class UpdatePanel : UserControl
{
    public bool NotificationOnly { get; set; }
    private GithubRelease? _available;
    private bool _initialized;

    public UpdatePanel() => InitializeComponent();

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (_initialized)
            return;
        _initialized = true;
        Current.Text = string.Format(Strings.UpdateCurrent, App.Version);
        if (NotificationOnly)
        {
            Margin = new Thickness(16, 0, 16, 16);
            Visibility = Visibility.Collapsed;
        }
        if (App.Settings.Prop.CheckForUpdates && !App.LaunchSettings.UpgradeFlag.Active)
            await Refresh();
    }

    private async void CheckClick(object sender, RoutedEventArgs e) => await Refresh();

    private async Task Refresh()
    {
        Check.IsEnabled = false;
        Status.Text = Strings.DeploymentChecking;
        var release = await App.GetLatestRelease();
        Check.IsEnabled = true;
        if (release == null)
        {
            Status.Text = Strings.UpdateFailed;
            return;
        }

        bool newer = DogeUpdate.IsNewer(release);
        Status.Text = string.Format(newer ? Strings.UpdateAvailable : Strings.UpdateLatest, release.TagName);
        if (!newer)
            return;

        _available = release;
        Visibility = Visibility.Visible;
        Check.Visibility = Visibility.Collapsed;
        Install.Visibility = Visibility.Visible;
    }

    private async void InstallClick(object sender, RoutedEventArgs e)
    {
        if (_available is not { } release)
            return;

        var window = Window.GetWindow(this);
        if (DogeUpdate.AnotherInstanceRunning())
        {
            Status.Text = string.Format(Strings.UpdateBusy, release.TagName);
            return;
        }
        if (MessageBox.Show(window, string.Format(Strings.UpdateConfirm, release.TagName), App.ProjectName,
            MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        window.IsEnabled = false;
        Status.Text = Strings.UpdateDownloading;
        try
        {
            string file = await DogeUpdate.Download(release);
            if (!window.IsLoaded)
                return;
            var start = new ProcessStartInfo(file);
            start.ArgumentList.Add("-upgrade");
            if (!NotificationOnly || window.Owner != null)
                start.ArgumentList.Add("-menu");
            using var handoff = new InterProcessLock("AutoUpdater");
            if (!handoff.IsAcquired || Process.Start(start) == null)
                throw new InvalidOperationException("Could not start updater");
            App.Terminate();
        }
        catch (Exception ex)
        {
            App.Logger.WriteException("UpdatePanel::Install", ex);
            Status.Text = string.Format(Strings.Bootstrapper_AutoUpdateFailed, release.TagName);
        }
        finally
        {
            window.IsEnabled = true;
        }
    }
}
