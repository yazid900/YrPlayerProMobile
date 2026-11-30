using YrPlayerProMobile.Views;

namespace YrPlayerProMobile;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        return new Window(CreateNavigation(new SplashPage()));
    }

    public static NavigationPage CreateNavigation(Page page)
    {
        if (!string.IsNullOrWhiteSpace(page.Title)) SetArabicTitle(page, page.Title);
        return new NavigationPage(page)
        {
            BarBackgroundColor = Color.FromArgb("#006233"),
            BarTextColor = Color.FromArgb("#FFFFFF"),
            FlowDirection = FlowDirection.RightToLeft
        };
    }

    /// <summary>عنوان الشريط العلوي بنفس خط Tajawal المستخدم في باقي الشاشات.</summary>
    public static void SetArabicTitle(Page page, string title)
        => NavigationPage.SetTitleView(page, new Label
        {
            Text = title,
            FontFamily = "Tajawal",
            FontSize = 18,
            TextColor = Color.FromArgb("#FFFFFF"),
            HorizontalTextAlignment = TextAlignment.Center,
            VerticalTextAlignment = TextAlignment.Center,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center
        });

    public static void Show(Page page)
    {
        var app = Application.Current;
        if (app is null || app.Windows.Count == 0) return;
        app.Windows[0].Page = page is FlyoutPage ? page : CreateNavigation(page);
    }
}
