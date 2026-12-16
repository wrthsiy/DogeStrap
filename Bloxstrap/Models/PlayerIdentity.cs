namespace Bloxstrap.Models;

// Only the latest public player ID is retained, and only after explicit opt-in.
internal sealed record PlayerIdentity(long UserId, int WatcherId)
{
    private static string FileName => Path.Combine(Paths.Base, "PlayerBadge.json");
    internal static bool Enabled => File.Exists(FileName);

    internal static ProcessStartInfo? Browser(bool alt)
    {
        // Edge can ignore the selected directory on managed devices. Do not silently use the default profile.
        const string policy = @"SOFTWARE\Policies\Microsoft\Edge";
        using var machine = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(policy);
        using var user = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(policy);
        if (machine?.GetValue("UserDataDir") != null || user?.GetValue("UserDataDir") != null)
            return null;

        var roots = new[] { Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), Paths.LocalAppData };
        var exe = roots.Where(Path.IsPathFullyQualified)
            .Select(root => Path.Combine(root, "Microsoft", "Edge", "Application", "msedge.exe"))
            .FirstOrDefault(File.Exists);
        return exe == null ? null : BrowserCommand(exe, alt);
    }

    internal static ProcessStartInfo BrowserCommand(string exe, bool alt)
    {
        var folder = Path.Combine(Paths.LocalAppData, "DogeStrapWeb", alt ? "Alt" : "Main");
        var launch = new ProcessStartInfo(exe) { UseShellExecute = false };
        launch.ArgumentList.Add($"--user-data-dir={folder}");
        launch.ArgumentList.Add("https://www.roblox.com/home");
        return launch;
    }

    internal bool IsLive
    {
        get
        {
            if (WatcherId <= 0) return false;
            try
            {
                using var watcher = Process.GetProcessById(WatcherId);
                using var current = Process.GetCurrentProcess();
                return watcher.ProcessName == current.ProcessName && watcher.StartTime.ToUniversalTime() <= File.GetLastWriteTimeUtc(FileName);
            }
            catch (Exception) { return false; }
        }
    }

    internal static void SetEnabled(bool enabled)
    {
        try
        {
            if (enabled)
            {
                Directory.CreateDirectory(Paths.Base);
                using var file = new FileStream(FileName, FileMode.OpenOrCreate, FileAccess.Write, FileShare.Read);
            }
            else File.Delete(FileName);
        }
        catch (Exception ex) { App.Logger.WriteException(nameof(PlayerIdentity), ex); }
    }

    internal static PlayerIdentity? Read()
    {
        if (!Enabled) return null;
        try
        {
            using var file = new FileStream(FileName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            if (file.Length is 0 or > 256) return null;
            return JsonSerializer.Deserialize<PlayerIdentity>(file) is { UserId: > 0 } item ? item : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        { return null; }
    }

    internal static void Join(long id) => Save(new(id, Environment.ProcessId));

    internal static void Leave()
    {
        if (Read() is { } previous && previous.WatcherId == Environment.ProcessId)
            Save(previous with { WatcherId = 0 });
    }

    private static void Save(PlayerIdentity identity)
    {
        if (!Enabled) return;
        try
        {
            // Open only an existing file so a running watcher cannot undo an opt-out.
            using var file = new FileStream(FileName, FileMode.Open, FileAccess.Write, FileShare.Read | FileShare.Delete);
            file.SetLength(0);
            if (identity.UserId > 0) JsonSerializer.Serialize(file, identity);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        { App.Logger.WriteException(nameof(PlayerIdentity), ex); }
    }
}
