using System.Windows;
using System.Windows.Controls;
using Bloxstrap.RobloxInterfaces;
using Bloxstrap.UI.ViewModels.Settings;
using Microsoft.Win32;

namespace Bloxstrap.UI.Elements.Settings.Pages;

public partial class DeploymentPage
{
    private ComboBox? _policy;
    private int _request;

    public DeploymentPage()
    {
        DataContext = new DeploymentViewModel();
        InitializeComponent();
        using var key = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\ROBLOX Corporation\Environments\RobloxPlayer\Channel");
        string? channel = key?.GetValue("www.roblox.com") as string;
        Channel.PlaceholderText = Deployment.IsChannelName(channel) ? Deployment.NormalizeChannel(channel!) : Deployment.DefaultChannel;
        Channel.Text = App.Settings.Prop.PlayerChannel;
        Loaded += (_, _) => RefreshVersion();
        Unloaded += (_, _) => _request++;
        ChannelCard.Expanded += (_, _) => RefreshVersion();
    }

    private void LoadPolicy(object sender, RoutedEventArgs e)
    {
        _policy = (ComboBox)sender;
        _policy.SelectedIndex = Channel.Text.Trim().Length == 0 ? 0 : 1;
    }

    private void PolicyChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_policy?.SelectedIndex == 0 && Channel.Text.Length > 0)
            Channel.Clear();
        else if (_policy?.SelectedIndex == 1 && Channel.Text.Trim().Length == 0)
            Channel.Text = Channel.PlaceholderText;
    }

    private void ChannelChanged(object sender, TextChangedEventArgs e)
    {
        string value = Channel.Text.Trim();
        bool valid = value.Length == 0 || Deployment.IsChannelName(value);
        Error.Text = valid ? "" : Strings.DeploymentInvalid;
        Error.Visibility = valid ? Visibility.Collapsed : Visibility.Visible;
        if (valid)
        {
            App.Settings.Prop.PlayerChannel = Deployment.NormalizeChannel(value);
            if (_policy != null)
                _policy.SelectedIndex = value.Length == 0 ? 0 : 1;
        }
        RefreshVersion();
    }

    private async void RefreshVersion()
    {
        int request = ++_request;
        if (!IsLoaded || !ChannelCard.IsExpanded)
            return;

        VersionNumber.Text = VersionGuid.Text = "—";
        if (Error.Visibility == Visibility.Visible)
            return;

        string channel = App.Settings.Prop.PlayerChannel;
        VersionNumber.Text = Strings.DeploymentChecking;
        await Task.Delay(350);
        if (request != _request)
            return;

        try
        {
            var info = await Deployment.GetInfo(channel.Length == 0 ? Channel.PlaceholderText : channel);
            if (request == _request)
            {
                VersionNumber.Text = info.Version;
                VersionGuid.Text = info.VersionGuid;
            }
        }
        catch (Exception ex)
        {
            if (request == _request)
                VersionNumber.Text = ex is InvalidChannelException ? Strings.DeploymentUnavailable : Strings.DeploymentOffline;
            App.Logger.WriteException("DeploymentPage::RefreshVersion", ex);
        }
    }
}
