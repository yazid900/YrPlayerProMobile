using System.Collections.ObjectModel;
using YrPlayerProMobile.Models;
using YrPlayerProMobile.Services;

namespace YrPlayerProMobile.Views;

public partial class FavoritesPage : ContentPage
{
    private StatsService _stats = new();
    private List<Channel> _top = [];

    public ObservableCollection<Channel> Items { get; } = [];

    public FavoritesPage()
    {
        InitializeComponent();
        BindingContext = this;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        _stats = new StatsService();
        _top = _stats.Top();
        Items.Clear();
        foreach (var channel in _top) Items.Add(channel);
        UiMotion.AttachPressTree(this);
        MiniPlayerBar.Refresh(this);
        await UiMotion.RevealAsync(this);
    }

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not Channel channel) return;
        List.SelectedItem = null;
        var playlist = new RemotePlaylist
        {
            Id = "favorites",
            Name = "الأكثر مشاهدة",
            Type = "live",
            IsActive = true
        };
        Navigation.PushAsync(new WatchPage(playlist, _top, channel));
    }
}
