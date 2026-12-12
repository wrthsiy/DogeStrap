namespace Bloxstrap.Utility
{
    internal static class RobloxCache
    {
        public static (long Bytes, int Skipped) Clear()
        {
            string temp = Path.GetFullPath(Path.GetTempPath());
            string roblox = Path.Combine(temp, "Roblox");
            string cache = Path.Combine(roblox, "cache");
            foreach (string dir in new[] { roblox, cache })
            {
                if (!Directory.Exists(dir)) return (0, 0);
                if (File.GetAttributes(dir).HasFlag(FileAttributes.ReparsePoint))
                    throw new IOException($"Unexpected link: {dir}");
            }
            long bytes = 0;
            int skipped = 0;
            var pending = new Stack<DirectoryInfo>();
            pending.Push(new DirectoryInfo(cache));
            while (pending.TryPop(out var directory))
            {
                try
                {
                    foreach (var item in directory.GetFileSystemInfos())
                    {
                        if (item.Attributes.HasFlag(FileAttributes.ReparsePoint)) { skipped++; continue; }
                        if (item is DirectoryInfo child) { pending.Push(child); continue; }
                        try
                        {
                            long length = ((FileInfo)item).Length;
                            item.Delete();
                            bytes += length;
                        }
                        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { skipped++; }
                    }
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { skipped++; }
            }
            return (bytes, skipped);
        }
    }
}
