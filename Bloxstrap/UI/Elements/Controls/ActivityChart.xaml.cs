using System.Windows;
using System.Windows.Controls;

namespace Bloxstrap.UI.Elements.Controls;

public partial class ActivityChart : UserControl
{
    public ActivityChart()
    {
        InitializeComponent();
        Loaded += LoadPlaytime;
    }

    public bool Compact { get; set; }

    private List<PlaySession> _sessions = new();

    private async void LoadPlaytime(object sender, RoutedEventArgs e)
    {
        Details.Visibility = Compact ? Visibility.Collapsed : Visibility.Visible;
        try
        {
            _sessions = await Task.Run(PlaytimeRecorder.Read);
            DrawPeriods();
            if (Compact)
                return;

            var games = _sessions.GroupBy(s => s.Universe > 0 ? $"Universe {s.Universe}" : $"Place {s.Place}")
                .Select(g => new
                {
                    Name = g.Select(s => s.Name).FirstOrDefault(n => !string.IsNullOrEmpty(n)) ?? g.Key,
                    Hours = g.Sum(s => (s.End - s.Start).TotalHours)
                })
                .OrderByDescending(g => g.Hours);
            GameTotals.Text = _sessions.Count == 0 ? Strings.Player_NoSessions :
                string.Join(Environment.NewLine, games.Select(g => $"{g.Name}   {g.Hours:0.00} {Strings.Player_Hours}"));
        }
        catch (Exception ex)
        {
            Details.Visibility = Visibility.Visible;
            GameTotals.Text = ex.Message;
        }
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
            return new { Label = start.ToString(weeks ? "dd.MM" : "ddd"), Hours = PlaytimeRecorder.HoursIn(_sessions, start, start.AddDays(span)) };
        }).ToList();
        double max = Math.Max(0.01, periods.Max(p => p.Hours));
        var total = TimeSpan.FromHours(periods.Sum(p => p.Hours));
        Total.Text = $"{(int)total.TotalHours}:{total.Minutes:00}";
        ActivityBars.ItemsSource = periods.Select(p => new
        {
            p.Label,
            Height = Math.Max(2, p.Hours / max * 114),
            Opacity = p.Hours == 0 ? 0.22 : p.Hours == max ? 1 : 0.6,
            Duration = $"{p.Hours:0.00} {Strings.Player_Hours}"
        });
    }

}
