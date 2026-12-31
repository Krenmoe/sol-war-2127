using System.Text.Json;
using System.Text.Json.Serialization;

namespace SolWar.Core;

public static class CampaignStore
{
    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };

    public static string DefaultDirectory()
    {
        var root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrWhiteSpace(root))
        {
            root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "share");
        }

        return Path.Combine(root, "SolWar2127");
    }

    public static string Save(GameState state, string? directory = null, string? fileName = null)
    {
        directory ??= DefaultDirectory();
        Directory.CreateDirectory(directory);
        fileName ??= $"campaign-{DateTime.UtcNow:yyyyMMdd-HHmmss}.json";
        var path = Path.Combine(directory, fileName);
        var json = JsonSerializer.Serialize(state, JsonOptions);
        File.WriteAllText(path, json);
        return path;
    }

    public static GameState Load(string path)
    {
        var json = File.ReadAllText(path);
        var state = JsonSerializer.Deserialize<GameState>(json, JsonOptions)
                    ?? throw new InvalidOperationException("Save file was empty.");
        CampaignSetup.EnsurePlayers(state);
        return state;
    }

    public static string Serialize(GameState state) => JsonSerializer.Serialize(state, JsonOptions);

    public static GameState Deserialize(string json) =>
        DeserializeCore(json);

    private static GameState DeserializeCore(string json)
    {
        var state = JsonSerializer.Deserialize<GameState>(json, JsonOptions)
                    ?? throw new InvalidOperationException("Save payload was empty.");
        CampaignSetup.EnsurePlayers(state);
        return state;
    }

    public static IReadOnlyList<string> ListSaves(string? directory = null)
    {
        directory ??= DefaultDirectory();
        if (!Directory.Exists(directory))
        {
            return [];
        }

        return Directory.GetFiles(directory, "*.json").OrderByDescending(File.GetLastWriteTimeUtc).ToArray();
    }
}
