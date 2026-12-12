namespace Bloxstrap.Utility
{
    internal sealed record PlaySession(long Universe, long Place, string? Name, DateTimeOffset Start, DateTimeOffset End);

    internal sealed class PlaytimeRecorder : IDisposable
    {
        private readonly object _gate = new();
        private readonly System.Threading.Timer _timer;
        private ActivityData? _game;
        private DateTimeOffset _start;
        private string? _path;
        private bool _closed;
        private static string Folder => Path.Combine(Paths.Base, "Playtime");

        public PlaytimeRecorder() => _timer = new(_ => { lock (_gate) Save(); }, null, 30000, 30000);

        public void Join(ActivityData game)
        {
            lock (_gate)
            {
                if (_closed || ReferenceEquals(_game, game)) return;
                Save();
                _game = game;
                _start = DateTimeOffset.UtcNow;
                _path = Path.Combine(Folder, $"{Guid.NewGuid():N}.json");
                Save();
            }
        }

        private void Save()
        {
            if (_game is null || _path is null) return;
            try
            {
                var session = new PlaySession(_game.UniverseId, _game.PlaceId,
                    _game.UniverseDetails?.Data?.Name ?? UniverseDetails.LoadFromCache(_game.UniverseId)?.Data?.Name,
                    _start, DateTimeOffset.UtcNow);
                Directory.CreateDirectory(Folder);
                File.WriteAllText(_path + ".tmp", JsonSerializer.Serialize(session));
                File.Move(_path + ".tmp", _path, true);
            }
            catch (Exception ex) { App.Logger.WriteException("Playtime", ex); }
        }

        public void Leave()
        {
            lock (_gate)
            {
                Save();
                _game = null;
            }
        }

        public void Dispose()
        {
            lock (_gate)
            {
                _closed = true;
                Leave();
                _timer.Dispose();
            }
        }

        public static List<PlaySession> Read()
        {
            var sessions = new List<PlaySession>();
            if (!Directory.Exists(Folder)) return sessions;
            foreach (string path in Directory.GetFiles(Folder, "*.json"))
            {
                try
                {
                    using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                    var item = JsonSerializer.Deserialize<PlaySession>(file);
                    if (item != null && item.End > item.Start) sessions.Add(item);
                }
                catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
                { App.Logger.WriteException("Playtime", ex); }
            }
            return sessions;
        }

        public static double HoursIn(IEnumerable<PlaySession> sessions, DateTimeOffset start, DateTimeOffset end) =>
            sessions.Sum(s => Math.Max(0, ((s.End < end ? s.End : end) - (s.Start > start ? s.Start : start)).TotalHours));
    }
}
