using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Bloxstrap.UI.ViewModels.Dialogs;
using Bloxstrap.UI.ViewModels.Installer;
using Wpf.Ui.Mvvm.Interfaces;

namespace Bloxstrap.UI.Elements.Dialogs
{
    /// <summary>
    /// Interaction logic for LaunchMenuDialog.xaml
    /// </summary>
    public partial class LaunchMenuDialog
    {
        public NextAction CloseAction = NextAction.Terminate;

        public LaunchMenuDialog()
        {
            var viewModel = new LaunchMenuViewModel();
            viewModel.CloseWindowRequest += (_, closeAction) =>
            {
                CloseAction = closeAction;
                Close();
            };

            DataContext = viewModel;

            InitializeComponent();
            if (App.Settings.Prop.QuickGames is { IsValid: true } pack)
            {
                CollectionName.Text = pack.Name;
                GamePicker.ItemsSource = pack.Games;
                GamePicker.SelectedIndex = 0;
                QuickPanel.Visibility = Visibility.Visible;
            }
        }

        private void LaunchGame(object sender, RoutedEventArgs e)
        {
            if (GamePicker.SelectedItem is not GameShortcut game || game.PlaceId <= 0)
                return;
            if (Owner == null)
            {
                App.LaunchSettings.SelectGame(game);
                CloseAction = NextAction.LaunchRoblox;
            }
            else
            {
                Settings.MainWindow.StartPlayer(game.Link);
            }
            Close();
        }
    }
}
