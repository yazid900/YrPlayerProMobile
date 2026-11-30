using Microsoft.Maui.Controls.Shapes;
using YrPlayerProMobile.Services;
using AppTheme = YrPlayerProMobile.Services.AppTheme;

namespace YrPlayerProMobile.Views;

/// <summary>صفحة نافذة التنبيه (تُعرض كـ Modal بخلفية شفافة). لا تُنشأ مباشرة؛ استخدم Alert.</summary>
public sealed class AlertPage : ContentPage
{
    private readonly TaskCompletionSource<bool> _result = new();
    private readonly Border _card;
    private readonly Border _iconRing;
    private readonly bool _hasCancel;
    private readonly int _autoCloseMs;
    private bool _closing;

    public Task<bool> Result => _result.Task;

    public AlertPage(AlertKind kind, string title, string? message,
        string confirmText, string? cancelText, int autoCloseMs)
    {
        _hasCancel = !string.IsNullOrWhiteSpace(cancelText);
        _autoCloseMs = autoCloseMs;

        NavigationPage.SetHasNavigationBar(this, false);
        FlowDirection = FlowDirection.RightToLeft;
        Background = new SolidColorBrush(Color.FromArgb("#99000000"));

        var (glyph, tone) = kind switch
        {
            AlertKind.Success => (Fa.Check, AppTheme.Success),
            AlertKind.Error => (Fa.Close, AppTheme.Danger),
            AlertKind.Warning => (Fa.Exclamation, AppTheme.Warning),
            AlertKind.Info => (Fa.InfoI, AppTheme.Info),
            _ => (Fa.Question, "#6C7A89")
        };
        var toneColor = Color.FromArgb(tone);

        _iconRing = new Border
        {
            WidthRequest = 84,
            HeightRequest = 84,
            Padding = 0,
            Stroke = toneColor.WithAlpha(0.35f),
            StrokeThickness = 4,
            BackgroundColor = toneColor.WithAlpha(0.08f),
            HorizontalOptions = LayoutOptions.Center,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(42) },
            Content = new Label
            {
                Text = glyph,
                FontFamily = Fa.Font,
                FontSize = 38,
                TextColor = toneColor,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            }
        };

        var stack = new VerticalStackLayout { Spacing = 12 };
        stack.Children.Add(_iconRing);
        stack.Children.Add(new Label
        {
            Text = title,
            FontFamily = "Tajawal",
            FontSize = 21,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#12301F"),
            HorizontalTextAlignment = TextAlignment.Center,
            Margin = new Thickness(0, 6, 0, 0)
        });
        if (!string.IsNullOrWhiteSpace(message))
        {
            stack.Children.Add(new Label
            {
                Text = message,
                FontFamily = "Tajawal",
                FontSize = 15,
                LineHeight = 1.25,
                TextColor = Color.FromArgb(AppTheme.InkSoft),
                HorizontalTextAlignment = TextAlignment.Center
            });
        }

        if (autoCloseMs <= 0)
        {
            var buttons = new HorizontalStackLayout { Spacing = 10, HorizontalOptions = LayoutOptions.Center, Margin = new Thickness(0, 10, 0, 0) };
            var confirm = MakeButton(confirmText, AppTheme.Ink, "#FFFFFF");
            confirm.Clicked += async (_, _) => await CloseAsync(true);
            buttons.Children.Add(confirm);
            if (_hasCancel)
            {
                var cancel = MakeButton(cancelText!, "#E4EFE8", AppTheme.InkSoft);
                cancel.Clicked += async (_, _) => await CloseAsync(false);
                buttons.Children.Add(cancel);
            }
            stack.Children.Add(buttons);
        }

        _card = new Border
        {
            BackgroundColor = Colors.White,
            Stroke = Colors.Transparent,
            StrokeThickness = 0,
            Padding = new Thickness(22, 26, 22, 22),
            MaximumWidthRequest = 340,
            Margin = new Thickness(28, 0),
            HorizontalOptions = LayoutOptions.Fill,
            VerticalOptions = LayoutOptions.Center,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(22) },
            Shadow = new Shadow { Brush = Colors.Black, Offset = new Point(0, 8), Radius = 24, Opacity = 0.35f },
            Content = stack
        };

        Content = new Grid { Children = { _card } };
    }

    private static Button MakeButton(string text, string background, string foreground) => new()
    {
        Text = text,
        FontFamily = "Tajawal",
        FontSize = 16,
        FontAttributes = FontAttributes.Bold,
        BackgroundColor = Color.FromArgb(background),
        TextColor = Color.FromArgb(foreground),
        CornerRadius = 12,
        Padding = new Thickness(26, 10),
        MinimumWidthRequest = 96
    };

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        _card.Opacity = 0;
        _card.Scale = 0.7;
        _iconRing.Scale = 0.4;
        await Task.WhenAll(
            _card.FadeToAsync(1, 160, Easing.SinOut),
            _card.ScaleToAsync(1, 280, Easing.SpringOut));
        await _iconRing.ScaleToAsync(1, 320, Easing.SpringOut);

        if (_autoCloseMs > 0)
        {
            await Task.Delay(_autoCloseMs);
            await CloseAsync(true);
        }
    }

    private async Task CloseAsync(bool value)
    {
        if (_closing) return;
        _closing = true;
        await Task.WhenAll(
            _card.FadeToAsync(0, 120, Easing.SinIn),
            _card.ScaleToAsync(0.9, 120, Easing.SinIn));
        try { await Navigation.PopModalAsync(false); } catch { /* النافذة أُغلقت مسبقاً */ }
        _result.TrySetResult(value);
    }

    protected override bool OnBackButtonPressed()
    {
        _ = CloseAsync(!_hasCancel);
        return true;
    }
}
