using System.IO;
using System.Windows;
using Bloxstrap;
using Bloxstrap.Models;
using Bloxstrap.Integrations;
using System.Text.Json;
using Bloxstrap.Models.APIs.GitHub;
using Bloxstrap.UI;
using Bloxstrap.UI.Elements.ContextMenu;
using Bloxstrap.UI.Elements.Controls;

internal static class Program
{
    static void Check(bool success, string name)
    {
        if (!success)
            throw new InvalidOperationException(name);
        Console.WriteLine($"OK  {name}");
    }

    static GithubRelease Release(string tag, bool draft = false) => new()
    {
        TagName = tag, Draft = draft,
        Assets = [new GithubReleaseAsset { Name = $"DogeStrap-{tag}.exe" }]
    };

    [STAThread]
    static int Main()
    {
        try { Run(); return 0; }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }

    static void Run()
    {
        _ = new Application();
        var temp = Directory.CreateTempSubdirectory("DogeStrap-Checks-");
        Paths.Initialize(temp.FullName);
        string Sample(string name) => Path.Combine(AppContext.BaseDirectory, name);

        var accounts = RobloxAccount.Read();
        Check(accounts.Count == 2 && accounts[0].ProfileName == "DogeMain" && accounts[1].ProfileName == "DogeAlt",
            "Migrate two existing browser profiles");
        while (RobloxAccount.Read().Count < RobloxAccount.Maximum)
            Check(RobloxAccount.Add() is not null, "Add account up to five");
        Check(RobloxAccount.Add() is null && RobloxAccount.Read().Count == 5, "Enforce five account limit");
        var removable = RobloxAccount.Read()[2];
        Check(RobloxAccount.SetAvatar(removable.ProfileName, 202) && RobloxAccount.Remove(removable.ProfileName) &&
            RobloxAccount.Read().Count == 4 && RobloxAccount.Read().All(x => x.ProfileName != removable.ProfileName),
            "Remove account from quick access");

        Check(!PlayerIdentity.Enabled, "Avatar is opt-in");
        PlayerIdentity.Join(101);
        Check(PlayerIdentity.Read() == null, "No identity without consent");
        PlayerIdentity.SetEnabled(true);
        PlayerIdentity.Join(101);
        Check(PlayerIdentity.Read() is { UserId: 101, IsLive: true }, "Current player");
        PlayerIdentity.Leave();
        Check(PlayerIdentity.Read() is { UserId: 101, IsLive: false }, "Last player after leaving");
        PlayerIdentity.Join(202);
        Check(PlayerIdentity.Read()?.UserId == 202, "Latest player replaces previous ID");
        PlayerIdentity.SetEnabled(false);
        PlayerIdentity.Join(303);
        Check(!PlayerIdentity.Enabled && PlayerIdentity.Read() == null, "Opt-out survives running watcher");
        Check(RobloxWeb.Profile(false) != RobloxWeb.Profile(true), "Separate embedded profiles");
        Check(RobloxWeb.Game(0) == RobloxWeb.Home && RobloxWeb.ParseGame(" 192800 ") == 192800 &&
            RobloxWeb.ParseGame("https://www.roblox.com/ru/games/192800/Test") == 192800, "Game ID or link");
        Check(RobloxWeb.ParseGame("https://roblox.com.invalid/games/1") == 0 &&
            !RobloxWeb.IsSite("http://roblox.com") && !RobloxWeb.IsSite("https://roblox.com:4000/") &&
            !RobloxWeb.IsPlayerLink("file:abc"), "Restrict navigation");
        Check(RobloxWeb.ParseProfile("https://www.roblox.com/users/123/profile") == 123 &&
            RobloxWeb.ParseProfile("123") == 0, "Avatar from public profile only");
        Check(RobloxWeb.ParseAuthenticatedUser("{\"userId\":42}") == 42 &&
            RobloxWeb.ParseAuthenticatedUser("not-json") == 0, "Authenticated Roblox account response");
        Check(RobloxWeb.SetAvatar(false, 101) && RobloxWeb.SetAvatar(true, 202) &&
            RobloxWeb.Avatar(false) == 101 && RobloxWeb.SetAvatar(false, 0) &&
            RobloxWeb.Avatar(false) == 0 && RobloxWeb.Avatar(true) == 202, "Independent avatar labels");

        GithubRelease[] releases = [Release("v1.6.2"), Release("v1.9.0", true), Release("v1.7.0")];
        Check(App.SelectRelease(releases)?.TagName == "v1.7.0", "Updates across minor versions");
        Check(App.SelectRelease([.. releases, Release("v2.0.0")])?.TagName == "v2.0.0", "Updates across major versions");
        foreach (var (month, day, expected) in new (int, int, string?)[]
        {
            (12, 14, null), (12, 15, "NewYear"), (1, 10, "NewYear"), (1, 11, null),
            (3, 1, "Spring"), (5, 1, null), (8, 31, "Summer"), (10, 15, "Halloween"), (11, 2, null)
        })
            Check(LandscapeTheme.Season(new DateTime(2027, month, day)) == expected, $"Calendar {month}/{day}");

        Check(LandscapeTheme.ResolveEffect(true, "NewYear", null) == "NewYear", "Snow on custom photos");
        Check(LandscapeTheme.ResolveEffect(true, "Auto", "Summer") == "Summer", "Automatic effect");
        Check(LandscapeTheme.ResolveEffect(true, "unknown", "Peaks") == "", "Invalid effect fallback");
        Check(LandscapeTheme.ResolveEffect(false, "Spring", "Summer") == "", "Effects disabled");
        Check(SessionOverlay.Position(0, 800, 600, 236, 42, 16) == (16, 16), "Overlay top left");
        Check(SessionOverlay.Position(1, 800, 600, 236, 42, 16) == (548, 16), "Overlay top right");
        Check(SessionOverlay.Position(2, 800, 600, 236, 42, 16) == (16, 542), "Overlay bottom left");
        Check(SessionOverlay.Position(3, 800, 600, 236, 42, 16) == (548, 542), "Overlay bottom right");
        Check(SessionOverlay.Position(0, 220, 100, 236, 42, 16) == null, "Hide in small windows");
        Check(SessionBadge.FormatTime(new TimeSpan(1, 2, 3, 4)) == "26:03:04", "Timer beyond 24 hours");
        Check(!App.Settings.Prop.ShowSessionOverlay, "Overlay defaults off");

        Check(SessionOverlay.Position(4, 800, 600, 236, 42, 16) == (282, 16), "Top center");
        Check(SessionOverlay.Position(5, 800, 600, 236, 42, 16) == (282, 542), "Bottom center");
        var overlay = new OverlayLayout();
        overlay.Move(.75, .25);
        Check(SessionOverlay.Position(overlay, 1000, 640, 200, 40, 16) == (600, 150), "Free position scales");
        overlay.Move(1.1, -.2);
        Check(overlay.Location == (1, 0), "Keep overlay in window");
        App.Settings.Prop.SessionOverlayCorner = 5;
        Check(OverlayLayout.Current().Anchor == 5, "Keep bottom center across upgrades");
        App.Settings.Prop.SessionOverlayCorner = 1;
        var sample = OverlaySample.Example;
        Check(sample.Format("{if:cpu>80|High|OK}") == "OK", "Conditional text");
        Check(sample.Format("{fps} {if:fps<45|Low|OK}") == "— —", "Retired tokens show unavailable");
        Check(!OverlayWidget.Kinds.Contains("FPS") && new OverlayLayout().Widgets.Select(w => w.Kind)
            .SequenceEqual(["Session", "RAM", "Clock", "CPU"]), "Default overlay and editor omit FPS");
        var legacy = JsonSerializer.Deserialize<Bloxstrap.Models.Persistable.Settings>(
            """{"EstimateWindowFps":true,"Overlay":{"Anchor":5,"Widgets":[{"Kind":"FPS"}]}}""")!;
        Check(legacy.Overlay is { Anchor: 5, Widgets: [{ Kind: "Session" }] }, "Migrate FPS-only settings");
        Check(ActivityWatcher.IsPlayerLog("version_Player_123_last.log"), "Select Player session log");
        Check(!ActivityWatcher.IsPlayerLog("version_Player_123_CrashHandler_last.log"), "Ignore crash handler");
        Check(!ActivityWatcher.IsPlayerLog("Studio.log"), "Ignore Studio log");
        var copiedIcon = Path.Combine(Paths.Base, "icon.png");
        using (var stream = Application.GetResourceStream(new Uri("pack://application:,,,/DogeStrap;component/Resources/TheSVG/clock.png")).Stream)
        using (var icon = File.Create(copiedIcon)) stream.CopyTo(icon);
        overlay.Widgets.Add(OverlayWidget.FromImage(copiedIcon));
        File.Delete(copiedIcon);
        var restored = JsonSerializer.Deserialize<OverlayLayout>(JsonSerializer.Serialize(overlay))!;
        restored.Validate();
        Check(restored.Widgets.Last().Decode().PixelWidth > 0, "Saved layout preserves image");

        Check(LandscapeTheme.Options.All(x => x.Image.PixelWidth > 0), "Embedded landscapes");
        using var studio = Resource.GetStream("DogeStrap.Community.Studio.html");
        using var copy = new MemoryStream();
        studio.CopyTo(copy);
        Check(copy.ToArray().SequenceEqual(File.ReadAllBytes(Sample("Studio.html"))), "Offline creator");

        var games = GameCollection.Read(Sample("Starter.dogegames"));
        Check(games.Games[1].Link == "roblox://experiences/start?placeId=192800", "Game link");
        Check(!(games with { Games = [games.Games[0], games.Games[0]] }).IsValid, "Reject duplicates");
        var settings = App.Settings;
        settings.Prop.CheckForUpdates = false;
        settings.Prop.QuickGames = games;
        settings.Prop.Landscape = "Peaks";
        settings.Save();
        settings.Prop.Landscape = "Summer";
        settings.Save();
        settings.Save();
        File.WriteAllText(settings.FileLocation, "{");
        Check(settings.Load(false) && settings.Prop.Landscape == "Peaks" &&
            settings.Prop.QuickGames?.IsValid == true && File.ReadAllText(settings.FileLocation + ".bak") == "{",
            "Recover previous settings and retain damaged file");

        string pack = ThemePack.Import(Sample("Midnight.dogetheme"));
        settings.Prop.Landscape = pack;
        string file = Path.Combine(temp.FullName, "Roundtrip.dogetheme");
        ThemePack.Export(file);
        Check(ThemePack.Import(file) == pack && ThemePack.Installed().Count == 1, "Theme round trip");
        File.WriteAllText(file, "{}");
        try
        {
            ThemePack.Import(file);
            throw new InvalidOperationException("Invalid theme accepted");
        }
        catch (InvalidDataException) { Console.WriteLine("OK  Invalid theme rejected"); }
        File.Delete(settings.FileLocation);
        settings.Delete();
        Check(!File.Exists(settings.FileLocation + ".previous"), "Remove orphaned settings backup");
        Console.WriteLine($"Test files: {temp.FullName}");
    }
}
