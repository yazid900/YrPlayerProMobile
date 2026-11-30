using Microsoft.Maui.ApplicationModel.DataTransfer;
using YrPlayerProMobile.Models;
using YrPlayerProMobile.Services;
using AppTheme = YrPlayerProMobile.Services.AppTheme;

namespace YrPlayerProMobile.Views;

/// <summary>
/// تسجيل الدخول بطريقتين: دخول مباشر بهذا الجهاز (MAC الأندرويد)، أو دخول بحساب آخر (MAC + Device Key).
/// بعد أول دخول ناجح تُحفظ البيانات ويُدخَل تلقائياً حتى تسجيل الخروج.
/// </summary>
public partial class PairingPage : ContentPage
{
    private readonly ApiService _api = new();
    private bool _autoTried;
    private bool _deviceMode = true;

    public PairingPage()
    {
        InitializeComponent();
        NavigationPage.SetHasNavigationBar(this, false);
        UiMotion.AttachPressTree(this);
        Appearing += OnPageAppearing;
    }

    private async void OnPageAppearing(object? sender, EventArgs e)
    {
        if (_autoTried) return;
        _autoTried = true;

        var deviceMac = DeviceIdentity.MacAddress();
        DeviceMacLabel.Text = deviceMac;

        var saved = AppStorage.Load();
        SiteEntry.Text = ApiService.RootUrl(saved.Site);
        MacEntry.Text = saved.Mac;
        KeyEntry.Text = saved.Key;

        if (!string.IsNullOrWhiteSpace(saved.Mac) && !string.IsNullOrWhiteSpace(saved.Key))
        {
            // استعادة وضع الواجهة حسب نوع الحساب المحفوظ
            _deviceMode = string.Equals(saved.AccountType, "mobile", StringComparison.OrdinalIgnoreCase)
                          || string.Equals(saved.Mac, deviceMac, StringComparison.OrdinalIgnoreCase);
            ApplyMode();
            await AutoSignInAsync(saved, deviceMac);
            return;
        }

        ApplyMode();
        await AnimateInAsync();

        // أول فتح: نسجّل MAC هذا الجهاز في قاعدة البيانات فوراً، ثم يدخل المستخدم تلقائياً.
        _ = PrepareFirstLaunchAsync(deviceMac);
    }

    private async Task AnimateInAsync()
    {
        LoginHeader.Opacity = 0;
        LoginHeader.TranslationY = -10;
        LoginCard.Opacity = 0;
        LoginCard.TranslationY = 14;
        await Task.WhenAll(
            LoginHeader.FadeToAsync(1, 240, Easing.SinOut),
            LoginHeader.TranslateToAsync(0, 0, 240, Easing.SinOut));
        await Task.WhenAll(
            LoginCard.FadeToAsync(1, 260, Easing.SinOut),
            LoginCard.TranslateToAsync(0, 0, 260, Easing.SinOut));
    }

    // ───────────── وضع الدخول ─────────────

    private void OnDeviceModeTapped(object? sender, TappedEventArgs e)
    {
        _deviceMode = true;
        ApplyMode();
    }

    private void OnAccountModeTapped(object? sender, TappedEventArgs e)
    {
        _deviceMode = false;
        ApplyMode();
    }

    private void ApplyMode()
    {
        DevicePanel.IsVisible = _deviceMode;
        AccountPanel.IsVisible = !_deviceMode;

        DeviceModeBorder.Stroke = Color.FromArgb(_deviceMode ? AppTheme.AppBarDark : AppTheme.FieldStroke);
        DeviceModeBorder.StrokeThickness = _deviceMode ? 2 : 1.5;
        DeviceModeBorder.BackgroundColor = Color.FromArgb(_deviceMode ? AppTheme.Tint : "#FFFFFF");

        AccountModeBorder.Stroke = Color.FromArgb(!_deviceMode ? AppTheme.AppBarDark : AppTheme.FieldStroke);
        AccountModeBorder.StrokeThickness = !_deviceMode ? 2 : 1.5;
        AccountModeBorder.BackgroundColor = Color.FromArgb(!_deviceMode ? AppTheme.Tint : "#FFFFFF");
    }

    // ───────────── الدخول التلقائي (بيانات محفوظة) ─────────────

    private async Task AutoSignInAsync(AppAccount saved, string deviceMac)
    {
        while (true)
        {
            AutoPanel.IsVisible = true;
            try
            {
                DeviceSummary summary;
                if (string.Equals(saved.AccountType, "mobile", StringComparison.OrdinalIgnoreCase))
                    summary = await SignInMobileAsync(saved.Site, saved.Mac, saved.Key, saved.Username);
                else
                    summary = await _api.SignInAsync(saved.Site, saved.Mac, saved.Key);

                await RouteAsync(summary, saved.Site, saved.AccountType, preferDeviceMac: deviceMac);
                return;
            }
            catch (Exception ex)
            {
                Console.WriteLine("[YRP] auto signin failed: " + ex.Message);
                AutoPanel.IsVisible = false;
                var retry = await Alert.ConfirmAsync("تعذّر الدخول التلقائي", ex.Message,
                    "إعادة المحاولة", "تغيير الحساب", AlertKind.Warning);
                if (!retry)
                {
                    await AnimateInAsync();
                    return;
                }
            }
        }
    }

    // ───────────── دخول مباشر بهذا الجهاز ─────────────

    private async void OnDeviceLoginCompleted(object? sender, EventArgs e) => await DeviceLoginAsync();

    private async void OnDeviceLoginClicked(object? sender, EventArgs e) => await DeviceLoginAsync();

    private async Task DeviceLoginAsync()
    {
        var site = (SiteEntry.Text ?? "").Trim();
        var mac = DeviceIdentity.MacAddress();
        var key = DeviceIdentity.DeviceKeyFor(mac);
        var username = (DeviceUserEntry.Text ?? "").Trim();

        SetBusy(true);
        try
        {
            var summary = await SignInMobileAsync(site, mac, key, username);
            await RouteAsync(summary, site, "mobile", preferDeviceMac: mac);
        }
        catch (Exception ex)
        {
            Console.WriteLine("[YRP] device signin failed: " + ex);
            await Alert.ErrorAsync("تعذّر الدخول بهذا الجهاز", ex.Message);
        }
        finally
        {
            SetBusy(false);
        }
    }

    /// <summary>
    /// يحاول الدخول بحساب الهاتف؛ إذا لم يكن موجودًا ويسمح الخادم بالتسجيل ينشئه.
    /// </summary>
    private async Task<DeviceSummary> SignInMobileAsync(string site, string mac, string key, string username)
    {
        try
        {
            return await _api.SignInAsync(site, mac, key);
        }
        catch (Exception ex) when (ex.GetType().Name.Contains("SignInRejected") && ShouldTryMobileRegister(ex.Message))
        {
            var regName = string.IsNullOrWhiteSpace(username) ? BuildDefaultUsername(mac) : username.Trim();
            return await _api.RegisterMobileAsync(site, mac, key, regName);
        }
    }

    /// <summary>
    /// عند أول فتح للمشروع على هاتف جديد: نجلب MAC الجهاز ومفتاحه المشتق منه،
    /// ثم نطلب من الخادم إنشاء السجل في قاعدة البيانات قبل أي محاولة دخول يدوية.
    /// </summary>
    private async Task PrepareFirstLaunchAsync(string mac)
    {
        var site = (SiteEntry.Text ?? "").Trim();
        var key = DeviceIdentity.DeviceKeyFor(mac);
        var username = BuildDefaultUsername(mac);
        DeviceStatusLabel.Text = "جاري تسجيل هذا الجهاز في قاعدة البيانات...";

        try
        {
            // status الذي يعيد not_paired يُترجم تلقائياً إلى register_mobile داخل SignInMobileAsync.
            var summary = await SignInMobileAsync(site, mac, key, username);
            if (!IsStillHere()) return;

            var account = string.IsNullOrWhiteSpace(summary.Username) ? username : summary.Username;
            Console.WriteLine($"[YRP] first-launch registered mac={mac} user={account}");
            DeviceStatusLabel.Text = "تم تسجيل الجهاز: " + account;
            await Task.Delay(400);
            if (!IsStillHere()) return;

            await RouteAsync(summary, site, "mobile", preferDeviceMac: mac);
        }
        catch (Exception ex)
        {
            if (!IsStillHere()) return;
            Console.WriteLine("[YRP] first-launch registration failed: " + ex.Message);
            DeviceStatusLabel.Text = "تعذّر تسجيل الجهاز، اضغط زر الدخول لإعادة المحاولة: " + ex.Message;
        }
    }

    private bool IsStillHere()
    {
        if (!_deviceMode) return false;
        var windowPage = Application.Current?.Windows.FirstOrDefault()?.Page;
        return windowPage is null
               || ReferenceEquals(windowPage, this)
               || (windowPage is NavigationPage nav && ReferenceEquals(nav.CurrentPage, this));
    }

    private static bool ShouldTryMobileRegister(string? message)
    {
        var m = (message ?? "").ToLowerInvariant();
        // الخادم يرد بـ not_paired عند غياب الجهاز، إضافة إلى رسائل الإصدارات القديمة.
        return m.Contains("not_paired") || m.Contains("not paired") || m.Contains("not registered")
               || m.Contains("not found") || m.Contains("غير موجود") || m.Contains("غير مسجل")
               || m.Contains("لم يتم") || m.Contains("no account") || m.Contains("register");
    }

    private static string BuildDefaultUsername(string mac)
    {
        var clean = new string((mac ?? "").Where(char.IsLetterOrDigit).ToArray());
        var tail = clean.Length >= 4 ? clean[^4..].ToUpperInvariant() : "MOB";
        return "YRP-" + tail;
    }

    // ───────────── الدخول بحساب آخر ─────────────

    private void OnMacCompleted(object? sender, EventArgs e) => KeyEntry.Focus();

    private async void OnKeyCompleted(object? sender, EventArgs e) => await LoginAsync();

    private async void OnLoginClicked(object? sender, EventArgs e) => await LoginAsync();

    private async Task LoginAsync()
    {
        var mac = (MacEntry.Text ?? "").Trim();
        var key = (KeyEntry.Text ?? "").Trim();
        var site = (SiteEntry.Text ?? "").Trim();

        if (mac.Length == 0 || key.Length == 0)
        {
            await Alert.WarningAsync("بيانات ناقصة", "أدخل MAC الجهاز وDevice Key لتسجيل الدخول.");
            return;
        }

        SetBusy(true);
        try
        {
            var summary = await _api.SignInAsync(site, mac, key);
            await RouteAsync(summary, site, "pc");
        }
        catch (Exception ex)
        {
            Console.WriteLine("[YRP] signin failed: " + ex);
            await Alert.ErrorAsync("تعذّر تسجيل الدخول", ex.Message);
        }
        finally
        {
            SetBusy(false);
        }
    }

    // ───────────── حفظ وتوجيه ─────────────

    private async Task RouteAsync(DeviceSummary summary, string site, string accountType, string? preferDeviceMac = null)
    {
        var mac = string.IsNullOrWhiteSpace(summary.Mac)
            ? (_deviceMode ? DeviceIdentity.MacAddress() : (MacEntry.Text ?? "").Trim())
            : summary.Mac;
        var key = string.IsNullOrWhiteSpace(summary.DeviceKey)
            ? (_deviceMode ? DeviceIdentity.DeviceKeyFor(mac) : (KeyEntry.Text ?? "").Trim())
            : summary.DeviceKey;

        var resolvedType = string.IsNullOrWhiteSpace(summary.AccountType) ? accountType : summary.AccountType;
        if (string.Equals(resolvedType, "pc", StringComparison.OrdinalIgnoreCase)
            && !string.IsNullOrWhiteSpace(preferDeviceMac)
            && string.Equals(mac, preferDeviceMac, StringComparison.OrdinalIgnoreCase))
        {
            resolvedType = "mobile";
        }

        AppStorage.Save(new AppAccount(
            site, mac, key, summary.Username ?? "",
            resolvedType,
            ApiService.WhatsAppUrl(summary)));

        if (summary.NeedsCoupon)
            App.Show(new CouponPage(summary));
        else
            App.Show(new MainShellPage(summary));
        await Task.CompletedTask;
    }

    // ───────────── مساعدات الواجهة ─────────────

    private async void OnPasteMacTapped(object? sender, TappedEventArgs e)
    {
        var text = await ReadClipboardAsync();
        if (text.Length > 0) MacEntry.Text = text;
    }

    private async void OnPasteKeyTapped(object? sender, TappedEventArgs e)
    {
        var text = await ReadClipboardAsync();
        if (text.Length > 0) KeyEntry.Text = text;
    }

    private static async Task<string> ReadClipboardAsync()
    {
        try { return (await Clipboard.Default.GetTextAsync())?.Trim() ?? ""; }
        catch { return ""; }
    }

    private void OnToggleKeyTapped(object? sender, TappedEventArgs e)
    {
        KeyEntry.IsPassword = !KeyEntry.IsPassword;
        EyeGlyph.Text = KeyEntry.IsPassword ? Fa.Eye : Fa.EyeSlash;
    }

    private void OnAdvancedTapped(object? sender, TappedEventArgs e)
        => AdvancedPanel.IsVisible = !AdvancedPanel.IsVisible;

    private async void OnAddXtreamClicked(object? sender, EventArgs e)
        => await Navigation.PushAsync(new XtreamSourcePage());

    private void SetBusy(bool busy)
    {
        Busy.IsRunning = busy;
        DeviceLoginButton.IsEnabled = !busy;
        LoginButton.IsEnabled = !busy;
    }
}