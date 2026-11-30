using Microsoft.Maui.Controls.Shapes;
using YrPlayerProMobile.Models;
using YrPlayerProMobile.Services;
using AppTheme = YrPlayerProMobile.Services.AppTheme;

namespace YrPlayerProMobile.Views;

/// <summary>شريط مصغّر يظهر بعد الرجوع من المشغّل، والضغط عليه يعيد فتح القناة.</summary>
public sealed class MiniPlayerBar : ContentView
{
    private const string Tag = "yrp_mini_player";

    public sealed record State(RemotePlaylist Playlist, List<Channel> Channels, Channel Current);

    public static State? Current { get; private set; }

    private readonly ContentPage _page;
    private readonly State _state;

    public static void SetCurrent(RemotePlaylist playlist, List<Channel> channels, Channel current)
        => Current = new State(playlist, channels, current);

    public static void Clear() => Current = null;

    public static void Refresh(ContentPage page)
    {
        Remove(page);
        if (Current is null || page.Navigation is null) return;

        var bar = new MiniPlayerBar(page, Current);
        if (page.Content is not Grid grid)
        {
            grid = new Grid();
            if (page.Content is not null) grid.Children.Add(page.Content);
            page.Content = grid;
        }

        bar.AutomationId = Tag;
        grid.Children.Add(bar);
        _ = bar.AnimateInAsync();
    }

    public static void Remove(ContentPage page)
    {
        if (page.Content is not Grid grid) return;
        var existing = grid.Children.FirstOrDefault(c => c.AutomationId == Tag);
        if (existing is not null) grid.Children.Remove(existing);
    }

    private MiniPlayerBar(ContentPage page, State state)
    {
        _page = page;
        _state = state;

        FlowDirection = FlowDirection.RightToLeft;
        VerticalOptions = LayoutOptions.End;
        HorizontalOptions = LayoutOptions.Fill;
        Margin = new Thickness(12, 0, 12, 76);

        var logoUrl = state.Current.LogoUrl;
        var hasLogo = Uri.TryCreate(logoUrl, UriKind.Absolute, out var logoUri) &&
                      (logoUri.Scheme == Uri.UriSchemeHttp || logoUri.Scheme == Uri.UriSchemeHttps);
        var logo = new Image
        {
            Source = hasLogo
                ? (ImageSource)new UriImageSource { Uri = logoUri!, CachingEnabled = true }
                : ImageSource.FromFile("yrp3d_logo.png"),
            WidthRequest = 38,
            HeightRequest = 38,
            Aspect = Aspect.AspectFill,
            InputTransparent = true
        };
        var play = new Label
        {
            Text = Fa.Play,
            FontFamily = Fa.Font,
            FontSize = 18,
            TextColor = Color.FromArgb(AppTheme.Ink),
            VerticalOptions = LayoutOptions.Center,
            InputTransparent = true
        };
        var name = new Label
        {
            Text = state.Current.Name,
            FontFamily = "Tajawal",
            FontSize = 15,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb(AppTheme.Ink),
            VerticalOptions = LayoutOptions.Center,
            LineBreakMode = LineBreakMode.TailTruncation,
            HorizontalTextAlignment = TextAlignment.Center,
            InputTransparent = true
        };
        var subtitle = new Label
        {
            Text = "اضغط للعودة إلى المشاهدة",
            FontFamily = "Tajawal",
            FontSize = 11,
            TextColor = Color.FromArgb(AppTheme.InkSoft),
            VerticalOptions = LayoutOptions.Center,
            InputTransparent = true
        };
        var text = new StackLayout
        {
            Spacing = 0,
            VerticalOptions = LayoutOptions.Center,
            Children = { name, subtitle }
        };
        var close = new Button
        {
            Text = Fa.Close,
            FontFamily = Fa.Font,
            FontSize = 16,
            TextColor = Color.FromArgb(AppTheme.InkSoft),
            BackgroundColor = Colors.Transparent,
            WidthRequest = 38,
            HeightRequest = 38,
            Padding = 0
        };
        close.Clicked += (_, _) =>
        {
            Current = null;
            Remove(_page);
        };

        var content = new Grid
        {
            ColumnDefinitions = new ColumnDefinitionCollection(
                new ColumnDefinition(38),
                new ColumnDefinition(22),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(38)),
            Padding = new Thickness(10, 6),
            ColumnSpacing = 6
        };
        content.Children.Add(logo);
        Grid.SetColumn(play, 1);
        content.Children.Add(play);
        Grid.SetColumn(text, 2);
        content.Children.Add(text);

        var hit = new Button
        {
            Text = " ",
            BackgroundColor = Colors.Transparent,
            TextColor = Colors.Transparent,
            Padding = 0,
            HorizontalOptions = LayoutOptions.Fill,
            VerticalOptions = LayoutOptions.Fill
        };
        Grid.SetColumnSpan(hit, 4);
        hit.Clicked += (_, _) => ReopenAsync().FireAndForgetLocal();
        content.Children.Add(hit);

        Grid.SetColumn(close, 3);
        content.Children.Add(close);

        var card = new Border
        {
            BackgroundColor = Colors.White,
            Stroke = Color.FromArgb(AppTheme.CardStroke),
            StrokeThickness = 2,
            Padding = 0,
            Shadow = new Shadow
            {
                Brush = Colors.Black,
                Offset = new Point(0, 4),
                Radius = 10,
                Opacity = 0.28f
            }
        };
        var contentTap = new TapGestureRecognizer();
        contentTap.Tapped += (_, _) => ReopenAsync().FireAndForgetLocal();
        content.GestureRecognizers.Add(contentTap);

        card.StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(22) };
        card.Content = content;

        Content = card;
    }

    private async Task AnimateInAsync()
    {
        Opacity = 0;
        Scale = 0.9;
        TranslationY = 16;
        await Task.WhenAll(
            this.FadeToAsync(1, 220, Easing.SinOut),
            this.ScaleToAsync(1, 260, Easing.SpringOut),
            this.TranslateToAsync(0, 0, 240, Easing.SinOut));
    }

    private async Task ReopenAsync()
    {
        var navigation = _page.Navigation;
        if (navigation is null) return;
        await navigation.PushAsync(new WatchPage(_state.Playlist, _state.Channels, _state.Current));
        Remove(_page);
    }
}

internal static class MiniPlayerTaskExtensions
{
    public static void FireAndForgetLocal(this Task task)
        => _ = task.ContinueWith(t => _ = t.Exception, TaskContinuationOptions.OnlyOnFaulted);
}
