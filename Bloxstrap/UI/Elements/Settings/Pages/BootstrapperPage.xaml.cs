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
using Bloxstrap.AppData;
using Bloxstrap.RobloxInterfaces;
using Microsoft.Win32;

namespace Bloxstrap.UI.Elements.Settings.Pages
{
    /// <summary>
    /// Interaction logic for BehaviourPage.xaml
    /// </summary>
    public partial class BehaviourPage
    {
        public BehaviourPage()
        {
            DataContext = new BehaviourViewModel();
            InitializeComponent();
            Loaded += (_, _) =>
            {
                var player = new RobloxPlayerData();
                PinInstalled.IsEnabled = Models.Persistable.Settings.IsPlayerVersionId(player.DistributionState.VersionGuid)
                    && File.Exists(player.ExecutablePath);
                History.ItemsSource = player.DistributionState.PlayerLaunchHistory
                    .Where(entry => Models.Persistable.Settings.IsPlayerVersionId(entry.Key))
                    .OrderByDescending(entry => entry.Value)
                    .Select(entry => new { Id = entry.Key, Label = $"{entry.Key} · {entry.Value.ToLocalTime():g}" })
                    .ToList();
                History.SelectedIndex = History.HasItems ? 0 : -1;
            };
        }

        private void PinInstalledClick(object sender, RoutedEventArgs e) =>
            VersionInput.SetCurrentValue(TextBox.TextProperty, App.PlayerState.Prop.VersionGuid);

        private void RestoreClick(object sender, RoutedEventArgs e)
        {
            if (History.SelectedValue is string id)
                VersionInput.SetCurrentValue(TextBox.TextProperty, id);
        }

        private int _editNumber;

        private async void ClearCacheClick(object sender, RoutedEventArgs e)
        {
            CacheButton.IsEnabled = false;
            try
            {
                if (GlobalSettingsManager.IsRobloxRunning() || GlobalSettingsManager.IsRobloxRunning("RobloxStudioBeta"))
                {
                    CacheStatus.Text = Strings.Player_CloseFirst;
                    return;
                }
                var result = await Task.Run(RobloxCache.Clear);
                CacheStatus.Text = string.Format(Strings.Player_CacheResult, result.Bytes / 1048576d, result.Skipped);
            }
            catch (Exception ex) { CacheStatus.Text = ex.Message; }
            finally { CacheButton.IsEnabled = true; }
        }

        private List<PlaySession> _sessions = new();

        private async void LoadPlaytime(object sender, RoutedEventArgs e)
        {
            try
            {
                _sessions = await Task.Run(PlaytimeRecorder.Read);
                var games = _sessions.GroupBy(s => s.Universe > 0 ? $"Universe {s.Universe}" : $"Place {s.Place}")
                    .Select(g => new { Name = g.Select(s => s.Name).FirstOrDefault(n => !string.IsNullOrEmpty(n)) ?? g.Key,
                        Hours = g.Sum(s => (s.End - s.Start).TotalHours) }).OrderByDescending(g => g.Hours);
                GameTotals.Text = _sessions.Count == 0 ? Strings.Player_NoSessions :
                    string.Join(Environment.NewLine, games.Select(g => $"{g.Name}   {g.Hours:0.00} {Strings.Player_Hours}"));
                DrawPeriods();
            }
            catch (Exception ex) { GameTotals.Text = ex.Message; }
        }

        private void ChangePeriod(object sender, SelectionChangedEventArgs e) => DrawPeriods();

        private void DrawPeriods()
        {
            if (ActivityBars == null) return;
            bool weeks = Periods.SelectedIndex == 1;
            DateTime last = DateTime.Today;
            if (weeks) last = last.AddDays(-(((int)last.DayOfWeek + 6) % 7));
            int span = weeks ? 7 : 1;
            var periods = Enumerable.Range(0, weeks ? 8 : 7).Reverse().Select(offset =>
            {
                var start = last.AddDays(-offset * span);
                return new { Label = start.ToString("d MMM"), Hours = PlaytimeRecorder.HoursIn(_sessions, start, start.AddDays(span)) };
            }).ToList();
            double max = Math.Max(0.01, periods.Max(p => p.Hours));
            ActivityBars.ItemsSource = periods.Select(p => new { p.Label, p.Hours, Maximum = max, Duration = $"{p.Hours:0.00} {Strings.Player_Hours}" });
        }

        private void VersionChanged(object sender, TextChangedEventArgs e)
        {
            _editNumber++;
            if (CheckResult != null)
                CheckResult.Text = "";
        }

        private async void CheckVersionClick(object sender, RoutedEventArgs e)
        {
            string id = VersionInput.Text.Trim().ToLowerInvariant();
            if (!Models.Persistable.Settings.IsPlayerVersionId(id))
            {
                CheckResult.Text = Strings.Menu_Behaviour_PlayerVersion_Invalid;
                return;
            }

            int edit = _editNumber;
            CheckVersion.IsEnabled = false;
            CheckResult.Text = Strings.Menu_Behaviour_PlayerVersion_Checking;
            string result;
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\ROBLOX Corporation\Environments\RobloxPlayer\Channel");
                string? channel = App.LaunchSettings.ChannelFlag.Data;
                if (string.IsNullOrEmpty(channel) && Deployment.IsChannelName(App.Settings.Prop.PlayerChannel))
                    channel = Deployment.NormalizeChannel(App.Settings.Prop.PlayerChannel);
                if (string.IsNullOrEmpty(channel))
                    channel = key?.GetValue("www.roblox.com") as string;
                if (string.IsNullOrEmpty(channel))
                    channel = Deployment.DefaultChannel;

                if (string.IsNullOrEmpty(Deployment.BaseUrl) && await Deployment.InitializeConnectivity() is Exception error)
                    throw error;
                var url = Deployment.GetLocation($"/{id}-rbxPkgManifest.txt");
                using var response = await App.HttpClient.GetAsync(url);
                if (response.StatusCode == HttpStatusCode.NotFound)
                    result = Strings.Menu_Behaviour_PlayerVersion_Missing;
                else
                {
                    response.EnsureSuccessStatusCode();
                    var manifest = new PackageManifest(await response.Content.ReadAsStringAsync());
                    if (!manifest.Exists(package => package.Name == "RobloxApp.zip"))
                        result = string.Format(Strings.Menu_Behaviour_PlayerVersion_NoPlayer, id);
                    else
                    {
                        var current = await Deployment.GetInfo(channel);
                        result = string.Equals(id, current.VersionGuid, StringComparison.OrdinalIgnoreCase)
                            ? string.Format(Strings.Menu_Behaviour_PlayerVersion_Current, channel)
                            : string.Format(Strings.Menu_Behaviour_PlayerVersion_Other, channel, current.VersionGuid);
                    }
                }
            }
            catch (Exception ex)
            {
                result = string.Format(Strings.Menu_Behaviour_PlayerVersion_Failed, ex.Message);
            }
            finally
            {
                CheckVersion.IsEnabled = true;
            }
            if (edit == _editNumber)
                CheckResult.Text = result;
        }
    }
}
