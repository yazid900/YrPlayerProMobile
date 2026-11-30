using System.Collections.ObjectModel;
using Microsoft.Maui.ApplicationModel;
using YrPlayerProMobile.Models;
using YrPlayerProMobile.Services;

namespace YrPlayerProMobile.Views;

public partial class PlaylistsPage : ContentPage
{
    private readonly ApiService _api = new();
    private readonly PlaylistService _playlists = new();
    private readonly CacheService _cache = new();
    private CancellationTokenSource? _skeletonFlow;
    private DeviceSummary _summary;
    private bool _isLoading;
    private double _progress;
    private string _progressText = "جاري الاتصال...";

    public ObservableCollection<RemotePlaylist> Items { get; } = [];

    public bool IsLoading
    {
        get => _isLoading;
        set { _isLoading = value; OnPropertyChanged(); }
    }

    public double Progress
    {
        get => _progress;
        set { _progress = value; OnPropertyChanged(); }
    }

    public string ProgressText
    {
        get => _progressText;
        set { _progressText = value; OnPropertyChanged(); }
    }

    public PlaylistsPage(DeviceSummary summary)
    {
        InitializeComponent();
        BindingContext = this;
        _summary = summary;
        foreach (var item in summary.Items) Items.Add(item);
        foreach (var local in XtreamStore.Load()) Items.Add(local);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        UiMotion.AttachPressTree(this);
        MiniPlayerBar.Refresh(this);
        Header.Opacity = 0;
        Header.TranslationY = 10;
        List.Opacity = 0;
        await Task.WhenAll(Header.FadeToAsync(1, 220, Easing.SinOut), Header.TranslateToAsync(0, 0, 220, Easing.SinOut));
        await List.FadeToAsync(1, 220, Easing.SinOut);
    }

    protected override void OnDisappearing()
    {
        StopSkeleton();
        base.OnDisappearing();
    }

    private void SetLoading(bool busy)
    {
        IsLoading = busy;
        if (busy)
        {
            StopSkeleton();
            _skeletonFlow = new CancellationTokenSource();
            foreach (var card in SkeletonGroup.Children.OfType<VisualElement>())
                _ = UiMotion.ShimmerAsync(card, _skeletonFlow.Token);
        }
        else
        {
            StopSkeleton();
        }
    }

    private void StopSkeleton()
    {
        _skeletonFlow?.Cancel();
        _skeletonFlow?.Dispose();
        _skeletonFlow = null;
    }

    private async void OnCardLoaded(object? sender, EventArgs e)
    {
        if (sender is not VisualElement card || card.Opacity >= 1) return;
        card.Opacity = 0;
        card.TranslationY = 8;
        await card.FadeToAsync(1, 180, Easing.SinOut);
        await card.TranslateToAsync(0, 0, 180, Easing.SinOut);
    }

    private async void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not RemotePlaylist playlist) return;
        List.SelectedItem = null;
        await OpenAsync(playlist);
    }

    private async Task OpenAsync(RemotePlaylist playlist)
    {
        SetLoading(true);
        Progress = 0;
        ProgressText = "جاري الاتصال...";

        try
        {
            var key = CacheKey(playlist);
            var cached = await Task.Run(() =>
            {
                var ok = _cache.TryLoad(key, out var channels);
                return (ok, channels);
            });
            if (cached.ok && cached.channels.Count > 0)
            {
                Progress = 1;
                ProgressText = "تم التحميل من الكاش";
                await Navigation.PushAsync(new ChannelsPage(playlist, cached.channels));
                return;
            }

            var reporter = new Progress<LoadProgress>(p =>
            {
                Progress = p.Percent / 100d;
                ProgressText = p.Text;
            });
            var channels = await _playlists.LoadAsync(playlist, reporter);
            if (channels.Count == 0)
            {
                await Alert.InfoAsync("لا توجد قنوات", "الرابط لا يحتوي على قنوات. جرّب قائمة أخرى.");
                return;
            }

            await Task.Run(() => _cache.Save(key, channels));
            await Navigation.PushAsync(new ChannelsPage(playlist, channels));
        }
        catch (Exception ex)
        {
            Console.WriteLine("[YRP] open failed: " + ex);
            await Alert.ErrorAsync("تعذّر التحميل", ex.Message);
        }
        finally
        {
            SetLoading(false);
        }
    }

    private string CacheKey(RemotePlaylist playlist)
    {
        var saved = AppStorage.Load();
        return string.Join("|",
            saved.Mac,
            playlist.Id,
            _summary.Version,
            playlist.Type,
            playlist.M3uUrl,
            playlist.XtreamServer,
            playlist.XtreamUser,
            playlist.XtreamPassword);
    }

    private async void OnRefreshClicked(object? sender, EventArgs e)
    {
        var saved = AppStorage.Load();
        SetLoading(true);
        ProgressText = "جاري مزامنة القوائم...";
        try
        {
            _summary = await _api.SignInAsync(saved.Site, saved.Mac, saved.Key);
            Items.Clear();
            foreach (var item in _summary.Items) Items.Add(item);
            foreach (var local in XtreamStore.Load()) Items.Add(local);
            _cache.RemoveMissing(Items.Select(CacheKey));
        }
        catch (Exception ex)
        {
            await Alert.ErrorAsync("تعذّر الاتصال", ex.Message);
        }
        finally
        {
            SetLoading(false);
        }
    }

    private async void OnAddFromSiteClicked(object? sender, EventArgs e)
    {
        var account = AppStorage.Load();
        if (string.IsNullOrWhiteSpace(account.Mac) || string.IsNullOrWhiteSpace(account.Key))
        {
            await Alert.ErrorAsync("تعذّر الفتح", "بيانات الحساب غير مكتملة.");
            return;
        }

        SetLoading(true);
        ProgressText = "جاري فتح الموقع...";
        try
        {
            var session = await _api.WebsiteSessionAsync(account.Site, account.Mac, account.Key);
            if (string.IsNullOrWhiteSpace(session.Token))
                throw new InvalidOperationException("لم يتم الحصول على جلسة الموقع.");
            await Launcher.OpenAsync(new Uri(ApiService.DashboardUrl(account.Site, account.Mac, account.Key, session.Token)));
        }
        catch (Exception ex)
        {
            await Alert.ErrorAsync("تعذّر الفتح", ex.Message);
        }
        finally
        {
            SetLoading(false);
        }
    }

    private void OnMenuClicked(object? sender, EventArgs e) => MainShellPage.Current?.OpenMenu();

    private async void OnAddXtreamClicked(object? sender, EventArgs e)
        => await Navigation.PushAsync(new XtreamSourcePage());

    private async void OnLogoutClicked(object? sender, EventArgs e)
    {
        var confirm = await Alert.ConfirmAsync("تسجيل الخروج", "هل تريد مسح بيانات الدخول من هذا الهاتف؟", "نعم، اخرج", "إلغاء", AlertKind.Warning);
        if (!confirm) return;
        AppStorage.Clear();
        await Task.Run(_cache.Clear);
        App.Show(new PairingPage());
    }
}
