using System.Text.Json;
using System.Text.RegularExpressions;
using YrPlayerProMobile.Models;

namespace YrPlayerProMobile.Services;

public sealed record LoadProgress(int Percent, string Text);

public sealed class PlaylistService
{
    private static readonly HttpClient Provider = CreateClient();

    private static HttpClient CreateClient()
    {
        var handler = new SocketsHttpHandler
        {
            AllowAutoRedirect = true,
            ConnectTimeout = Timeout.InfiniteTimeSpan,
            PooledConnectionLifetime = TimeSpan.FromMinutes(2)
        };
        var client = new HttpClient(handler) { Timeout = Timeout.InfiniteTimeSpan };
        client.DefaultRequestHeaders.TryAddWithoutValidation(
#if IOS
            "User-Agent", "Mozilla/5.0 (iPhone; CPU iPhone OS 17_0 like Mac OS X) YrPlayerPro/1.12");
#else
            "User-Agent", "Mozilla/5.0 (Linux; Android) YrPlayerPro/1.12");
#endif
        return client;
    }

    private static readonly Regex LogoRegex = new(@"tvg-logo=""([^""]+)""",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex GroupRegex = new(@"group-title=""([^""]+)""",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex MovieHintRegex = new(@"\b(vod|movie|film|افلام|أفلام)\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex SeriesHintRegex = new(@"\b(series|serial|مسلسل)\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public async Task<List<Channel>> LoadAsync(
        RemotePlaylist playlist, IProgress<LoadProgress>? progress = null)
    {
        if (playlist.Type.Equals("xtream", StringComparison.OrdinalIgnoreCase) ||
            (!string.IsNullOrWhiteSpace(playlist.XtreamServer) &&
             string.IsNullOrWhiteSpace(playlist.M3uUrl)))
            return await LoadXtreamAllAsync(playlist, progress);

        return await LoadM3uAsync(playlist.M3uUrl, progress);
    }

    private static string ApiUrl(RemotePlaylist p, string action)
    {
        var server = p.XtreamServer.Trim().TrimEnd('/');
        return $"{server}/player_api.php?username={Uri.EscapeDataString(p.XtreamUser)}" +
               $"&password={Uri.EscapeDataString(p.XtreamPassword)}&action={action}";
    }

    private static async Task<HttpResponseMessage> GetProviderAsync(
        string url, HttpCompletionOption completion = HttpCompletionOption.ResponseContentRead)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                var response = await Provider.GetAsync(url, completion);
                response.EnsureSuccessStatusCode();
                return response;
            }
            catch (Exception ex) when (attempt < 3)
            {
                Console.WriteLine($"[YRP] provider attempt {attempt}: {ex.GetType().Name}: {ex.Message}");
                await Task.Delay(600 * attempt);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException(
                    "تعذّر تحميل البيانات من المزوّد (Load_ProviderDown).", ex);
            }
        }
    }

    private static async Task<List<JsonElement>> GetArrayAsync(string url)
    {
        using var response = await GetProviderAsync(url);
        var json = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(json);
        return document.RootElement.ValueKind == JsonValueKind.Array
            ? document.RootElement.Clone().EnumerateArray().ToList()
            : [];
    }

    private static async Task<JsonElement> GetObjectAsync(string url)
    {
        using var response = await GetProviderAsync(url);
        var json = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    private static string Prop(JsonElement element, params string[] names)
    {
        foreach (var name in names)
        {
            if (!element.TryGetProperty(name, out var value) || value.ValueKind == JsonValueKind.Null)
                continue;
            return value.ValueKind == JsonValueKind.Number
                ? value.GetRawText()
                : value.GetString() ?? "";
        }
        return "";
    }

    private static Dictionary<string, string> CategoryNames(List<JsonElement> categories)
    {
        var names = new Dictionary<string, string>();
        foreach (var category in categories)
        {
            var id = Prop(category, "category_id", "id");
            var name = Prop(category, "category_name", "name");
            if (!string.IsNullOrEmpty(id))
                names[id] = string.IsNullOrWhiteSpace(name) ? "غير مصنف" : name;
        }
        return names;
    }

    private async Task<List<Channel>> LoadXtreamAllAsync(
        RemotePlaylist p, IProgress<LoadProgress>? progress)
    {
        if (string.IsNullOrWhiteSpace(p.XtreamServer) ||
            string.IsNullOrWhiteSpace(p.XtreamUser) ||
            string.IsNullOrWhiteSpace(p.XtreamPassword))
            throw new InvalidOperationException("بيانات Xtream غير كاملة.");

        progress?.Report(new LoadProgress(5, "جاري الاتصال..."));
        progress?.Report(new LoadProgress(45, "جاري تحميل القنوات..."));

        var live = await LoadXtreamAsync(p, "live");
        var channels = live.Where(c => c.Kind == "Live").ToList();

        progress?.Report(new LoadProgress(100, $"تم تحميل {channels.Count:N0} قناة"));
        return channels;
    }

    private async Task<List<Channel>> LoadXtreamAsync(RemotePlaylist p, string kind)
    {
        var suffix = kind switch
        {
            "live" => "get_live",
            "vod" => "get_vod",
            _ => "get_series"
        };
        var categoriesTask = GetArrayAsync(ApiUrl(p, suffix + "_categories"));
        var streamsTask = GetArrayAsync(ApiUrl(p, suffix switch
        {
            "get_live" => "get_live_streams",
            "get_vod" => "get_vod_streams",
            _ => "get_series"
        }));
        await Task.WhenAll(categoriesTask, streamsTask);

        var categories = CategoryNames(categoriesTask.Result);
        var result = new List<Channel>();
        foreach (var stream in streamsTask.Result)
        {
            var id = Prop(stream, "stream_id", "series_id", "id");
            if (string.IsNullOrEmpty(id)) continue;

            var name = Prop(stream, "name");
            var categoryId = Prop(stream, "category_id");
            var channel = new Channel
            {
                Name = string.IsNullOrWhiteSpace(name) ? "بدون اسم" : name,
                Category = categories.TryGetValue(categoryId, out var category) ? category : "غير مصنف",
                LogoUrl = kind == "series" ? Prop(stream, "cover", "stream_icon") : Prop(stream, "stream_icon"),
                Kind = kind switch
                {
                    "live" => "Live",
                    "vod" => "Movie",
                    _ => "Series"
                },
                MediaId = id
            };

            if (kind == "live")
                channel.Url = $"{p.XtreamServer.TrimEnd('/')}/live/{p.XtreamUser}/{p.XtreamPassword}/{id}.ts";
            else if (kind == "vod")
            {
                var extension = Prop(stream, "container");
                if (string.IsNullOrWhiteSpace(extension)) extension = "mp4";
                channel.Container = extension;
                channel.Url = $"{p.XtreamServer.TrimEnd('/')}/movie/{p.XtreamUser}/{p.XtreamPassword}/{id}.{extension}";
            }

            result.Add(channel);
        }
        return result;
    }

    public async Task<List<Channel>> LoadEpisodesAsync(RemotePlaylist p, Channel series)
    {
        var episodes = new List<Channel>();
        if (string.IsNullOrWhiteSpace(series.MediaId)) return episodes;

        var root = await GetObjectAsync(ApiUrl(p, "get_series_info&series_id=" +
            Uri.EscapeDataString(series.MediaId)));
        if (!root.TryGetProperty("episodes", out var seasons) || seasons.ValueKind != JsonValueKind.Object)
            return episodes;

        foreach (var season in seasons.EnumerateObject())
        {
            if (season.Value.ValueKind != JsonValueKind.Array) continue;
            foreach (var episode in season.Value.EnumerateArray())
            {
                var id = Prop(episode, "id", "episode_id");
                if (string.IsNullOrEmpty(id)) continue;
                var extension = Prop(episode, "container");
                if (string.IsNullOrWhiteSpace(extension)) extension = "mp4";
                var number = Prop(episode, "episode_num", "episode");
                var title = Prop(episode, "title");

                episodes.Add(new Channel
                {
                    Name = $"S{season.Name} E{number}" + (string.IsNullOrWhiteSpace(title) ? "" : " - " + title),
                    Url = $"{p.XtreamServer.TrimEnd('/')}/series/{p.XtreamUser}/{p.XtreamPassword}/{id}.{extension}",
                    Category = series.Name,
                    LogoUrl = series.LogoUrl,
                    Kind = "Episode",
                    MediaId = id,
                    Container = extension,
                    ParentSeries = series.Name
                });
            }
        }
        return episodes;
    }

    public async Task<List<Channel>> LoadM3uAsync(
        string url, IProgress<LoadProgress>? progress = null)
    {
        if (string.IsNullOrWhiteSpace(url))
            throw new InvalidOperationException("رابط القائمة فارغ.");

        progress?.Report(new LoadProgress(5, "جاري الاتصال..."));
        using var response = await GetProviderAsync(url, HttpCompletionOption.ResponseHeadersRead);
        var total = response.Content.Headers.ContentLength;
        await using var stream = await response.Content.ReadAsStreamAsync();
        using var reader = new StreamReader(stream);

        var channels = new List<Channel>(capacity: 65536);
        Channel? current = null;
        long received = 0;
        var lastPercent = -1;
        string? raw;

        while ((raw = await reader.ReadLineAsync()) != null)
        {
            received += raw.Length + 1L;
            ConsumeM3uLine(raw.Trim(), channels, ref current);

            var percent = total.HasValue && total.Value > 0
                ? Math.Min(95, 5 + (int)(85 * received / total.Value))
                : Math.Min(95, 5 + (int)(85 * received / Math.Max(1d, received + 4000000d)));
            if (percent == lastPercent) continue;
            lastPercent = percent;
            progress?.Report(new LoadProgress(percent, $"جاري التحميل... {channels.Count:N0}"));
        }

        progress?.Report(new LoadProgress(100, "تم التحميل"));
        return channels;
    }

    private static void ConsumeM3uLine(string line, List<Channel> channels, ref Channel? current)
    {
        if (line.StartsWith("#EXTINF:", StringComparison.OrdinalIgnoreCase))
        {
            current = new Channel();
            var comma = line.LastIndexOf(',');
            if (comma > 0) current.Name = line[(comma + 1)..].Trim();

            var logo = LogoRegex.Match(line);
            if (logo.Success) current.LogoUrl = logo.Groups[1].Value;

            var group = GroupRegex.Match(line);
            current.Category = group.Success ? group.Groups[1].Value : "غير مصنف";

            var description = $"{current.Name} {current.Category}";
            if (MovieHintRegex.IsMatch(description)) current.Kind = "Movie";
            else if (SeriesHintRegex.IsMatch(description)) current.Kind = "Series";
        }
        else if (current != null && !line.StartsWith('#') && !string.IsNullOrWhiteSpace(line))
        {
            current.Url = line;
            if (current.Kind == "Live") channels.Add(current);
            current = null;
        }
    }
}
