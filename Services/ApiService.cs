using System.Net;
using System.Net.Security;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using YrPlayerProMobile.Models;

namespace YrPlayerProMobile.Services;

public sealed class ApiService
{
    private static readonly CookieContainer Cookies = new();
    private static readonly HttpClient Client = CreateClient();

    private static HttpClient CreateClient()
    {
        var handler = new SocketsHttpHandler
        {
            AllowAutoRedirect = true,
            UseCookies = true,
            CookieContainer = Cookies,
            ConnectTimeout = TimeSpan.FromSeconds(12),
            PooledConnectionLifetime = TimeSpan.FromMinutes(2),
            SslOptions = new SslClientAuthenticationOptions
            {
                EnabledSslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13
            }
        };
        var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(40) };
        client.DefaultRequestHeaders.TryAddWithoutValidation(
#if IOS
            "User-Agent", "Mozilla/5.0 (iPhone; CPU iPhone OS 17_0 like Mac OS X) YrPlayerPro/1.12");
#else
            "User-Agent", "Mozilla/5.0 (Linux; Android) YrPlayerPro/1.12");
#endif
        return client;
    }

    public static string NormalizeEndpoint(string input)
    {
        var value = (input ?? "").Trim().TrimEnd('/');
        if (value.Length == 0) value = "https://yr-player.page.gd";
        return value.EndsWith("/api.php", StringComparison.OrdinalIgnoreCase)
            ? value
            : value + "/api.php";
    }

    /// <summary>الدخول بحساب الكمبيوتر المسجّل، أو إعادة قراءة حساب الهاتف.</summary>
    public async Task<DeviceSummary> SignInAsync(string siteUrl, string mac, string key)
    {
        Require(mac, key);
        var url = NormalizeEndpoint(siteUrl) +
                  "?action=status" +
                  "&mac=" + Uri.EscapeDataString(mac.Trim()) +
                  "&key=" + Uri.EscapeDataString(key.Trim());
        return ParseSummary(await GetJsonAsync(url));
    }

    /// <summary>إنشاء حساب هاتف مرة واحدة: الاسم الذي يكتبه العميل يُحفظ مع بادئة YRP- وتبدأ التجربة سبع أيام.</summary>
    public async Task<DeviceSummary> RegisterMobileAsync(string siteUrl, string mac, string key, string username)
    {
        Require(mac, key);
        if (string.IsNullOrWhiteSpace(username))
            throw new SignInRejectedException("اكتب اسم الحساب أولاً.");

        var url = NormalizeEndpoint(siteUrl) +
                  "?action=register_mobile" +
                  "&mac=" + Uri.EscapeDataString(mac.Trim()) +
                  "&key=" + Uri.EscapeDataString(key.Trim()) +
                  "&username=" + Uri.EscapeDataString(username.Trim()) +
#if IOS
                  "&platform=ios";
#else
                  "&platform=android";
#endif
        return ParseSummary(await GetJsonAsync(url));
    }

    /// <summary>الدخول بحساب الهاتف: اسم المستخدم الذي اختاره العميل + MAC الهاتف، بدون إنشاء حساب جديد.</summary>
    public async Task<DeviceSummary> LoginByUsernameAsync(string siteUrl, string username, string mac)
    {
        if (string.IsNullOrWhiteSpace(username))
            throw new SignInRejectedException("اكتب اسم الحساب أولاً.");
        if (string.IsNullOrWhiteSpace(mac))
            throw new SignInRejectedException("تعذّر جلب MAC الهاتف.");

        var url = NormalizeEndpoint(siteUrl) +
                  "?action=login_username" +
                  "&username=" + Uri.EscapeDataString(username.Trim()) +
                  "&mac=" + Uri.EscapeDataString(mac.Trim());
        return ParseSummary(await GetJsonAsync(url));
    }

    /// <summary>جلسة الموقع لإضافة القوائم مباشرة من لوحة التحكم دون إدخال بيانات الجهاز يدوياً.</summary>
    public async Task<DeviceSummary> WebsiteSessionAsync(string siteUrl, string mac, string key)
    {
        Require(mac, key);
        var url = NormalizeEndpoint(siteUrl) +
                  "?action=login" +
                  "&mac=" + Uri.EscapeDataString(mac.Trim()) +
                  "&key=" + Uri.EscapeDataString(key.Trim());
        return ParseSummary(await GetJsonAsync(url));
    }

    /// <summary>تفعيل الكود الذي يرسله المالك عبر واتساب بعد الدفع اليدوي.</summary>
    public async Task<DeviceSummary> RedeemCouponAsync(string siteUrl, string mac, string key, string code)
    {
        Require(mac, key);
        if (string.IsNullOrWhiteSpace(code))
            throw new SignInRejectedException("أدخل الكود الذي أرسله المالك.");

        var url = NormalizeEndpoint(siteUrl) +
                  "?action=activate" +
                  "&mac=" + Uri.EscapeDataString(mac.Trim()) +
                  "&key=" + Uri.EscapeDataString(key.Trim()) +
                  "&license=" + Uri.EscapeDataString(code.Trim().ToUpperInvariant());
        return ParseSummary(await GetJsonAsync(url));
    }

    public static string WhatsAppUrl(DeviceSummary summary)
    {
        if (!string.IsNullOrWhiteSpace(summary.WhatsAppUrl)) return summary.WhatsAppUrl;
        var text = "مرحبا يا صديقي، أريد تفعيل حسابي في Yr Player Pro.\n" +
                   "اسم المستخدم: " + summary.Username + "\n" +
                   "MAC: " + summary.Mac + "\n" +
                   "الدفع يدويا عبر واتساب.";
        return "https://wa.me/213675556605?text=" + Uri.EscapeDataString(text);
    }

    public static string RootUrl(string siteUrl)
    {
        var endpoint = NormalizeEndpoint(siteUrl);
        return endpoint.EndsWith("/api.php", StringComparison.OrdinalIgnoreCase)
            ? endpoint[..^"/api.php".Length]
            : endpoint;
    }

    public static string DashboardUrl(string siteUrl, string mac, string key, string token)
        => RootUrl(siteUrl) + "/dashboard.html?mac=" + Uri.EscapeDataString(mac) +
           "&key=" + Uri.EscapeDataString(key) + "&token=" + Uri.EscapeDataString(token);

    private static void Require(string mac, string key)
    {
        if (string.IsNullOrWhiteSpace(mac) || string.IsNullOrWhiteSpace(key))
            throw new SignInRejectedException("بيانات الجهاز غير مكتملة.");
    }

    private static DeviceSummary ParseSummary(string json)
    {
        var result = SummaryParser.Parse(json);
        if (!result.Ok)
            throw new SignInRejectedException(
                string.IsNullOrWhiteSpace(result.Error) ? "بيانات الدخول غير صحيحة." : result.Error);
        return result;
    }

    private static async Task<string> GetJsonAsync(string url)
    {
        for (var attempt = 1; attempt <= 5; attempt++)
        {
            try
            {
                using var response = await Client.GetAsync(url);
                var json = await response.Content.ReadAsStringAsync();
                if (LooksLikeJson(json)) return json;

                var cookie = SolveChallenge(json);
                if (string.IsNullOrWhiteSpace(cookie))
                    throw new InvalidOperationException("رد غير متوقع من الموقع: " + Sample(json));

                var uri = new Uri(url);
                Cookies.Add(uri, new Cookie("__test", cookie, "/", uri.Host));
                if (attempt == 5) break;
                continue;
            }
            catch (SignInRejectedException)
            {
                throw;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[YRP] api attempt {attempt}: {ex.GetType().Name}: {ex.Message}");
                if (attempt == 5) break;
                await Task.Delay(600 * attempt);
            }
        }

        throw new InvalidOperationException("تعذّر الاتصال بالمزوّد (Load_ProviderDown)؛ سيُعاد المحاولة عند فتح التطبيق.");
    }

    private static bool LooksLikeJson(string body)
    {
        var trimmed = body.TrimStart('\uFEFF', ' ', '\r', '\n', '\t');
        return trimmed.Length > 0 && (trimmed[0] == '{' || trimmed[0] == '[');
    }

    private static string Sample(string body)
    {
        var trimmed = body.Trim().Replace('\r', ' ').Replace('\n', ' ');
        return trimmed[..Math.Min(80, trimmed.Length)];
    }

    /// <summary>Some hosts answer API calls with a JavaScript AES challenge page.
    /// The browser solves it automatically; this reproduces slowAES.decrypt so the
    /// phone app can send the same __test cookie and receive real JSON.</summary>
    private static string? SolveChallenge(string body)
    {
        if (body.IndexOf("slowAES.decrypt", StringComparison.OrdinalIgnoreCase) < 0)
            return null;

        var numbers = Regex.Matches(body, @"toNumbers\(""([0-9a-fA-F]+)""\)");
        if (numbers.Count < 3) return null;

        var key = HexToBytes(numbers[0].Groups[1].Value);
        var iv = HexToBytes(numbers[1].Groups[1].Value);
        var data = HexToBytes(numbers[2].Groups[1].Value);
        if (key.Length != 16 || iv.Length != 16 || data.Length == 0 || data.Length % 16 != 0)
            return null;

        using var aes = Aes.Create();
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.None;
        aes.Key = key;
        aes.IV = iv;
        using var decryptor = aes.CreateDecryptor();
        var plain = decryptor.TransformFinalBlock(data, 0, data.Length);
        plain = UnpadSlowAes(plain);
        return string.Concat(plain.Select(b => b.ToString("x2")));
    }

    private static byte[] UnpadSlowAes(byte[] data)
    {
        if (data.Length <= 16) return data;
        var count = data[^1];
        if (count <= 0 || count > 16 || count > data.Length) return data;
        for (var i = data.Length - count; i < data.Length; i++)
            if (data[i] != count) return data;
        return data[..(data.Length - count)];
    }

    private static byte[] HexToBytes(string hex)
    {
        if (hex.Length % 2 != 0) hex = "0" + hex;
        var bytes = new byte[hex.Length / 2];
        for (var i = 0; i < bytes.Length; i++)
            bytes[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
        return bytes;
    }

    private sealed class SignInRejectedException(string message) : Exception(message);
}
