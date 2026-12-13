using System.Security.Cryptography;

namespace Bloxstrap.Utility;

internal static class DogeUpdate
{
    internal static GithubReleaseAsset? AssetFor(GithubRelease release) =>
        release.Assets?.FirstOrDefault(a => string.Equals(a.Name, $"DogeStrap-{release.TagName}.exe", StringComparison.OrdinalIgnoreCase));

    internal static bool IsNewer(GithubRelease release) =>
        Utilities.CompareVersions(App.Version, release.TagName) == VersionComparison.LessThan;

    internal static bool AnotherInstanceRunning()
    {
        var processes = Process.GetProcessesByName(App.ProjectName);
        try { return processes.Any(p => p.Id != Environment.ProcessId); }
        finally
        {
            foreach (var process in processes)
                process.Dispose();
        }
    }

    internal static async Task<string> Download(GithubRelease release)
    {
        var asset = AssetFor(release) ?? throw new InvalidDataException("Missing DogeStrap executable");
        if (asset.Digest is not { Length: 71 } digest || !digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Missing or invalid GitHub SHA-256 digest");

        Directory.CreateDirectory(Paths.TempUpdates);
        string destination = Path.Combine(Paths.TempUpdates, asset.Name);
        string temporary = destination + $".{Guid.NewGuid():N}.download";
        try
        {
            App.Logger.WriteLine("DogeUpdate", $"Downloading {release.TagName}...");
            using var response = await App.HttpClient.GetAsync(asset.BrowserDownloadUrl);
            response.EnsureSuccessStatusCode();
            await using (var file = new FileStream(temporary, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None))
            {
                await response.Content.CopyToAsync(file);
                file.Position = 0;
                string actual = Convert.ToHexString(await SHA256.HashDataAsync(file));
                if (!string.Equals(actual, digest[7..], StringComparison.OrdinalIgnoreCase))
                    throw new ChecksumFailedException($"Updater asset checksum mismatch for {asset.Name}");
            }
            File.Move(temporary, destination, true);
            return destination;
        }
        finally
        {
            File.Delete(temporary);
        }
    }
}
