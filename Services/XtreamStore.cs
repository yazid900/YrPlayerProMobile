using System.Text.Json;
using YrPlayerProMobile.Models;

namespace YrPlayerProMobile.Services;

/// <summary>مصادر Xtream التي يضيفها المستخدم من داخل التطبيق وتُحفظ محلياً.</summary>
public static class XtreamStore
{
    private const string Key = "xtream_sources";

    public static List<RemotePlaylist> Load()
    {
        try
        {
            var json = Preferences.Get(Key, "[]");
            return string.IsNullOrWhiteSpace(json)
                ? []
                : JsonSerializer.Deserialize<List<RemotePlaylist>>(json) ?? [];
        }
        catch
        {
            return [];
        }
    }

    public static void Save(RemotePlaylist playlist)
    {
        var items = Load();
        var index = items.FindIndex(x => x.XtreamServer == playlist.XtreamServer &&
                                         x.XtreamUser == playlist.XtreamUser);
        if (index >= 0) items[index] = playlist;
        else items.Add(playlist);
        Preferences.Set(Key, JsonSerializer.Serialize(items));
    }
}