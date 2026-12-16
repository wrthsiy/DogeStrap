using System.Windows.Controls;

using Bloxstrap.UI.ViewModels.Settings;

namespace Bloxstrap.UI.Elements.Settings.Pages
{
    /// <summary>
    /// Interaction logic for IntegrationsPage.xaml
    /// </summary>
    public partial class IntegrationsPage
    {
        public IntegrationsPage()
        {
            DataContext = new IntegrationsViewModel();
            InitializeComponent();
            OverlayPreview.Configure(OverlayLayout.Current());
        }

        private void EditOverlay(object sender, System.Windows.RoutedEventArgs e)
        {
            var editor = new Dialogs.OverlayEditor { Owner = System.Windows.Window.GetWindow(this) };
            if (editor.ShowDialog() == true)
                OverlayPreview.Configure(OverlayLayout.Current());
        }

        public void CustomIntegrationSelection(object sender, SelectionChangedEventArgs e)
        {
            IntegrationsViewModel viewModel = (IntegrationsViewModel)DataContext;
            viewModel.SelectedCustomIntegration = (CustomIntegration)((ListBox)sender).SelectedItem;
            viewModel.OnPropertyChanged(nameof(viewModel.SelectedCustomIntegration));
        }
    }
}
