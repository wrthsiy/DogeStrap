using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Windows.Media.Imaging;

namespace Bloxstrap.UI;

// A theme is data only. No URLs, filesystem paths, XAML or executable entry points.
internal static class ThemePack
{
    private const int Limit = 12 * 1024 * 1024;
    private const string Prefix = "pack-";
    private static string Folder => Path.Combine(Paths.Base, "CommunityThemes");
    private sealed record Manifest(int Version, string Name, string Author, string Button, string Highlight, byte[] Png);
    internal record Entry(string Id, string Label);
    private static LandscapeTheme.Option? _active;

    private static byte[] Read(string path)
    {
        using var stream = File.OpenRead(path);
        if (stream.Length is <= 0 or > Limit)
            throw new InvalidDataException();
        var data = new byte[stream.Length];
        stream.ReadExactly(data);
        return data;
    }

    private static Manifest Decode(byte[] data)
    {
        var pack = JsonSerializer.Deserialize<Manifest>(data, new JsonSerializerOptions
        {
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
        }) ?? throw new InvalidDataException();
        if (pack.Version != 1 || string.IsNullOrWhiteSpace(pack.Name) || pack.Name.Length > 60 ||
            pack.Author == null || pack.Author.Length > 60 || (pack.Name + pack.Author).Any(char.IsControl) ||
            !Regex.IsMatch(pack.Button ?? "", @"\A#[a-fA-F0-9]{6}\z") ||
            !Regex.IsMatch(pack.Highlight ?? "", @"\A#[a-fA-F0-9]{6}\z") ||
            pack.Png is not { Length: >= 33 } png ||
            BinaryPrimitives.ReadUInt64BigEndian(png) != 0x89504e470d0a1a0aUL ||
            BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(16)) is 0 or > 4096 ||
            BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(20)) is 0 or > 4096)
            throw new InvalidDataException();
        return pack;
    }

    private static string Label(Manifest pack) => string.IsNullOrEmpty(pack.Author)
        ? pack.Name : $"{pack.Name} · {pack.Author}";

    private static LandscapeTheme.Option Build(string id, Manifest pack)
    {
        using var stream = new MemoryStream(pack.Png);
        var image = new BitmapImage();
        image.BeginInit();
        image.StreamSource = stream;
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.EndInit();
        image.Freeze();
        return new(id, Label(pack), pack.Button, pack.Highlight, image);
    }

    internal static LandscapeTheme.Option? Find(string? id)
    {
        if (id == null || !Regex.IsMatch(id, @"\Apack-[A-F0-9]{64}\z"))
            return null;
        if (_active?.Id == id)
            return _active;
        try
        {
            return _active = Build(id, Decode(Read(Path.Combine(Folder, id + ".dogetheme"))));
        }
        catch (Exception ex)
        {
            App.Logger.WriteException("ThemePack::Load", ex);
            return null;
        }
    }

    internal static List<Entry> Installed()
    {
        var entries = new List<Entry>();
        try
        {
            if (Directory.Exists(Folder))
                foreach (var path in Directory.EnumerateFiles(Folder, "pack-*.dogetheme"))
                {
                    try { entries.Add(new(Path.GetFileNameWithoutExtension(path), Label(Decode(Read(path))))); }
                    catch (Exception ex) { App.Logger.WriteException("ThemePack::Read", ex); }
                }
        }
        catch (Exception ex) { App.Logger.WriteException("ThemePack::List", ex); }
        return entries.OrderBy(x => x.Label).ToList();
    }

    internal static string Import(string path)
    {
        var data = Read(path);
        string id = Prefix + Convert.ToHexString(SHA256.HashData(data));
        var option = Build(id, Decode(data));
        Directory.CreateDirectory(Folder);
        string file = Path.Combine(Folder, id + ".dogetheme");
        string temp = Path.Combine(Folder, Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            File.WriteAllBytes(temp, data);
            File.Move(temp, file, true);
        }
        finally { File.Delete(temp); }
        _active = option;
        return id;
    }

    internal static void Export(string path)
    {
        var current = LandscapeTheme.Current;
        if (current.Custom != null && LandscapeTheme.ActivePhoto == null)
        {
            // Preserve the original credit when sharing an installed pack.
            var original = Read(Path.Combine(Folder, current.Id + ".dogetheme"));
            if (current.Id != Prefix + Convert.ToHexString(SHA256.HashData(original)))
                throw new InvalidDataException();
            File.WriteAllBytes(path, original);
            return;
        }

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(LandscapeTheme.ActivePhoto ?? current.Image));
        using var png = new MemoryStream();
        encoder.Save(png);
        var pack = new Manifest(1, Path.GetFileNameWithoutExtension(path), "", current.Button, current.Highlight, png.ToArray());
        var bytes = JsonSerializer.SerializeToUtf8Bytes(pack);
        if (bytes.Length > Limit)
            throw new InvalidDataException();
        Decode(bytes);
        File.WriteAllBytes(path, bytes);
    }
}
