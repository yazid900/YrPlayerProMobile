using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.ApplicationModel.DataTransfer;
using YrPlayerProMobile.Models;
using YrPlayerProMobile.Services;

namespace YrPlayerProMobile.Views;

public partial class CouponPage : ContentPage
{
    private readonly ApiService _api = new();
    private DeviceSummary _summary;

    public CouponPage(DeviceSummary summary)
    {
        InitializeComponent();
        NavigationPage.SetHasNavigationBar(this, false);
        _summary = summary;
        UsernameLabel.Text = string.IsNullOrWhiteSpace(summary.Username) ? "YRP-" + summary.DeviceKey : summary.Username;
        MacLabel.Text = summary.Mac;
        KeyLabel.Text = summary.DeviceKey;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        UiMotion.AttachPressTree(this);
        await UiMotion.RevealAsync(this);
    }

    private string TemplateText()
        => "مرحبا يا صديقي، أريد تفعيل حسابي في Yr Player Pro.\n" +
           "اسم المستخدم: " + UsernameLabel.Text + "\n" +
           "MAC: " + MacLabel.Text + "\n" +
           "Device Key: " + KeyLabel.Text + "\n" +
           "الدفع يدويا عبر واتساب.";

    private async void OnWhatsAppClicked(object? sender, EventArgs e)
    {
        try
        {
            await Launcher.OpenAsync(new Uri(ApiService.WhatsAppUrl(_summary)));
        }
        catch (Exception ex)
        {
            ShowMessage(ex.Message, false);
        }
    }

    private async void OnCopyClicked(object? sender, EventArgs e)
    {
        try
        {
            await Clipboard.Default.SetTextAsync(TemplateText());
            ShowMessage("تم نسخ قالب الحساب.", true);
            await UiMotion.FlashAsync(this, "تم نسخ قالب الحساب");
        }
        catch (Exception ex)
        {
            ShowMessage(ex.Message, false);
        }
    }

    private void OnCodeCompleted(object? sender, EventArgs e) => ActivateAsync().FireAndForget();

    private async void OnActivateClicked(object? sender, EventArgs e) => await ActivateAsync();

    private async Task ActivateAsync()
    {
        var saved = AppStorage.Load();
        SetBusy(true);
        try
        {
            var summary = await _api.RedeemCouponAsync(saved.Site, saved.Mac, saved.Key, CodeEntry.Text ?? "");
            await SaveAndRouteAsync(summary, saved.Site);
        }
        catch (Exception ex)
        {
            ShowMessage(ex.Message, false);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async void OnRefreshClicked(object? sender, EventArgs e)
    {
        var saved = AppStorage.Load();
        SetBusy(true);
        try
        {
            var summary = await _api.SignInAsync(saved.Site, saved.Mac, saved.Key);
            _summary = summary;
            UsernameLabel.Text = string.IsNullOrWhiteSpace(summary.Username) ? "YRP-" + summary.DeviceKey : summary.Username;
            MacLabel.Text = summary.Mac;
            KeyLabel.Text = summary.DeviceKey;
            if (summary.NeedsCoupon)
                ShowMessage("الحساب ما زال بحاجة إلى كود التفعيل.", true);
            else
                await SaveAndRouteAsync(summary, saved.Site);
        }
        catch (Exception ex)
        {
            ShowMessage(ex.Message, false);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async Task SaveAndRouteAsync(DeviceSummary summary, string site)
    {
        var accountType = string.IsNullOrWhiteSpace(summary.AccountType) ? "mobile" : summary.AccountType;
        AppStorage.Save(new AppAccount(
            site,
            string.IsNullOrWhiteSpace(summary.Mac) ? _summary.Mac : summary.Mac,
            string.IsNullOrWhiteSpace(summary.DeviceKey) ? _summary.DeviceKey : summary.DeviceKey,
            string.IsNullOrWhiteSpace(summary.Username) ? UsernameLabel.Text ?? "" : summary.Username,
            accountType,
            ApiService.WhatsAppUrl(summary)));
        await Alert.SuccessAsync("تم تفعيل الحساب", "حسابك مفعّل مدى الحياة 🎉");
        App.Show(new MainShellPage(summary));
    }

    private void SetBusy(bool busy)
    {
        Busy.IsRunning = busy;
        ActivateButton.IsEnabled = !busy;
        RefreshButton.IsEnabled = !busy;
        WhatsAppRow.IsEnabled = !busy;
    }

    private void ShowMessage(string text, bool success)
    {
        if (success)
        {
            MessageLabel.Text = text;
            MessageLabel.TextColor = Color.FromArgb("#1E9E57");
            MessageLabel.IsVisible = true;
            return;
        }
        MessageLabel.IsVisible = false;
        _ = Alert.ErrorAsync("تعذّر إكمال العملية", text);
    }
}

internal static class TaskExtensions
{
    public static async void FireAndForget(this Task task)
    {
        try { await task; } catch { }
    }
}
