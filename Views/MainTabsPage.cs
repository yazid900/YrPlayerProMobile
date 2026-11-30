using YrPlayerProMobile.Models;
using YrPlayerProMobile.Services;

namespace YrPlayerProMobile.Views;

/// <summary>
/// يدير التبويبات الأربعة. نستخدم شريطاً مرسوماً داخل التطبيق بدلاً من شريط أندرويد،
/// لأن شريط أندرويد يصبغ الأيقونات بلون واحد ويخفي الأشكال ثلاثية الأبعاد.
/// </summary>
public sealed class MainTabsPage
{
    public static MainTabsPage? Current { get; private set; }

    private readonly NavigationPage[] _pages;
    private readonly BottomTabBar[] _bars;
    private int _current;

    public Page CurrentPage => _pages[_current];

    public int Count => _pages.Length;

    public MainTabsPage(DeviceSummary summary)
    {
        Current = this;

        _pages = new[]
        {
            Build(new PlaylistsPage(summary), Fa.Tv, "القنوات", 0),
            Build(new FavoritesPage(), Fa.Star, "الأكثر مشاهدة", 1),
            Build(new AboutPage(), Fa.Info, "عن التطبيق", 2),
            Build(new ProfilePage(), Fa.User, "حسابي", 3)
        };

        _bars = new BottomTabBar[_pages.Length];
        for (var i = 0; i < _pages.Length; i++)
        {
            var page = (ContentPage)_pages[i].CurrentPage;
            _bars[i] = BottomTabBar.Attach(page, i, SwitchTab);
        }
    }

    public void SwitchTab(int index)
    {
        if (index < 0 || index >= _pages.Length) return;
        _current = index;
        for (var i = 0; i < _bars.Length; i++) _bars[i].ActiveIndex = index;

        var shell = MainShellPage.Current;
        if (shell is not null)
        {
            shell.Detail = CurrentPage;
            shell.CloseMenu();
            if (_pages[index].CurrentPage is ContentPage content) _ = UiMotion.RevealAsync(content);
        }
    }

    private NavigationPage Build(ContentPage page, string glyph, string title, int index)
    {
        App.SetArabicTitle(page, title);
        page.Title = title;
        page.FlowDirection = FlowDirection.RightToLeft;

        return new NavigationPage(page)
        {
            Title = title,
            IconImageSource = Fa.Icon(glyph),
            BarBackgroundColor = Color.FromArgb("#006233"),
            BarTextColor = Color.FromArgb("#FFFFFF"),
            FlowDirection = FlowDirection.RightToLeft
        };
    }
}
