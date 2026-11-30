namespace YrPlayerProMobile.Services;

public sealed record AppAccount(
    string Site,
    string Mac,
    string Key,
    string Username = "",
    string AccountType = "pc",
    string WhatsAppUrl = "");

public static class AppStorage
{
    private const string SiteKey = "site_url";
    private const string MacKey = "device_mac";
    private const string KeyKey = "device_key";
    private const string UsernameKey = "account_username";
    private const string TypeKey = "account_type";
    private const string WhatsAppKey = "account_whatsapp";

    public static void Save(AppAccount account)
    {
        Preferences.Set(SiteKey, account.Site);
        Preferences.Set(MacKey, account.Mac);
        Preferences.Set(KeyKey, account.Key);
        Preferences.Set(UsernameKey, account.Username);
        Preferences.Set(TypeKey, account.AccountType);
        Preferences.Set(WhatsAppKey, account.WhatsAppUrl);
    }

    public static void Save(string site, string mac, string key, string username = "", string accountType = "pc", string whatsAppUrl = "")
        => Save(new AppAccount(site, mac, key, username, accountType, whatsAppUrl));

    public static void Clear()
    {
        Preferences.Remove(SiteKey);
        Preferences.Remove(MacKey);
        Preferences.Remove(KeyKey);
        Preferences.Remove(UsernameKey);
        Preferences.Remove(TypeKey);
        Preferences.Remove(WhatsAppKey);
    }

    public static AppAccount Load()
        => new(
            Preferences.Get(SiteKey, "https://yr-player.page.gd"),
            Preferences.Get(MacKey, ""),
            Preferences.Get(KeyKey, ""),
            Preferences.Get(UsernameKey, ""),
            Preferences.Get(TypeKey, "pc"),
            Preferences.Get(WhatsAppKey, ""));
}
