using System.Windows.Controls;
using Bloxstrap.RobloxInterfaces;

namespace Bloxstrap.UI.Elements.Settings.Pages;

public partial class DeploymentPage
{
    public DeploymentPage()
    {
        InitializeComponent();
        Channel.Text = App.Settings.Prop.PlayerChannel;
    }

    private void ChannelChanged(object sender, TextChangedEventArgs e)
    {
        string value = Channel.Text.Trim();
        bool valid = value.Length == 0 || Deployment.IsChannelName(value);
        Error.Text = valid ? "" : Strings.DeploymentInvalid;
        if (valid)
            App.Settings.Prop.PlayerChannel = Deployment.NormalizeChannel(value);
    }
}
