using YrPlayerProMobile.Models;
using YrPlayerProMobile.Services;

namespace YrPlayerProMobile.Views;

public partial class XtreamSourcePage : ContentPage
{
    private readonly PlaylistService _playlists = new();

    public XtreamSourcePage()
    {
        InitializeComponent();
        NavigationPage.SetHasNavigationBar(this, true);
    }

    private void OnUserCompleted(object? sender, EventArgs e) => PasswordEntry.Focus();

    private async void OnPasswordCompleted(object? sender, EventArgs e) => await ConnectAsync();

    private async void OnConnectClicked(object? sender, EventArgs e) => await ConnectAsync();

    private async Task ConnectAsync()
    {
        var server = (ServerEntry.Text ?? "").Trim().TrimEnd('/');
        var user = (UserEntry.Text ?? "").Trim();
        var password = (PasswordEntry.Text ?? "").Trim();

        if (string.IsNullOrWhiteSpace(server) || string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(password))
        {
            await Alert.WarningAsync("بيانات ناقصة", "أدخل رابط السيرفر واسم المستخدم وكلمة المرور.");
            return;
        }

        if (!server.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
            !server.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            server = "http://" + server;

        SetBusy(true);
        try
        {
            var playlist = new RemotePlaylist
            {
                Id = "xtream-local-" + Guid.NewGuid().ToString("N")[..8],
                Name = "Xtream · " + user,
                Type = "xtream",
                XtreamServer = server,
                XtreamUser = user,
                XtreamPassword = password,
                IsActive = true
            };

            ProgressText = "جاري الاتصال...";
            var reporter = new Progress<LoadProgress>(p => ProgressText = p.Text);
            var channels = await _playlists.LoadAsync(playlist, reporter);
            if (channels.Count == 0)
            {
                await Alert.InfoAsync("لا توجد قنوات", "لم يتم العثور على قنوات مباشرة في هذا المصدر.");
                return;
            }

            XtreamStore.Save(playlist);
            await Navigation.PushAsync(new ChannelsPage(playlist, channels));
        }
        catch (Exception ex)
        {
            await Alert.ErrorAsync("تعذّر الاتصال", ex.Message);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private string _progressText = "جاري الاتصال...";

    private string ProgressText
    {
        get => _progressText;
        set
        {
            _progressText = value;
            BusyStatus.Text = value;
        }
    }

    private void OnTogglePasswordTapped(object? sender, TappedEventArgs e)
        => PasswordEntry.IsPassword = !PasswordEntry.IsPassword;

    private void SetBusy(bool busy)
    {
        Busy.IsRunning = busy;
        ConnectButton.IsEnabled = !busy;
        BusyStatus.IsVisible = busy;
        if (busy) ProgressText = "جاري تحميل القنوات...";
    }
}