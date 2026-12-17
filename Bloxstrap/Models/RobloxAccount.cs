namespace Bloxstrap.Models;

internal sealed record RobloxAccount(string ProfileName, long AvatarUserId)
{
    internal const int Maximum = 5;
    private static string FileName => Path.Combine(Paths.Base, "RobloxAccounts.json");
    private static readonly object Lock = new();

    internal static List<RobloxAccount> Read()
    {
        lock (Lock)
        {
            try
            {
                if (File.Exists(FileName))
                {
                    var accounts = JsonSerializer.Deserialize<List<RobloxAccount>>(File.ReadAllText(FileName));
                    if (accounts is not null && accounts.Count <= Maximum &&
                        accounts.All(x => Valid(x.ProfileName, x.AvatarUserId)) &&
                        accounts.Select(x => x.ProfileName).Distinct(StringComparer.Ordinal).Count() == accounts.Count)
                        return accounts;
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException) { }

            // Reuse the two original Chromium profiles so existing sign-ins remain available.
            var defaults = new List<RobloxAccount> { new("DogeMain", RobloxWeb.LegacyAvatar(false)), new("DogeAlt", RobloxWeb.LegacyAvatar(true)) };
            Write(defaults);
            return defaults;
        }
    }

    internal static RobloxAccount? Add()
    {
        lock (Lock)
        {
            var accounts = Read();
            if (accounts.Count >= Maximum) return null;
            var account = new RobloxAccount("DogeAccount" + Guid.NewGuid().ToString("N"), 0);
            accounts.Add(account);
            Write(accounts);
            return account;
        }
    }

    internal static bool Remove(string profileName)
    {
        lock (Lock)
        {
            var accounts = Read();
            if (!accounts.RemoveAll(x => x.ProfileName == profileName).Equals(1)) return false;
            Write(accounts);
            return true;
        }
    }

    internal static bool SetAvatar(string profileName, long id)
    {
        lock (Lock)
        {
            var accounts = Read();
            int index = accounts.FindIndex(x => x.ProfileName == profileName);
            if (index < 0 || id < 0) return false;
            accounts[index] = accounts[index] with { AvatarUserId = id };
            Write(accounts);
            return true;
        }
    }

    private static bool Valid(string profile, long id) =>
        (profile is "DogeMain" or "DogeAlt" || Regex.IsMatch(profile, "^DogeAccount[0-9a-f]{32}$")) && id >= 0;

    private static void Write(List<RobloxAccount> accounts)
    {
        Directory.CreateDirectory(Paths.Base);
        string temp = FileName + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(accounts, new JsonSerializerOptions { WriteIndented = true }));
        File.Move(temp, FileName, true);
    }
}
