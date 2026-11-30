using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls.Shapes;
using YrPlayerProMobile.Models;
using YrPlayerProMobile.Services;
using AppTheme = YrPlayerProMobile.Services.AppTheme;

namespace YrPlayerProMobile.Views;

/// <summary>القائمة الجانبية: بطاقة حساب بيضاء وعناصر بنمط Yacine بأيقونات FontAwesome.</summary>
public sealed class SideMenuPage : ContentPage
{
    private readonly StackLayout _body;
    private readonly DeviceSummary _summary;

    public SideMenuPage(DeviceSummary summary)
    {
        NavigationPage.SetHasNavigationBar(this, false);
        Background = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(0, 1),
            GradientStops = new GradientStopCollection
            {
                new GradientStop(Color.FromArgb(AppTheme.BgTop), 0),
                new GradientStop(Color.FromArgb(AppTheme.BgBottom), 1)
            }
        };
        Title = "القائمة";
        FlowDirection = FlowDirection.RightToLeft;
        _summary = summary;

        var username = string.IsNullOrWhiteSpace(summary.Username) ? "الحساب المسجّل" : summary.Username;
        var planText = summary.AccountType == "mobile"
            ? summary.Plan == "lifetime"
                ? "مدى الحياة"
                : summary.TrialDaysLeft > 0 ? $"تجربة · متبقٍ {summary.TrialDaysLeft} يوم" : "بحاجة إلى كود"
            : "حساب الكمبيوتر";

        _body = new StackLayout
        {
            Spacing = 2,
            Padding = new Thickness(0, 28, 0, 16),
            Children =
            {
                new Border
                {
                    Margin = new Thickness(12, 0, 12, 14),
                    Padding = new Thickness(16, 18),
                    BackgroundColor = Colors.White,
                    Stroke = Color.FromArgb(AppTheme.CardStroke),
                    StrokeThickness = 2,
                    StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(20) },
                    Content = new StackLayout
                    {
                        Spacing = 6,
                        HorizontalOptions = LayoutOptions.Center,
                        Children =
                        {
                            new Image { Source = "yrp3d_logo.png", WidthRequest = 84, HeightRequest = 84, Aspect = Aspect.AspectFit },
                            new Label { Text = "Yr Player Pro", FontFamily = "Tajawal", FontSize = 22, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb(AppTheme.Ink), HorizontalOptions = LayoutOptions.Center },
                            new Label { Text = username, FontFamily = "Tajawal", FontSize = 15, TextColor = Color.FromArgb(AppTheme.InkSoft), HorizontalOptions = LayoutOptions.Center },
                            new Border
                            {
                                Padding = new Thickness(12, 4),
                                BackgroundColor = Color.FromArgb(AppTheme.Tint),
                                Stroke = Colors.Transparent,
                                HorizontalOptions = LayoutOptions.Center,
                                StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(12) },
                                Content = new Label { Text = planText, FontFamily = "Tajawal", FontSize = 12, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb(AppTheme.Ink) }
                            },
                            new Label { Text = summary.Mac, FontFamily = "Tajawal", FontSize = 11, TextColor = Color.FromArgb(AppTheme.Inactive), HorizontalOptions = LayoutOptions.Center }
                        }
                    }
                },
                Item(Fa.Tv, "القنوات", () => Shell(0)),
                Item(Fa.Star, "الأكثر مشاهدة", () => Shell(1)),
                Item(Fa.Info, "عن التطبيق", () => Shell(2)),
                Item(Fa.User, "حسابي", () => Shell(3)),
                Divider(),
                Item(Fa.Globe, "فتح الموقع", OpenSiteAsync),
                Item(Fa.PlusCircle, "إضافة قائمة من الموقع", OpenDashboardAsync),
                Item(Fa.Refresh, "تحديث القوائم", () => Shell(0)),
                Item(Fa.SignOut, "تسجيل الخروج", LogoutAsync),
                new Label
                {
                    Text = "YRP · 1.12",
                    TextColor = Color.FromArgb("#D9F0E3"),
                    FontSize = 12,
                    HorizontalOptions = LayoutOptions.Center,
                    Margin = new Thickness(0, 20, 0, 0)
                }
            }
        };

        Content = new ScrollView { Content = _body };
    }

    public async Task AnimateInAsync()
    {
        _body.Opacity = 1;
        _body.TranslationX = 0;
        var children = _body.Children.OfType<VisualElement>().ToArray();
        foreach (var child in children)
        {
            child.CancelAnimations();
            child.Opacity = 0;
            child.TranslationX = 24;
        }

        var tasks = new List<Task>();
        foreach (var child in children)
        {
            tasks.Add(Task.WhenAll(
                child.FadeToAsync(1, 200, Easing.SinOut),
                child.TranslateToAsync(0, 0, 220, Easing.SinOut)));
            await Task.Delay(28);
        }
        await Task.WhenAll(tasks);
    }

    private static View Divider() => new BoxView
    {
        HeightRequest = 1,
        BackgroundColor = Color.FromArgb("#66FFFFFF"),
        Margin = new Thickness(24, 8)
    };

    private static View Item(string glyph, string text, Action action)
    {
        var grid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitionCollection
            {
                new ColumnDefinition(36),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(18)
            },
            Padding = new Thickness(14, 12),
            ColumnSpacing = 10
        };
        grid.Children.Add(new Label
        {
            Text = glyph,
            FontFamily = Fa.Font,
            FontSize = 20,
            TextColor = Color.FromArgb(AppTheme.Ink),
            HorizontalTextAlignment = TextAlignment.Center,
            VerticalOptions = LayoutOptions.Center
        });
        var label = new Label
        {
            Text = text,
            FontFamily = "Tajawal",
            FontSize = 16,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb(AppTheme.Ink),
            HorizontalTextAlignment = TextAlignment.Start,
            VerticalOptions = LayoutOptions.Center
        };
        Grid.SetColumn(label, 1);
        grid.Children.Add(label);
        var chevron = new Label { Text = Fa.ChevronLeft, FontFamily = Fa.Font, TextColor = Color.FromArgb("#8FB09E"), FontSize = 13, VerticalOptions = LayoutOptions.Center };
        Grid.SetColumn(chevron, 2);
        grid.Children.Add(chevron);

        var card = new Border
        {
            Margin = new Thickness(12, 4),
            Stroke = Color.FromArgb(AppTheme.CardStroke),
            StrokeThickness = 2,
            BackgroundColor = Colors.White,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(14) },
            Content = grid
        };

        card.GestureRecognizers.Add(new TapGestureRecognizer
        {
            Command = new Command(async () =>
            {
                await UiMotion.PressAsync(card);
                action();
            })
        });
        return card;
    }

    private static void Shell(int index) => MainShellPage.Current?.SwitchTab(index);

    private async void OpenSiteAsync()
    {
        var account = AppStorage.Load();
        try
        {
            await Launcher.OpenAsync(new Uri(ApiService.RootUrl(account.Site)));
        }
        catch (Exception ex)
        {
            await Alert.ErrorAsync("تعذّر الفتح", ex.Message);
        }
    }

    private async void OpenDashboardAsync()
    {
        var account = AppStorage.Load();
        try
        {
            var session = await new ApiService().WebsiteSessionAsync(account.Site, account.Mac, account.Key);
            if (string.IsNullOrWhiteSpace(session.Token))
            {
                await Alert.ErrorAsync("تعذّر الفتح", "لم يتم الحصول على جلسة الموقع.");
                return;
            }
            await Launcher.OpenAsync(new Uri(ApiService.DashboardUrl(account.Site, account.Mac, account.Key, session.Token)));
        }
        catch (Exception ex)
        {
            await Alert.ErrorAsync("تعذّر الفتح", ex.Message);
        }
    }

    private async void LogoutAsync()
    {
        var confirm = await Alert.ConfirmAsync("تسجيل الخروج", "هل تريد مسح بيانات هذا الهاتف؟", "نعم، اخرج", "إلغاء", AlertKind.Warning);
        if (!confirm) return;
        AppStorage.Clear();
        var cache = new CacheService();
        await Task.Run(cache.Clear);
        MainShellPage.Current?.CloseMenu();
        App.Show(new PairingPage());
    }
}
