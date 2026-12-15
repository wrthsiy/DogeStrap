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
using System.Windows.Navigation;
using System.Windows.Shapes;

using Bloxstrap.UI.ViewModels.Settings;

namespace Bloxstrap.UI.Elements.Settings.Pages
{
    /// <summary>
    /// Interaction logic for ShortcutsPage.xaml
    /// </summary>
    public partial class ShortcutsPage
    {
        public ShortcutsPage()
        {
            DataContext = new ShortcutsViewModel();
            InitializeComponent();
            RefreshGames();
        }

        private void RefreshGames()
        {
            var pack = App.Settings.Prop.QuickGames;
            ResetGames.IsEnabled = pack != null;
            GamesSummary.Text = pack is { IsValid: true } ? $"{pack.Name} ({pack.Games.Length})" : "—";
        }

        private void ClearGames(object sender, RoutedEventArgs e)
        {
            App.Settings.Prop.QuickGames = null;
            RefreshGames();
        }

        private void ImportGames(object sender, RoutedEventArgs e)
        {
            var picker = new Microsoft.Win32.OpenFileDialog { Filter = "DogeStrap (*.dogegames)|*.dogegames" };
            if (picker.ShowDialog(Window.GetWindow(this)) != true)
                return;
            try
            {
                App.Settings.Prop.QuickGames = GameCollection.Read(picker.FileName);
                RefreshGames();
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("Shortcuts::ImportGames", ex);
                Frontend.ShowMessageBox(Strings.GamesError, MessageBoxImage.Warning);
            }
        }
    }
}
