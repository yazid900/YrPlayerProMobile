using Microsoft.Maui.ApplicationModel;
using YrPlayerProMobile.Views;

namespace YrPlayerProMobile.Services;

public enum AlertKind { Success, Error, Warning, Info, Question }

/// <summary>
/// نوافذ تنبيه بأسلوب SweetAlert: أيقونة متحركة، عنوان، رسالة، وأزرار تأكيد/إلغاء.
/// الاستخدام:
///   await Alert.ErrorAsync("تعذّر الفتح", ex.Message);
///   if (await Alert.ConfirmAsync("تسجيل الخروج", "هل تريد المتابعة؟")) { ... }
///   await Alert.SuccessAsync("تم التفعيل");   // يُغلق تلقائياً
/// </summary>
public static class Alert
{
    public static Task ShowAsync(AlertKind kind, string title, string? message = null,
        string confirmText = "حسناً", int autoCloseMs = 0)
        => PresentAsync(new AlertPage(kind, title, message, confirmText, null, autoCloseMs));

    public static Task ErrorAsync(string title, string? message = null)
        => ShowAsync(AlertKind.Error, title, message);

    public static Task WarningAsync(string title, string? message = null)
        => ShowAsync(AlertKind.Warning, title, message);

    public static Task InfoAsync(string title, string? message = null)
        => ShowAsync(AlertKind.Info, title, message);

    public static Task SuccessAsync(string title, string? message = null, int autoCloseMs = 1700)
        => ShowAsync(AlertKind.Success, title, message, "تم", autoCloseMs);

    public static Task<bool> ConfirmAsync(string title, string? message = null,
        string confirmText = "نعم", string cancelText = "لا", AlertKind kind = AlertKind.Question)
        => PresentAsync(new AlertPage(kind, title, message, confirmText, cancelText, 0));

    private static async Task<bool> PresentAsync(AlertPage page)
    {
        return await MainThread.InvokeOnMainThreadAsync(async () =>
        {
            var navigation = Application.Current?.Windows.FirstOrDefault()?.Page?.Navigation;
            if (navigation is null) return false;
            await navigation.PushModalAsync(page, false);
            return await page.Result;
        });
    }
}
