using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.ApplicationModel.DataTransfer;
using YrPlayerProMobile.Models;
using YrPlayerProMobile.Services;

namespace YrPlayerProMobile.Views;

public partial class ProfilePage : ContentPage
{
    private const string GitHubUrl = "https://github.com/yazid900";
    private const string FacebookUrl = "https://www.facebook.com/share/19okB3fwAP/";
    private const string InstagramUrl = "https://www.instagram.com/yr.___.02?stkn=ZTI2OXE3N2Flb2Y=";

    private readonly ApiService _api = new();

    public ProfilePage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        UiMotion.AttachPressTree(this);
        MiniPlayerBar.Refresh(this);
        _ = UiMotion.RevealAsync(this);
        var account = AppStorage.Load();
        ShowAccount(account);

        if (string.IsNullOrWhiteSpace(account.Mac) || string.IsNullOrWhiteSpace(account.Key)) return;
        try
        {
            var summary = await _api.SignInAsync(account.Site, account.Mac, account.Key);
            SaveSummary(summary, account);
            ShowSummary(summary, account);
        }
        catch (Exception ex)
        {
            Console.WriteLine("[YRP] profile status: " + ex.Message);
        }
    }

    private void ShowAccount(AppAccount account)
    {
        MacValueLabel.Text = account.Mac;
        KeyValueLabel.Text = account.Key;
        SiteValueLabel.Text = ApiService.RootUrl(account.Site);
        StatusLabel.Text = account.AccountType == "mobile"
            ? "حساب هاتف · يُحدَّث من الموقع"
            : "حساب الكمبيوتر المسجّل";
        SupportRow.IsVisible = !string.IsNullOrWhiteSpace(account.WhatsAppUrl);
    }

    private void ShowSummary(DeviceSummary summary, AppAccount account)
    {
        MacValueLabel.Text = string.IsNullOrWhiteSpace(summary.Mac) ? account.Mac : summary.Mac;
        KeyValueLabel.Text = string.IsNullOrWhiteSpace(summary.DeviceKey) ? account.Key : summary.DeviceKey;
        SiteValueLabel.Text = ApiService.RootUrl(account.Site);
        if (summary.LicenseActive)
            StatusLabel.Text = "الحساب مفعّل مدى الحياة.";
        else if (summary.TrialDaysLeft > 0)
            StatusLabel.Text = "الأيام المتبقية من التجربة: " + summary.TrialDaysLeft;
        else if (summary.AccountType == "mobile")
            StatusLabel.Text = "الحساب بحاجة إلى كود التفعيل.";
        else
            StatusLabel.Text = "حساب الكمبيوتر المسجّل";
    }

    private string AccountTemplate()
        => "Yr Player Pro\n" +
           "MAC: " + MacValueLabel.Text + "\n" +
           "Device Key: " + KeyValueLabel.Text + "\n" +
           "الموقع: " + SiteValueLabel.Text;

    private async Task CopyAsync(string value, string message)
    {
        try
        {
            await Clipboard.Default.SetTextAsync(value);
            ShowCouponMessage(message, true);
            await UiMotion.FlashAsync(this, message);
        }
        catch (Exception ex)
        {
            ShowCouponMessage(ex.Message, false);
        }
    }

    private void OnCopyMacClicked(object? sender, EventArgs e)
        => CopyAsync(MacValueLabel.Text ?? "", "تم نسخ MAC.").FireAndForget();

    private void OnCopyKeyClicked(object? sender, EventArgs e)
        => CopyAsync(KeyValueLabel.Text ?? "", "تم نسخ Device Key.").FireAndForget();

    private void OnCopySiteClicked(object? sender, EventArgs e)
        => CopyAsync(SiteValueLabel.Text ?? "", "تم نسخ رابط الموقع.").FireAndForget();

    private void OnCopyAllClicked(object? sender, EventArgs e)
        => CopyAsync(AccountTemplate(), "تم نسخ بيانات الحساب.").FireAndForget();

    private void OnSupportClicked(object? sender, EventArgs e)
    {
        var account = AppStorage.Load();
        if (!string.IsNullOrWhiteSpace(account.WhatsAppUrl))
            OpenAsync(account.WhatsAppUrl).FireAndForget();
    }

    private void OnOpenSiteClicked(object? sender, EventArgs e)
    {
        var account = AppStorage.Load();
        OpenAsync(ApiService.RootUrl(account.Site)).FireAndForget();
    }

    private async void OnOpenDashboardClicked(object? sender, EventArgs e)
    {
        var account = AppStorage.Load();
        if (string.IsNullOrWhiteSpace(account.Mac) || string.IsNullOrWhiteSpace(account.Key))
        {
            ShowCouponMessage("بيانات الحساب غير مكتملة.", false);
            return;
        }

        SetCouponBusy(true);
        try
        {
            var session = await _api.WebsiteSessionAsync(account.Site, account.Mac, account.Key);
            if (string.IsNullOrWhiteSpace(session.Token))
            {
                ShowCouponMessage("تعذّر فتح لوحة الموقع.", false);
                return;
            }
            await Launcher.OpenAsync(new Uri(ApiService.DashboardUrl(account.Site, account.Mac, account.Key, session.Token)));
        }
        catch (Exception ex)
        {
            ShowCouponMessage(ex.Message, false);
        }
        finally
        {
            SetCouponBusy(false);
        }
    }

    private async Task OpenAsync(string url)
    {
        try
        {
            await Launcher.OpenAsync(new Uri(url));
        }
        catch (Exception ex)
        {
            await Alert.ErrorAsync("تعذّر الفتح", ex.Message);
        }
    }

    private void OnGitHubClicked(object? sender, EventArgs e) => OpenAsync(GitHubUrl).FireAndForget();

    private void OnFacebookClicked(object? sender, EventArgs e) => OpenAsync(FacebookUrl).FireAndForget();

    private void OnInstagramClicked(object? sender, EventArgs e) => OpenAsync(InstagramUrl).FireAndForget();

    private void OnCouponCompleted(object? sender, EventArgs e) => ActivateCouponAsync().FireAndForget();

    private async void OnActivateCouponClicked(object? sender, EventArgs e) => await ActivateCouponAsync();

    private async Task ActivateCouponAsync()
    {
        var account = AppStorage.Load();
        var code = CouponEntry.Text?.Trim() ?? "";
        if (code.Length == 0)
        {
            ShowCouponMessage("أدخل الكود الذي أرسله المالك.", false);
            return;
        }

        SetCouponBusy(true);
        try
        {
            var summary = await _api.RedeemCouponAsync(account.Site, account.Mac, account.Key, code);
            SaveSummary(summary, account);
            CouponEntry.Text = "";
            ShowSummary(summary, account);
            ShowCouponMessage("تم تفعيل الحساب مدى الحياة.", true);
            await Alert.SuccessAsync("تم تفعيل الحساب", "حسابك مفعّل مدى الحياة 🎉");
        }
        catch (Exception ex)
        {
            ShowCouponMessage(ex.Message, false);
        }
        finally
        {
            SetCouponBusy(false);
        }
    }

    private async void OnRefreshStatusClicked(object? sender, EventArgs e)
    {
        var account = AppStorage.Load();
        SetCouponBusy(true);
        try
        {
            var summary = await _api.SignInAsync(account.Site, account.Mac, account.Key);
            SaveSummary(summary, account);
            ShowSummary(summary, account);
            ShowCouponMessage("تم تحديث حالة الحساب.", true);
        }
        catch (Exception ex)
        {
            ShowCouponMessage(ex.Message, false);
        }
        finally
        {
            SetCouponBusy(false);
        }
    }

    private void SaveSummary(DeviceSummary summary, AppAccount account)
    {
        var username = string.IsNullOrWhiteSpace(summary.Username) ? account.Username : summary.Username;
        AppStorage.Save(new AppAccount(
            account.Site,
            string.IsNullOrWhiteSpace(summary.Mac) ? account.Mac : summary.Mac,
            string.IsNullOrWhiteSpace(summary.DeviceKey) ? account.Key : summary.DeviceKey,
            username,
            string.IsNullOrWhiteSpace(summary.AccountType) ? account.AccountType : summary.AccountType,
            ApiService.WhatsAppUrl(summary)));
    }

    private void SetCouponBusy(bool busy)
    {
        CouponBusy.IsRunning = busy;
        ActivateCouponButton.IsEnabled = !busy;
        RefreshStatusButton.IsEnabled = !busy;
    }

    private void ShowCouponMessage(string text, bool success)
    {
        if (success)
        {
            CouponMessageLabel.Text = text;
            CouponMessageLabel.TextColor = Color.FromArgb("#1E9E57");
            CouponMessageLabel.IsVisible = true;
            return;
        }
        CouponMessageLabel.IsVisible = false;
        _ = Alert.ErrorAsync("تعذّر إكمال العملية", text);
    }
}
