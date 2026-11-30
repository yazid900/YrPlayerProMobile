using Microsoft.Maui.ApplicationModel;
using YrPlayerProMobile.Models;
using YrPlayerProMobile.Services;

namespace YrPlayerProMobile.Views;

/// <summary>
/// صفحة المشاهدة: المشغّل وحده بملء الشاشة وبالعرض. أزرار فوق الفيديو (رجوع، سابق/تالي، تشغيل/إيقاف،
/// نسبة العرض، إعادة تحميل، درج القنوات)، لمسة لإظهارها/إخفائها، وسحب لأعلى/أسفل لتغيير القناة.
/// </summary>
public partial class WatchPage : ContentPage
{
    private static readonly (Aspect Aspect, string Name)[] AspectModes =
    {
        (Aspect.AspectFit, "ملائم للشاشة"),
        (Aspect.AspectFill, "ملء الشاشة (قص الأطراف)"),
        (Aspect.Fill, "تمديد")
    };

    private readonly StatsService _stats = new();
    private readonly RemotePlaylist _playlist;
    private readonly List<Channel> _list;
    private Channel _current;
    private CancellationTokenSource? _hideTimer;
    private bool _started;
    private bool _controlsVisible = true;
    private bool _drawerOpen;
    private bool _suppressSelection;
    private bool _isPlaying;
    private int _aspectIndex;
    private int _autoRetries;
    private bool _retrying;

    public WatchPage(RemotePlaylist playlist, List<Channel> channels, Channel start)
    {
        InitializeComponent();
        NavigationPage.SetHasNavigationBar(this, false);
        _playlist = playlist;
        _list = channels.Count > 0 ? channels : new List<Channel> { start };
        _current = start;

        DrawerList.ItemsSource = _list;
        DrawerCount.Text = $"{_list.Count:N0} قناة";
        Player.StateChanged += OnPlayerStateChanged;
        Player.MediaFailed += OnPlayerFailed;
    }

    // ───────────── دورة حياة الصفحة ─────────────

    protected override void OnAppearing()
    {
        base.OnAppearing();
        ScreenService.EnterWatchMode();          // يعاد تطبيقه بعد أي نافذة منبثقة
        ShowControls();
        if (_started) return;
        _started = true;
        Play(_current);
    }

    protected override void OnNavigatedFrom(NavigatedFromEventArgs args)
    {
        base.OnNavigatedFrom(args);
        _hideTimer?.Cancel();
        try
        {
            Player.StateChanged -= OnPlayerStateChanged;
            Player.MediaFailed -= OnPlayerFailed;
            Player.Stop();
            Player.Handler?.DisconnectHandler();
        }
        catch (Exception ex)
        {
            Console.WriteLine("[YRP] watch cleanup: " + ex.Message);
        }
        ScreenService.ExitWatchMode();
    }

    protected override bool OnBackButtonPressed()
    {
        if (_drawerOpen)
        {
            _ = SetDrawerAsync(false);
            return true;
        }
        return base.OnBackButtonPressed();
    }

    // ───────────── التشغيل ─────────────

    private void Play(Channel channel)
    {
        _current = channel;
        _isPlaying = false;
        UpdatePlayGlyph();
        HideStatus();
        SetSpinner(true);

        ChannelName.Text = channel.Name;
        var index = _list.IndexOf(channel);
        ChannelMeta.Text = string.IsNullOrWhiteSpace(channel.Category)
            ? $"{index + 1} / {_list.Count}"
            : $"{channel.Category} · {index + 1} / {_list.Count}";
        LogoImage.Source = string.IsNullOrWhiteSpace(channel.LogoUrl) ? "channel_placeholder" : channel.LogoUrl;

        _stats.Record(channel);
        MiniPlayerBar.SetCurrent(_playlist, _list, channel);

        _suppressSelection = true;
        DrawerList.SelectedItem = channel;
        _suppressSelection = false;

        try
        {
            Player.Source = channel.Url;
            Player.Play();
        }
        catch (Exception ex)
        {
            ShowError("تعذّر تشغيل القناة: " + ex.Message);
        }
    }

    private void Step(int delta)
    {
        if (_list.Count == 0) return;
        var index = _list.IndexOf(_current);
        if (index < 0) index = 0;
        _autoRetries = 0;
        Play(_list[(index + delta + _list.Count) % _list.Count]);
        ShowControls();
    }

    private void OnPlayerStateChanged(object? sender, object e)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            var newState = e?.GetType().GetProperty("NewState")?.GetValue(e)?.ToString() ?? "";
            switch (newState)
            {
                case "Opening":
                case "Buffering":
                    SetSpinner(true);
                    break;
                case "Playing":
                    _autoRetries = 0;
                    _isPlaying = true;
                    SetSpinner(false);
                    HideStatus();
                    UpdatePlayGlyph();
                    ScheduleHide();
                    break;
                case "Paused":
                    _isPlaying = false;
                    SetSpinner(false);
                    UpdatePlayGlyph();
                    break;
                case "Failed":
                    HandleFailure("تعذّر تشغيل هذه القناة");
                    break;
                default:
                    SetSpinner(false);
                    break;
            }
        });
    }

    private void OnPlayerFailed(object? sender, object e)
        => MainThread.BeginInvokeOnMainThread(() => HandleFailure("تعذّر تشغيل هذه القناة"));

    /// <summary>محاولة إعادة واحدة تلقائياً، ثم رسالة مع زر إعادة المحاولة.</summary>
    private async void HandleFailure(string message)
    {
        if (_retrying) return;           // حدثا Failed وMediaFailed يصلان معاً أحياناً
        if (_autoRetries < 1)
        {
            _retrying = true;
            _autoRetries++;
            SetSpinner(true);
            await Task.Delay(1500);
            _retrying = false;
            Play(_current);
            return;
        }
        ShowError(message);
    }

    private void ShowError(string message)
    {
        SetSpinner(false);
        StatusLabel.Text = message;
        StatusLabel.IsVisible = true;
        RetryButton.IsVisible = true;
        StatusPanel.InputTransparent = false;
        ShowControls(autoHide: false);
    }

    private void HideStatus()
    {
        StatusLabel.IsVisible = false;
        RetryButton.IsVisible = false;
        StatusPanel.InputTransparent = true;
    }

    private void SetSpinner(bool on)
    {
        Spinner.IsVisible = on;
        Spinner.IsRunning = on;
    }

    private void UpdatePlayGlyph() => PlayGlyph.Text = _isPlaying ? Fa.Pause : Fa.Play;

    // ───────────── إظهار/إخفاء الأزرار ─────────────

    private async void ShowControls(bool autoHide = true)
    {
        _hideTimer?.Cancel();
        if (!_controlsVisible || !Controls.IsVisible)
        {
            _controlsVisible = true;
            Controls.IsVisible = true;
            await Controls.FadeToAsync(1, 150, Easing.SinOut);
        }
        if (autoHide) ScheduleHide();
    }

    private void ScheduleHide()
    {
        _hideTimer?.Cancel();
        if (!_isPlaying || _drawerOpen) return;
        var cts = new CancellationTokenSource();
        _hideTimer = cts;
        _ = HideAfterAsync(cts.Token);
    }

    private async Task HideAfterAsync(CancellationToken token)
    {
        try
        {
            await Task.Delay(4000, token);
            await HideControlsAsync();
        }
        catch (TaskCanceledException) { /* أُلغي المؤقّت */ }
    }

    private async Task HideControlsAsync()
    {
        if (!_controlsVisible || _drawerOpen) return;
        _controlsVisible = false;
        await Controls.FadeToAsync(0, 220, Easing.SinIn);
        Controls.IsVisible = false;
    }

    private async void OnToggleControls(object? sender, TappedEventArgs e)
    {
        if (_drawerOpen)
        {
            await SetDrawerAsync(false);
            return;
        }
        if (_controlsVisible) { _hideTimer?.Cancel(); await HideControlsAsync(); }
        else ShowControls();
    }

    // ───────────── الأزرار ─────────────

    private async void OnBackTapped(object? sender, TappedEventArgs e) => await Navigation.PopAsync();

    private void OnPreviousTapped(object? sender, TappedEventArgs e) => Step(-1);

    private void OnNextTapped(object? sender, TappedEventArgs e) => Step(1);

    private void OnSwipedUp(object? sender, SwipedEventArgs e) => Step(1);

    private void OnSwipedDown(object? sender, SwipedEventArgs e) => Step(-1);

    private void OnPlayPauseTapped(object? sender, TappedEventArgs e)
    {
        if (_isPlaying) Player.Pause(); else Player.Play();
        ShowControls();
    }

    private void OnRetryTapped(object? sender, TappedEventArgs e)
    {
        _autoRetries = 0;
        Play(_current);
    }

    private void OnRefreshTapped(object? sender, TappedEventArgs e)
    {
        _autoRetries = 0;
        Play(_current);
        ShowControls();
    }

    private async void OnAspectTapped(object? sender, TappedEventArgs e)
    {
        _aspectIndex = (_aspectIndex + 1) % AspectModes.Length;
        Player.Aspect = AspectModes[_aspectIndex].Aspect;
        await ShowToastAsync(AspectModes[_aspectIndex].Name);
        ShowControls();
    }

    private async Task ShowToastAsync(string text)
    {
        ToastLabel.Text = text;
        await Toast.FadeToAsync(1, 140);
        await Task.Delay(1100);
        await Toast.FadeToAsync(0, 220);
    }

    // ───────────── درج القنوات ─────────────

    private async void OnDrawerTapped(object? sender, TappedEventArgs e) => await SetDrawerAsync(!_drawerOpen);

    private async Task SetDrawerAsync(bool open)
    {
        if (open == _drawerOpen) return;
        _drawerOpen = open;
        _hideTimer?.Cancel();

        if (open)
        {
            Drawer.TranslationX = Drawer.WidthRequest;   // خارج الشاشة من جهة اليمين (RTL)
            Drawer.IsVisible = true;
            await Drawer.TranslateToAsync(0, 0, 220, Easing.SinOut);
            DrawerList.ScrollTo(_current, position: ScrollToPosition.Center, animate: false);
        }
        else
        {
            await Drawer.TranslateToAsync(Drawer.WidthRequest, 0, 180, Easing.SinIn);
            Drawer.IsVisible = false;
            ScheduleHide();
        }
    }

    private async void OnDrawerSelection(object? sender, SelectionChangedEventArgs e)
    {
        if (_suppressSelection) return;
        if (e.CurrentSelection.FirstOrDefault() is not Channel channel || channel == _current) return;
        _autoRetries = 0;
        Play(channel);
        await SetDrawerAsync(false);
    }
}
