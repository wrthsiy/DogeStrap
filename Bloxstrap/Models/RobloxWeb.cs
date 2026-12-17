namespace Bloxstrap.Models;

internal static class RobloxWeb
{
    internal const string Home = "https://www.roblox.com/home";
    internal static string Game(long id) => id > 0 ? $"https://www.roblox.com/games/{id}" : Home;

    internal static string Profile(bool alt) => alt ? "DogeAlt" : "DogeMain";

    internal static bool IsSite(string? address) =>
        Uri.TryCreate(address, UriKind.Absolute, out var url) &&
        url.Scheme == Uri.UriSchemeHttps && url.IsDefaultPort && url.UserInfo.Length == 0 &&
        url.Host is "www.roblox.com" or "roblox.com";

    internal static bool IsPlayerLink(string address) =>
        address.StartsWith("roblox-player:", StringComparison.OrdinalIgnoreCase) ||
        address.StartsWith("roblox:", StringComparison.OrdinalIgnoreCase);

    internal static long ParseGame(string text) => ParseId(text.Trim(), false);
    internal static long ParseProfile(string address) => ParseId(address, true);

    private static long ParseId(string value, bool profile)
    {
        if (IsSite(value))
        {
            string path = new Uri(value).AbsolutePath;
            string pattern = profile ? @"users/([0-9]+)/profile/?$" : @"games/([0-9]+)(?:/|$)";
            value = Regex.Match(path, @"^/(?:[a-zA-Z]{2}(?:-[a-zA-Z]{2})?/)?" + pattern).Groups[1].Value;
        }
        else if (profile) return 0;
        return long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var id) && id > 0 ? id : 0;
    }

    // Only public avatar labels. Authentication and browser storage stay inside WebView2.
    private static string LabelPath(bool alt) => Path.Combine(Paths.Base, Profile(alt) + ".avatar");

    internal static long LegacyAvatar(bool alt) => ReadAvatar(LabelPath(alt));

    internal static long Avatar(bool alt)
        => LegacyAvatar(alt);

    private static long ReadAvatar(string path)
    {
        try
        {
            var file = new FileInfo(path);
            if (file.Exists && file.Length <= 20 &&
                long.TryParse(File.ReadAllText(file.FullName), NumberStyles.None, CultureInfo.InvariantCulture, out var id) && id > 0)
                return id;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        return 0;
    }

    internal static bool SetAvatar(bool alt, long id)
    {
        try
        {
            if (id > 0)
            {
                Directory.CreateDirectory(Paths.Base);
                File.WriteAllText(LabelPath(alt), id.ToString(CultureInfo.InvariantCulture));
            }
            else File.Delete(LabelPath(alt));
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }

    internal static bool IsValidProfile(string profileName) =>
        profileName is "DogeMain" or "DogeAlt" || Regex.IsMatch(profileName, "^DogeAccount[0-9a-f]{32}$");

    internal static long ParseAuthenticatedUser(string message)
    {
        try
        {
            using var document = JsonDocument.Parse(message);
            var root = document.RootElement;
            return root.TryGetProperty("userId", out var id) && id.TryGetInt64(out long userId) && userId > 0
                ? userId : 0;
        }
        catch (JsonException) { return 0; }
    }
}
