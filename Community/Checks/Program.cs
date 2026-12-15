using System.IO;
using System.Windows;
using Bloxstrap;
using Bloxstrap.Models;
using Bloxstrap.Models.APIs.GitHub;
using Bloxstrap.UI;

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

        GithubRelease[] releases = [Release("v1.6.2"), Release("v1.9.0", true), Release("v1.7.0")];
        Check(App.SelectRelease(releases)?.TagName == "v1.7.0", "Updates across minor versions");
        Check(App.SelectRelease([.. releases, Release("v2.0.0")])?.TagName == "v2.0.0", "Updates across major versions");
        foreach (var (month, day, expected) in new (int, int, string?)[]
        {
            (12, 14, null), (12, 15, "NewYear"), (1, 10, "NewYear"), (1, 11, null),
            (3, 1, "Spring"), (5, 1, null), (8, 31, "Summer"), (10, 15, "Halloween"), (11, 2, null)
        })
            Check(LandscapeTheme.Season(new DateTime(2027, month, day)) == expected, $"Calendar {month}/{day}");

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
