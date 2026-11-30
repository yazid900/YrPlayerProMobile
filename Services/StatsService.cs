using System.Text.Json;
using YrPlayerProMobile.Models;

namespace YrPlayerProMobile.Services;

public sealed class StatsService
{
    private const string Key = "yrp_channel_views_v1";
    private readonly List<ViewRecord> _records;

    public StatsService()
    {
        _records = Load();
    }

    public void Record(Channel channel)
    {
        if (string.IsNullOrWhiteSpace(channel.Url)) return;
        var record = _records.FirstOrDefault(r =>
            string.Equals(r.Url, channel.Url, StringComparison.OrdinalIgnoreCase));
        if (record is null)
        {
            record = new ViewRecord();
            _records.Add(record);
        }
        record.Name = channel.Name;
        record.Url = channel.Url;
        record.LogoUrl = channel.LogoUrl;
        record.Category = channel.Category;
        record.Count++;
        Save();
    }

    public List<Channel> Top(int limit = 300)
        => _records
            .OrderByDescending(r => r.Count)
            .ThenBy(r => r.Name, StringComparer.CurrentCulture)
            .Take(limit)
            .Select(r => new Channel
            {
                Name = r.Name,
                Url = r.Url,
                LogoUrl = r.LogoUrl,
                Category = r.Category,
                Kind = "Live"
            })
            .ToList();

    private static List<ViewRecord> Load()
    {
        try
        {
            var json = Preferences.Get(Key, "");
            return string.IsNullOrWhiteSpace(json)
                ? []
                : JsonSerializer.Deserialize<List<ViewRecord>>(json) ?? [];
        }
        catch
        {
            return [];
        }
    }

    private void Save()
    {
        try
        {
            Preferences.Set(Key, JsonSerializer.Serialize(_records));
        }
        catch
        {
            // Local statistics are optional; playback must never depend on them.
        }
    }

    private sealed class ViewRecord
    {
        public string Name { get; set; } = "";
        public string Url { get; set; } = "";
        public string LogoUrl { get; set; } = "";
        public string Category { get; set; } = "";
        public int Count { get; set; }
    }
}
