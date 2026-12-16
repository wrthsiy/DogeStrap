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
            Effects.IsChecked = App.Settings.Prop.SeasonalEffects;
            EffectChoice.SelectedValue = App.Settings.Prop.EffectStyle;
            if (EffectChoice.SelectedIndex < 0)
                EffectChoice.SelectedIndex = 0;
            EffectChoice.SelectionChanged += (_, _) =>
            {
                App.Settings.Prop.EffectStyle = EffectChoice.SelectedValue as string ?? "Auto";
                LandscapeTheme.Apply();
            };
            Intensity.Value = Math.Clamp(App.Settings.Prop.EffectDensity, 50, 150);
            Intensity.ValueChanged += (_, e) => App.Settings.Prop.EffectDensity = (int)e.NewValue;
            Landscapes.ItemsSource = LandscapeTheme.Options;
            Packs.ItemsSource = ThemePack.Installed();
            Packs.IsEnabled = Packs.HasItems;
            UpdatePhotoControls();
        }

        private bool _syncing;

        private void ToggleEffects(object sender, RoutedEventArgs e)
        {
            App.Settings.Prop.SeasonalEffects = Effects.IsChecked == true;
            LandscapeTheme.Apply();
        }

        private void ToggleSeasons(object sender, RoutedEventArgs e)
        {
            App.Settings.Prop.SeasonalThemes = Seasonal.IsChecked == true;
            RefreshBackground();
        }

        private void SaveStudio(object sender, RoutedEventArgs e)
        {
            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                FileName = "DogeStrap-Studio.html", Filter = "HTML|*.html", DefaultExt = ".html"
            };
            if (dialog.ShowDialog(Window.GetWindow(this)) != true)
                return;
            try
            {
                using var source = Resource.GetStream("DogeStrap.Community.Studio.html");
                using var output = File.Create(dialog.FileName);
                source.CopyTo(output);
            }
            catch (IOException ex) { Frontend.ShowMessageBox(ex.Message, MessageBoxImage.Error); }
            catch (UnauthorizedAccessException ex) { Frontend.ShowMessageBox(ex.Message, MessageBoxImage.Error); }
        }

        private void ImportPack(object sender, RoutedEventArgs e)
        {
            var picker = new Microsoft.Win32.OpenFileDialog { Filter = "DogeStrap (*.dogetheme)|*.dogetheme" };
            if (picker.ShowDialog(Window.GetWindow(this)) != true)
                return;
            try
            {
                string id = ThemePack.Import(picker.FileName);
                Packs.ItemsSource = ThemePack.Installed();
                Packs.IsEnabled = true;
                Choose(id);
            }
            catch (Exception ex) { PackFailure(ex); }
        }

        private void ExportPack(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show(Window.GetWindow(this), Strings.PackShare, App.ProjectName,
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;
            var picker = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "DogeStrap (*.dogetheme)|*.dogetheme", DefaultExt = ".dogetheme", FileName = "MyTheme"
            };
            if (picker.ShowDialog(Window.GetWindow(this)) != true)
                return;
            try { ThemePack.Export(picker.FileName); }
            catch (Exception ex) { PackFailure(ex); }
        }

        private static void PackFailure(Exception ex)
        {
            App.Logger.WriteException("Appearance::ThemePack", ex);
            Frontend.ShowMessageBox(Strings.PackError, MessageBoxImage.Warning);
        }

        private void SelectPack(object sender, SelectionChangedEventArgs e)
        {
            if (_syncing || Packs.SelectedItem is not ThemePack.Entry entry)
                return;
            var id = entry.Id;
            if (ThemePack.Find(id) != null)
                Choose(id);
            else
            {
                UpdatePhotoControls();
                Frontend.ShowMessageBox(Strings.PackError, MessageBoxImage.Warning);
            }
        }

        private void UpdatePhotoControls()
        {
            _syncing = true;
            Seasonal.IsChecked = App.Settings.Prop.SeasonalThemes;
            var image = LandscapeTheme.CustomImage;
            UsePhoto.IsEnabled = image != null;
            UsePhoto.IsChecked = LandscapeTheme.ActivePhoto != null;
            PhotoPreview.Visibility = image == null ? Visibility.Collapsed : Visibility.Visible;
            PhotoPreview.Background = image == null ? null : new System.Windows.Media.ImageBrush(image)
            {
                Stretch = System.Windows.Media.Stretch.UniformToFill
            };
            var selected = UsePhoto.IsChecked == true ? null : LandscapeTheme.Current;
            Landscapes.SelectedItem = selected?.Custom == null ? selected : null;
            Packs.SelectedItem = selected?.Custom == null ? null
                : Packs.Items.OfType<ThemePack.Entry>().FirstOrDefault(x => x.Id == selected.Id);
            _syncing = false;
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
            App.Settings.Prop.SeasonalThemes = false;
            App.Settings.Prop.UseCustomAppBackground = enabled;
            RefreshBackground();
        }

        private void RefreshBackground()
        {
            UpdatePhotoControls();
            LandscapeTheme.Apply();
            ((AppearanceViewModel)DataContext).OnPropertyChanged(nameof(AppearanceViewModel.BackgroundPreview));
            if (App.Settings.Prop.DogeAccent == DogeAccents.Landscape)
                DogeAccents.Apply(DogeAccents.Landscape);
        }

        private void Choose(string id)
        {
            App.Settings.Prop.Landscape = id;
            SetPhoto(false);
        }

        private void SelectLandscape(object sender, SelectionChangedEventArgs e)
        {
            if (!_syncing && Landscapes.SelectedItem is LandscapeTheme.Option option)
                Choose(option.Id);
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
