using System.Collections.ObjectModel;
using System.Text.RegularExpressions;
using YrPlayerProMobile.Models;
using YrPlayerProMobile.Services;

namespace YrPlayerProMobile.Views;

/// <summary>صفحة قائمة القنوات وحدها: تصنيفات + بحث + شبكة 3 أعمدة. اللمس على قناة يفتح صفحة المشاهدة.</summary>
public partial class ChannelsPage : ContentPage
{
    private static readonly Regex BeInName = new(@"(?:^|\W)be[\s\W_-]*in(?:\W|$)|بي\s*إن",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private readonly RemotePlaylist _playlist;
    private readonly List<Channel> _all;
    private string _query = "";
    private string _selectedCategory = "الكل";
    private string _countText = "";
    private bool _opening;

    // تحميل تدريجي: نُبقي كل القنوات في الذاكرة، لكن نُظهر دفعة صغيرة فقط ونضيف غيرها عند الاقتراب من نهاية القائمة.
    private const int PageSize = 60;
    private List<Channel> _filtered = [];
    private int _loadedCount;
    private CancellationTokenSource? _refreshCts;

    public ObservableCollection<Channel> Visible { get; } = [];
    public ObservableCollection<string> Categories { get; } = [];

    public string SelectedCategory
    {
        get => _selectedCategory;
        set { _selectedCategory = value; OnPropertyChanged(); }
    }

    public string CountText
    {
        get => _countText;
        set { _countText = value; OnPropertyChanged(); }
    }

    public ChannelsPage(RemotePlaylist playlist, List<Channel> channels)
    {
        InitializeComponent();
        BindingContext = this;
        _playlist = playlist;
        _all = SortChannels(channels.Where(c => c.Kind == "Live"));
        Title = playlist.Name;
        RebuildCategories();
        RefreshVisible();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        _opening = false;
        UiMotion.AttachPressTree(this);
        await UiMotion.RevealAsync(this);
    }

    private async void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not Channel channel) return;
        ChannelList.SelectedItem = null;
        if (_opening) return;
        _opening = true;
        // التنقّل سابق/تالي يستخدم القائمة المفلترة كاملة، حتى لو كانت القائمة المرئية محمّلة تدريجياً.
        var navigationList = _filtered.Count > 0 ? _filtered.ToList() : Visible.ToList();
        await Navigation.PushAsync(new WatchPage(_playlist, navigationList, channel));
    }

    private async void OnCardLoaded(object? sender, EventArgs e)
    {
        if (sender is not VisualElement card || card.Opacity >= 1) return;
        card.Opacity = 0;
        card.TranslationY = 8;
        await card.FadeToAsync(1, 160, Easing.SinOut);
        await card.TranslateToAsync(0, 0, 160, Easing.SinOut);
    }

    private static List<Channel> SortChannels(IEnumerable<Channel> source)
        => source
            .Select((channel, index) => new { channel, index })
            .OrderBy(x => GroupOf(x.channel.Name))
            .ThenBy(x => x.channel.Name ?? "", new NaturalComparer())
            .ThenBy(x => x.index)
            .Select(x => x.channel)
            .ToList();

    private static int GroupOf(string? name)
    {
        var text = name ?? "";
        if (BeInName.IsMatch(text)) return 0;
        if (HasArabic(text)) return 1;
        return 2;
    }

    private static bool HasArabic(string? text)
        => !string.IsNullOrEmpty(text) && text.Any(c => c >= '\u0600' && c <= '\u06FF');

    private sealed class NaturalComparer : IComparer<string>
    {
        public int Compare(string? x, string? y)
        {
            x ??= "";
            y ??= "";
            var i = 0;
            var j = 0;
            while (i < x.Length && j < y.Length)
            {
                if (char.IsDigit(x[i]) && char.IsDigit(y[j]))
                {
                    var a = 0;
                    var b = 0;
                    while (i < x.Length && char.IsDigit(x[i])) a = a * 10 + (x[i++] - '0');
                    while (j < y.Length && char.IsDigit(y[j])) b = b * 10 + (y[j++] - '0');
                    if (a != b) return a.CompareTo(b);
                }
                else
                {
                    if (x[i] != y[j]) return StringComparer.CurrentCulture.Compare(x[i].ToString(), y[j].ToString());
                    i++;
                    j++;
                }
            }
            return (x.Length - i).CompareTo(y.Length - j);
        }
    }

    private void RebuildCategories()
    {
        Categories.Clear();
        Categories.Add("الكل");
        foreach (var name in _all
                     .Select(c => c.Category?.Trim())
                     .Where(c => !string.IsNullOrWhiteSpace(c) && c != "الكل")
                     .Distinct(StringComparer.OrdinalIgnoreCase)
                     .OrderBy(c => GroupOf(c))
                     .ThenBy(c => c, StringComparer.CurrentCulture))
        {
            Categories.Add(name!);
        }
        if (!Categories.Contains(SelectedCategory)) SelectedCategory = "الكل";
    }

    private async void OnSearchChanged(object sender, TextChangedEventArgs e)
    {
        _query = e.NewTextValue ?? "";
        await RefreshVisibleAsync();
    }

    private async void OnCategoryChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_all is null) return;
        var selected = e.CurrentSelection.FirstOrDefault() as string;
        SelectedCategory = string.IsNullOrWhiteSpace(selected) ? "الكل" : selected;
        await RefreshVisibleAsync();
    }

    /// <summary>يُستدعى عند اقتراب المستخدم من نهاية القائمة المرئية.</summary>
    private void OnMoreItemsNeeded(object? sender, EventArgs e) => LoadNextPage();

    private void RefreshVisible()
    {
        if (_all is null) return;
        _filtered = FilterChannels(_query, SelectedCategory, CancellationToken.None);
        _loadedCount = 0;
        Visible.Clear();
        LoadNextPage();
        CountText = $"{_filtered.Count:N0} قناة · {SelectedCategory}";
    }

    private async Task RefreshVisibleAsync()
    {
        if (_all is null) return;

        _refreshCts?.Cancel();
        var cts = new CancellationTokenSource();
        _refreshCts = cts;

        var query = _query;
        var category = SelectedCategory;
        List<Channel> filtered;
        try
        {
            // الفلترة على 16 ألف قناة تتم خارج خيط الواجهة حتى لا تتجمد الشاشة أثناء الكتابة.
            filtered = await Task.Run(() => FilterChannels(query, category, cts.Token), cts.Token);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        if (!ReferenceEquals(_refreshCts, cts) || cts.IsCancellationRequested) return;

        _filtered = filtered;
        _loadedCount = 0;
        Visible.Clear();
        LoadNextPage();
        CountText = $"{_filtered.Count:N0} قناة · {category}";
    }

    private List<Channel> FilterChannels(string query, string category, CancellationToken token)
    {
        var result = new List<Channel>();
        var allCategories = string.Equals(category, "الكل", StringComparison.OrdinalIgnoreCase);
        var hasQuery = !string.IsNullOrWhiteSpace(query);
        var q = hasQuery ? query.Trim() : "";

        foreach (var channel in _all)
        {
            token.ThrowIfCancellationRequested();

            if (!allCategories &&
                !string.Equals(channel.Category?.Trim(), category, StringComparison.OrdinalIgnoreCase))
                continue;

            if (hasQuery &&
                !(channel.Name ?? "").Contains(q, StringComparison.OrdinalIgnoreCase) &&
                !(channel.Category ?? "").Contains(q, StringComparison.OrdinalIgnoreCase))
                continue;

            result.Add(channel);
        }
        return result;
    }

    private void LoadNextPage()
    {
        if (_loadedCount >= _filtered.Count) return;

        var end = Math.Min(_loadedCount + PageSize, _filtered.Count);
        for (var i = _loadedCount; i < end; i++)
            Visible.Add(_filtered[i]);
        _loadedCount = end;
    }
}
