using System.Text.Json.Serialization;

namespace Bloxstrap.Models;

public sealed record GameShortcut(string Name, long PlaceId)
{
    [JsonIgnore] public string Label => $"{Name} · {PlaceId}";
    [JsonIgnore] public string Link => $"roblox://experiences/start?placeId={PlaceId}";
}

public sealed record GameCollection(int Version, string Name, GameShortcut[] Games)
{
    private static bool ValidName(string? name) => !string.IsNullOrWhiteSpace(name)
        && name.Length <= 48 && !name.Any(char.IsControl);

    [JsonIgnore]
    public bool IsValid => Version == 1 && ValidName(Name) && Games is { Length: > 0 and <= 30 }
        && Games.All(g => g is { PlaceId: > 0 } && ValidName(g.Name))
        && Games.Select(g => g.PlaceId).Distinct().Count() == Games.Length;

    public static GameCollection Read(string path)
    {
        using var file = File.OpenRead(path);
        if (file.Length > 32768)
            throw new InvalidDataException();
        var collection = JsonSerializer.Deserialize<GameCollection>(file,
            new JsonSerializerOptions { UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow });
        return collection is { IsValid: true } ? collection : throw new InvalidDataException();
    }
}
