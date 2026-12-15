using Bloxstrap.UI.Elements.Bootstrapper.Base;
using Bloxstrap.UI.ViewModels.Bootstrapper;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Shell;
using System.Windows.Threading;

namespace Bloxstrap.UI.Elements.Bootstrapper
{
    /// <summary>
    /// Interaction logic for FluentDialog.xaml
    /// </summary>
    public partial class FluentDialog : IBootstrapperDialog
    {
        private readonly FluentDialogViewModel _viewModel;

        public Bloxstrap.Bootstrapper? Bootstrapper { get; set; }

        private bool _isClosing;

        #region UI Elements
        public string Message
        {
            get => _viewModel.Message;
            set
            {
                _viewModel.Message = value;
                _viewModel.OnPropertyChanged(nameof(_viewModel.Message));
            }
        }

        public ProgressBarStyle ProgressStyle
        {
            get => _viewModel.ProgressIndeterminate ? ProgressBarStyle.Marquee : ProgressBarStyle.Continuous;
            set
            {
                _viewModel.ProgressIndeterminate = (value == ProgressBarStyle.Marquee);
                _viewModel.OnPropertyChanged(nameof(_viewModel.ProgressIndeterminate));
            }
        }

        public int ProgressMaximum
        {
            get => _viewModel.ProgressMaximum;
            set
            {
                _viewModel.ProgressMaximum = value;
                _viewModel.OnPropertyChanged(nameof(_viewModel.ProgressMaximum));
            }
        }

        public int ProgressValue
        {
            get => _viewModel.ProgressValue;
            set
            {
                _viewModel.ProgressValue = value;
                _viewModel.OnPropertyChanged(nameof(_viewModel.ProgressValue));
            }
        }

        public TaskbarItemProgressState TaskbarProgressState
        {
            get => _viewModel.TaskbarProgressState;
            set
            {
                _viewModel.TaskbarProgressState = value;
                _viewModel.OnPropertyChanged(nameof(_viewModel.TaskbarProgressState));
            }
        }

        public double TaskbarProgressValue
        {
            get => _viewModel.TaskbarProgressValue;
            set
            {
                _viewModel.TaskbarProgressValue = value;
                _viewModel.OnPropertyChanged(nameof(_viewModel.TaskbarProgressValue));
            }
        }

        public bool CancelEnabled
        {
            get => _viewModel.CancelEnabled;
            set
            {
                _viewModel.CancelEnabled = value;

                _viewModel.OnPropertyChanged(nameof(_viewModel.CancelButtonVisibility));
                _viewModel.OnPropertyChanged(nameof(_viewModel.CancelEnabled));
            }
        }
        #endregion

        public FluentDialog(bool aero, BootstrapperStyle? preset = null)
        {
            InitializeComponent();

            _viewModel = new FluentDialogViewModel(this, aero);
            if (preset is BootstrapperStyle style)
                ApplyPreset(style, aero);

            DataContext = _viewModel;
            Title = App.Settings.Prop.BootstrapperTitle;
            Icon = App.Settings.Prop.BootstrapperIcon.GetImageSource();

            // setting this to true for mica results in the window being undraggable
            if (aero)
                AllowsTransparency = true;
        }

        private void ApplyPreset(BootstrapperStyle style, bool glass)
        {
            var photo = style switch
            {
                BootstrapperStyle.Landscape => LandscapeTheme.ActivePhoto ?? LandscapeTheme.Current.Custom,
                BootstrapperStyle.Wallpaper => LoadingBackground.TryLoad(LoadingBackground.DefaultPath) ?? LandscapeTheme.Current.Custom,
                _ => null
            };
            var scene = style is BootstrapperStyle.Landscape or BootstrapperStyle.Wallpaper
                ? LandscapeTheme.Current.Id : style.ToString();
            if (style == BootstrapperStyle.Landscape)
                SeasonLayer.SetResourceReference(Controls.SeasonOverlay.SeasonProperty, "SeasonEffect");

            var accent = style switch
            {
                BootstrapperStyle.Landscape or BootstrapperStyle.Wallpaper => LandscapeTheme.Current.Highlight,
                BootstrapperStyle.Sunset => "#FFB66B",
                BootstrapperStyle.Sakura => "#FFAFCF",
                BootstrapperStyle.Peaks => "#9DDCFF",
                BootstrapperStyle.VioletGlass => "#C1A1FF",
                _ => "#76F5D6"
            };
            var color = (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(accent);
            if (glass)
            {
                _viewModel.BackgroundColourBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(155, 10, 13, 26));
                Shade.Background = new RadialGradientBrush(
                    System.Windows.Media.Color.FromArgb(95, color.R, color.G, color.B),
                    System.Windows.Media.Color.FromArgb(24, 8, 10, 20))
                {
                    Center = new System.Windows.Point(0.5, 0),
                    GradientOrigin = new System.Windows.Point(0.5, 0),
                    RadiusX = 0.7, RadiusY = 0.85
                };
            }
            else
            {
                _viewModel.WindowBackdropType = Wpf.Ui.Appearance.BackgroundType.None;
                var source = photo ?? new BitmapImage(new Uri($"pack://application:,,,/DogeStrap;component/Resources/Landscapes/{scene}.png"));
                if (photo != null)
                    RenderOptions.SetBitmapScalingMode(Scenery, BitmapScalingMode.HighQuality);
                Scenery.Background = new ImageBrush(source)
                {
                    Stretch = Stretch.UniformToFill,
                    // Frame the sun beside the logo in the wide landscape artwork.
                    Viewbox = photo != null || scene is "NewYear" or "Spring" or "Summer" or "Halloween" ? new Rect(0, 0, 1, 1) : new Rect(scene == "Sakura" ? 0 : 0.28, 0, 0.50, 1)
                };
                Scenery.Visibility = Visibility.Visible;
                Shade.Background = new LinearGradientBrush(
                    System.Windows.Media.Color.FromArgb(12, 9, 10, 26),
                    System.Windows.Media.Color.FromArgb(238, 9, 10, 26), 90);
            }

            StatusLabel.Foreground = System.Windows.Media.Brushes.White;
            StatusLabel.TextAlignment = TextAlignment.Center;
            LoadingBar.Foreground = new SolidColorBrush(color);
            LoadingBar.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(48, 255, 255, 255));
            CancelAction.Foreground = System.Windows.Media.Brushes.White;
            CancelAction.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(180, 25, 26, 41));
        }

        private void UiWindow_Closing(object sender, CancelEventArgs e)
        {
            if (!_isClosing)
                Bootstrapper?.Cancel();
        }

        #region IBootstrapperDialog Methods
        public void ShowBootstrapper() => this.ShowDialog();

        public void CloseBootstrapper()
        {
            _isClosing = true;
            Dispatcher.BeginInvoke(this.Close);
        }

        public void ShowSuccess(string message, Action? callback) => BaseFunctions.ShowSuccess(message, callback);
        #endregion
    }
}