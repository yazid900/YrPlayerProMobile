using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using YrPlayerProMobile.Models;

namespace YrPlayerProMobile.Services;

/// <summary>Disk cache for loaded playlists. Files are named by a hash of the identity,
/// so no MAC, key, or playlist credentials are written to disk in plain text.</summary>
public sealed class CacheService
{
    private string CacheDirectory => Path.Combine(FileSystem.AppDataDirectory, "cache");

    public bool TryLoad(string key, out List<Channel> channels)
    {
        channels = [];
        var path = PathFor(key);
        if (!File.Exists(path)) return false;

        try
        {
            using var stream = File.OpenRead(path);
            var loaded = JsonSerializer.Deserialize<List<Channel>>(stream);
            if (loaded is null || loaded.Count == 0) return false;
            channels = loaded;
            return true;
        }
        catch
        {
            return false;
        }
    }

    public void Save(string key, List<Channel> channels)
    {
        try
        {
            var path = PathFor(key);
            Directory.CreateDirectory(CacheDirectory);
            var temp = path + ".tmp";
            using (var stream = File.Create(temp))
                JsonSerializer.Serialize(stream, channels);
            File.Move(temp, path, true);
        }
        catch
        {
            // A full or locked disk must never stop playback.
        }
    }

    public void RemoveMissing(IEnumerable<string> validKeys)
    {
        try
        {
            var valid = validKeys.Select(FileNameFor)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            if (!Directory.Exists(CacheDirectory)) return;

            foreach (var file in Directory.GetFiles(CacheDirectory, "*.json"))
            {
                if (!valid.Contains(Path.GetFileName(file)))
                    File.Delete(file);
            }
        }
        catch
        {
            // Cache cleanup is best-effort.
        }
    }

    public void Clear()
    {
        try
        {
            if (Directory.Exists(CacheDirectory))
                Directory.Delete(CacheDirectory, true);
        }
        catch
        {
            // Ignore cleanup failures.
        }
    }

    private string PathFor(string key) => Path.Combine(CacheDirectory, FileNameFor(key));

    private static string FileNameFor(string key)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key))) + ".json";
}
