using Bloxstrap.UI.ViewModels.Settings;

using System.Windows;
using System.Windows.Controls;

namespace Bloxstrap.UI.Elements.Settings.Pages
{
    /// <summary>
    /// Interaction logic for AppearancePage.xaml
    /// </summary>
    public partial class AppearancePage
    {
        public AppearancePage()
        {
            DataContext = new AppearanceViewModel(this);
            InitializeComponent();
            Landscapes.ItemsSource = LandscapeTheme.Options;
            UpdatePhotoControls();
        }

        private void UpdatePhotoControls()
        {
            var image = LandscapeTheme.CustomImage;
            UsePhoto.IsEnabled = image != null;
            UsePhoto.IsChecked = LandscapeTheme.ActivePhoto != null;
            PhotoPreview.Visibility = image == null ? Visibility.Collapsed : Visibility.Visible;
            PhotoPreview.Background = image == null ? null : new System.Windows.Media.ImageBrush(image)
            {
                Stretch = System.Windows.Media.Stretch.UniformToFill
            };
            Landscapes.SelectedItem = UsePhoto.IsChecked == true ? null : LandscapeTheme.Current;
        }

        private void BrowseAppBackground(object sender, RoutedEventArgs e)
        {
            var picker = new Microsoft.Win32.OpenFileDialog { Filter = "PNG, JPEG, BMP|*.png;*.jpg;*.jpeg;*.bmp" };
            if (picker.ShowDialog(Window.GetWindow(this)) != true)
                return;

            try
            {
                LandscapeTheme.ImportPhoto(picker.FileName);
                SetPhoto(true);
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("Appearance::BrowseAppBackground", ex);
                Frontend.ShowMessageBox(Strings.LoaderImageError, MessageBoxImage.Error);
            }
        }

        private void TogglePhoto(object sender, RoutedEventArgs e) => SetPhoto(UsePhoto.IsChecked == true);

        private void SetPhoto(bool enabled)
        {
            App.Settings.Prop.UseCustomAppBackground = enabled;
            UpdatePhotoControls();
            LandscapeTheme.Apply();
        }

        private void SelectLandscape(object sender, SelectionChangedEventArgs e)
        {
            if (Landscapes.SelectedItem is LandscapeTheme.Option option)
            {
                App.Settings.Prop.UseCustomAppBackground = false;
                UsePhoto.IsChecked = false;
                App.Settings.Prop.Landscape = option.Id;
                LandscapeTheme.Apply();
                ((AppearanceViewModel)DataContext).OnPropertyChanged(nameof(AppearanceViewModel.BackgroundPreview));
                if (App.Settings.Prop.DogeAccent == DogeAccents.Landscape)
                    DogeAccents.Apply(DogeAccents.Landscape);
            }
        }

        private bool _loadingAccent = false;

        // the ComboBox can't be named (x:Name) because it lives inside an OptionControl, which has its own name scope
        private void DogeAccentComboBox_Loaded(object sender, RoutedEventArgs e)
        {
            var comboBox = (ComboBox)sender;

            // selecting an item programmatically raises SelectionChanged, so don't treat it as a user choice
            _loadingAccent = true;

            comboBox.ItemsSource = DogeAccents.Names;
            comboBox.SelectedItem = DogeAccents.Names.Contains(App.Settings.Prop.DogeAccent) ? App.Settings.Prop.DogeAccent : DogeAccents.SystemDefault;

            _loadingAccent = false;
        }

        private void DogeAccentComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_loadingAccent || ((ComboBox)sender).SelectedItem is not string name)
                return;

            App.Settings.Prop.DogeAccent = name == DogeAccents.SystemDefault ? "" : name;
            DogeAccents.Apply(App.Settings.Prop.DogeAccent);
        }

        public void CustomThemeSelection(object sender, SelectionChangedEventArgs e)
        {
            AppearanceViewModel viewModel = (AppearanceViewModel)DataContext;

            viewModel.SelectedCustomTheme = (string)((ListBox)sender).SelectedItem;
            viewModel.SelectedCustomThemeName = viewModel.SelectedCustomTheme;

            viewModel.OnPropertyChanged(nameof(viewModel.SelectedCustomTheme));
            viewModel.OnPropertyChanged(nameof(viewModel.SelectedCustomThemeName));
        }
    }
}
