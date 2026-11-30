using System.Security.Cryptography;
using System.Text;

namespace YrPlayerProMobile.Services;

/// <summary>
/// هوية جهاز الهاتف. نقرأ MAC الخاص بشبكة Wi-Fi أولاً، وإذا أخفاه النظام
/// نستمد عنواناً ثابتاً بصيغة MAC من معرّف الجهاز حتى يعود المستخدم نفسه.
/// </summary>
public static class DeviceIdentity
{
    public static string MacAddress()
    {
#if ANDROID
        try
        {
            var context = Android.App.Application.Context;
            if (context.GetSystemService(Android.Content.Context.WifiService) is Android.Net.Wifi.WifiManager wifi)
            {
#pragma warning disable CA1416, CA1422
                var value = wifi.ConnectionInfo?.MacAddress;
#pragma warning restore CA1416, CA1422
                if (!string.IsNullOrWhiteSpace(value) &&
                    !value.StartsWith("00:00:00", StringComparison.Ordinal) &&
                    !value.StartsWith("02:00:00", StringComparison.Ordinal))
                    return value.Trim().ToLowerInvariant();
            }

            var id = Android.Provider.Settings.Secure.GetString(
                context.ContentResolver, Android.Provider.Settings.Secure.AndroidId) ?? "yrp-android";
            return DeriveMac(id);
        }
        catch
        {
            return DeriveMac("yrp-android");
        }
#else
        return DeriveMac(Environment.MachineName);
#endif
    }

    /// <summary>نفس قاعدة الجهاز في نسخة الويندوز، Salt القديم محفوظ عمداً.</summary>
    public static string DeviceKeyFor(string mac)
    {
        var normalized = string.IsNullOrWhiteSpace(mac) ? "00:00:00:00:00:00" : mac.Trim().ToUpperInvariant();
        try
        {
            var hash = SHA256.HashData(Encoding.UTF8.GetBytes("IBPRO|" + normalized));
            var value = ((uint)hash[0] << 24) | ((uint)hash[1] << 16) | ((uint)hash[2] << 8) | hash[3];
            return (value % 900000u + 100000u).ToString("D6");
        }
        catch
        {
            return "669804";
        }
    }

    private static string DeriveMac(string seed)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes("YRP-MAC|" + seed));
        hash[0] = (byte)((hash[0] | 0x02) & 0xFE);
        return string.Join(":", hash.Take(6).Select(b => b.ToString("x2")));
    }
}
