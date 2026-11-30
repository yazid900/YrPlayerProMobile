using System.Text.Json;

namespace YrPlayerProMobile.Models;

public sealed class RemotePlaylist
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Type { get; set; } = "m3u";
    public string M3uUrl { get; set; } = "";
    public string XtreamServer { get; set; } = "";
    public string XtreamUser { get; set; } = "";
    public string XtreamPassword { get; set; } = "";
    public bool IsActive { get; set; }
}

public sealed class DeviceSummary
{
    public bool Ok { get; set; }
    public string Error { get; set; } = "";
    public string Mac { get; set; } = "";
    public string DeviceKey { get; set; } = "";
    public string Username { get; set; } = "";
    public string AccountType { get; set; } = "pc";
    public string Plan { get; set; } = "";
    public string LicenseUntil { get; set; } = "";
    public bool LicenseActive { get; set; }
    public bool NeedsCoupon { get; set; }
    public int TrialDaysLeft { get; set; }
    public string WhatsAppUrl { get; set; } = "";
    public string Token { get; set; } = "";
    public int Version { get; set; }
    public string ActiveId { get; set; } = "";
    public List<RemotePlaylist> Items { get; set; } = [];

    public RemotePlaylist? Active => Items.FirstOrDefault(x => x.IsActive)
        ?? Items.FirstOrDefault(x => x.Id == ActiveId)
        ?? Items.FirstOrDefault();
}

public static class SummaryParser
{
    public static DeviceSummary Parse(string json)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        var result = new DeviceSummary
        {
            Ok = root.TryGetProperty("ok", out var ok) && ok.ValueKind == JsonValueKind.True
        };

        if (root.TryGetProperty("error", out var error) && error.ValueKind == JsonValueKind.String)
            result.Error = error.GetString() ?? "";

        if (root.TryGetProperty("mac", out var mac) && mac.ValueKind == JsonValueKind.String)
            result.Mac = mac.GetString() ?? "";

        if (root.TryGetProperty("device_key", out var key) && key.ValueKind == JsonValueKind.String)
            result.DeviceKey = key.GetString() ?? "";

        if (root.TryGetProperty("username", out var username) && username.ValueKind == JsonValueKind.String)
            result.Username = username.GetString() ?? "";

        if (root.TryGetProperty("account_type", out var accountType) && accountType.ValueKind == JsonValueKind.String)
            result.AccountType = accountType.GetString() ?? "";

        if (root.TryGetProperty("needs_coupon", out var needs) && needs.ValueKind == JsonValueKind.True)
            result.NeedsCoupon = true;

        if (root.TryGetProperty("trial_days_left", out var days) && days.TryGetInt32(out var d))
            result.TrialDaysLeft = d;

        if (root.TryGetProperty("whatsapp_url", out var whatsapp) && whatsapp.ValueKind == JsonValueKind.String)
            result.WhatsAppUrl = whatsapp.GetString() ?? "";

        if (root.TryGetProperty("token", out var token) && token.ValueKind == JsonValueKind.String)
            result.Token = token.GetString() ?? "";

        if (root.TryGetProperty("license", out var license) && license.ValueKind == JsonValueKind.Object)
        {
            if (license.TryGetProperty("plan", out var plan) && plan.ValueKind == JsonValueKind.String)
                result.Plan = plan.GetString() ?? "";
            if (license.TryGetProperty("until", out var until) && until.ValueKind == JsonValueKind.String)
                result.LicenseUntil = until.GetString() ?? "";
            if (license.TryGetProperty("active", out var licenseActive) && licenseActive.ValueKind == JsonValueKind.True)
                result.LicenseActive = true;
        }

        if (!root.TryGetProperty("playlists", out var playlists) ||
            playlists.ValueKind != JsonValueKind.Object)
            return result;

        if (playlists.TryGetProperty("version", out var version) && version.TryGetInt32(out var v))
            result.Version = v;

        if (playlists.TryGetProperty("active_id", out var active) && active.ValueKind == JsonValueKind.String)
            result.ActiveId = active.GetString() ?? "";

        if (playlists.TryGetProperty("items", out var items) && items.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in items.EnumerateArray())
            {
                result.Items.Add(new RemotePlaylist
                {
                    Id = Str(item, "id"),
                    Name = Str(item, "name"),
                    Type = Str(item, "type"),
                    M3uUrl = Str(item, "m3u_url"),
                    XtreamServer = Str(item, "xtream_server"),
                    XtreamUser = Str(item, "xtream_user"),
                    XtreamPassword = Str(item, "xtream_password"),
                    IsActive = item.TryGetProperty("is_active", out var activeFlag) &&
                               activeFlag.ValueKind == JsonValueKind.True
                });
            }
        }

        return result;
    }

    private static string Str(JsonElement element, string name)
        => element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString() ?? ""
            : "";
}
