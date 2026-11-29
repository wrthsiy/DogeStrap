namespace Bloxstrap.Utility
{
    internal static class PlayerLighting
    {
        private const string DisabledPrefix = ".dogestrap-disabled-";

        public static bool UpdateTextures(string playerDirectory, bool enabled)
        {
            string root = Path.Combine(playerDirectory, "PlatformContent", "pc", "textures");
            if (!Directory.Exists(root))
                return true;

            string pattern = enabled ? "brdfLUT.*" : DisabledPrefix + "brdfLUT.*";
            var options = new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint, IgnoreInaccessible = false };
            try
            {
                foreach (string source in Directory.GetFiles(root, pattern, options))
                {
                    string name = Path.GetFileName(source);
                    string targetName = enabled ? DisabledPrefix + name : name.Substring(DisabledPrefix.Length);
                    string target = Path.Combine(Path.GetDirectoryName(source)!, targetName);
                    File.Move(source, target);
                }
                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                App.Logger.WriteException(nameof(PlayerLighting), ex);
                return false;
            }
        }
    }
}
