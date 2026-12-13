using System.Windows;
using Bloxstrap.UI.ViewModels.Settings;

namespace Bloxstrap.UI.Elements.Settings.Pages;

public partial class HomePage
{
    public HomePage()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            DataContext = new BehaviourViewModel();
            Tracking.DataContext = new IntegrationsViewModel();
            var settings = App.Settings.Prop;
            bool enabled = settings.EnableGlobalSettingsEditor;
            FpsLink.Visibility = enabled ? Visibility.Collapsed : Visibility.Visible;
            FpsControls.Visibility = enabled ? Visibility.Visible : Visibility.Collapsed;
            if (enabled && Window.GetWindow(this) is MainWindow window)
                FpsControls.DataContext = window.GlobalSettings;

            ChannelLabel.Text = !string.IsNullOrEmpty(settings.PlayerVersionOverride)
                ? settings.PlayerVersionOverride
                : string.IsNullOrEmpty(settings.PlayerChannel) ? Strings.QuickAuto : settings.PlayerChannel;
        };
    }

    private void ResizeBanner(object sender, SizeChangedEventArgs e)
    {
        if (e.WidthChanged)
            ((FrameworkElement)sender).Height = Math.Clamp(e.NewSize.Width / 4.5, 204, 310);
    }

    private void Play(object sender, RoutedEventArgs e) => MainWindow.StartPlayer("-player");

    private void ShowFps(object sender, RoutedEventArgs e) =>
        (Window.GetWindow(this) as MainWindow)?.Navigate(typeof(GlobalSettingsPage));
}
