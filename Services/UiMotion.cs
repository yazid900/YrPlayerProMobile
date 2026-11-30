using Microsoft.Maui.Controls.Shapes;

namespace YrPlayerProMobile.Services;

/// <summary>حركات خفيفة موحّدة لكل الشاشات: دخول، ضغط ثلاثي الأبعاد، ورسائل نجاح.</summary>
public static class UiMotion
{
    private static readonly BindableProperty PressAttachedProperty =
        BindableProperty.CreateAttached("PressAttached", typeof(bool), typeof(UiMotion), false);

    /// <summary>دخول سلس من اليمين لليسار مع تلاشٍ خفيف، مناسب لاتجاه RTL.</summary>
    public static async Task RevealAsync(ContentPage page)
    {
        if (page.Content is not View content) return;
        content.CancelAnimations();
        content.Opacity = 0.92;
        content.TranslationX = 26;
        await Task.WhenAll(
            content.FadeToAsync(1, 170, Easing.SinOut),
            content.TranslateToAsync(0, 0, 190, Easing.SinOut));
    }

    /// <summary>يربط لمسة ثلاثية الأبعاد بكل الأزرار والكروت داخل الشجرة.</summary>
    public static void AttachPressTree(VisualElement root)
    {
        if (root is Button button)
        {
            if (button.Opacity > 0.05) AttachPress(button);
            return;
        }

        if (root is Border border && border.Opacity > 0.05) AttachPress(border);

        foreach (var child in ChildViews(root))
            AttachPressTree(child);

        if (root is ContentView view && view.Content is VisualElement inner)
            AttachPressTree(inner);
    }

    private static IEnumerable<VisualElement> ChildViews(Element element)
    {
        var property = element.GetType().GetProperty("Children",
            System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.Public |
            System.Reflection.BindingFlags.NonPublic);
        if (property is null || !property.CanRead) yield break;
        if (property.GetValue(element) is not System.Collections.IEnumerable list) yield break;
        foreach (var item in list)
            if (item is VisualElement view) yield return view;
    }

    private static void AttachPress(View view)
    {
        if ((bool)view.GetValue(PressAttachedProperty)) return;
        view.SetValue(PressAttachedProperty, true);
        view.GestureRecognizers.Add(new TapGestureRecognizer
        {
            Command = new Command(() => FireAndForget(PressAsync(view)))
        });
    }

    /// <summary>ضغطة صغيرة تعطي إحساس عمق بدون إزعاج.</summary>
    public static async Task PressAsync(VisualElement view)
    {
        view.CancelAnimations();
        var rotation = view.Rotation;
        await Task.WhenAll(
            view.ScaleToAsync(0.975, 70, Easing.SinIn),
            view.RotateToAsync(rotation - 0.8, 70, Easing.SinIn));
        await Task.WhenAll(
            view.ScaleToAsync(1, 130, Easing.SpringOut),
            view.RotateToAsync(rotation, 130, Easing.SpringOut));
    }

    public static async Task PulseAsync(VisualElement view, double scale = 1.035)
    {
        view.CancelAnimations();
        await view.ScaleToAsync(scale, 110, Easing.SinOut);
        await view.ScaleToAsync(1, 150, Easing.SinOut);
    }

    /// <summary>إشعار قصير (Toast) أعلى الصفحة لتأكيد النسخ أو أي إجراء سريع، لا يحجب اللمس.</summary>
    public static async Task FlashAsync(ContentPage page, string message, bool success = true)
    {
        var overlay = BuildToast(message, success);
        AddOverlay(page, overlay);
        overlay.TranslationY = -14;
        await Task.WhenAll(overlay.FadeToAsync(1, 160, Easing.SinOut), overlay.TranslateToAsync(0, 0, 200, Easing.SinOut));
        await Task.Delay(1100);
        await overlay.FadeToAsync(0, 180, Easing.SinIn);
        RemoveOverlay(page, overlay);
    }

    /// <summary>نافذة نجاح بأسلوب SweetAlert تُغلق تلقائياً.</summary>
    public static Task ShowSuccessAsync(ContentPage page, string message)
        => Alert.SuccessAsync(message);

    private static View BuildToast(string message, bool success)
    {
        var tone = Color.FromArgb(success ? AppTheme.Success : AppTheme.Danger);
        var icon = new Label
        {
            Text = success ? Fa.Check : Fa.Exclamation,
            FontFamily = Fa.Font,
            FontSize = 16,
            TextColor = Colors.White,
            BackgroundColor = tone,
            WidthRequest = 28,
            HeightRequest = 28,
            HorizontalTextAlignment = TextAlignment.Center,
            VerticalTextAlignment = TextAlignment.Center
        };
        var iconHost = new Border
        {
            Padding = 0,
            Stroke = Colors.Transparent,
            BackgroundColor = tone,
            WidthRequest = 28,
            HeightRequest = 28,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(14) },
            Content = icon
        };
        var text = new Label
        {
            Text = message,
            FontFamily = "Tajawal",
            FontSize = 14,
            TextColor = Color.FromArgb(AppTheme.Ink),
            VerticalTextAlignment = TextAlignment.Center
        };
        var card = new Border
        {
            BackgroundColor = Colors.White,
            Stroke = Color.FromArgb(AppTheme.CardStroke),
            StrokeThickness = 2,
            Padding = new Thickness(14, 10),
            Margin = new Thickness(24, 16, 24, 0),
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Start,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(16) },
            Shadow = new Shadow { Brush = Colors.Black, Offset = new Point(0, 4), Radius = 10, Opacity = 0.25f },
            Content = new HorizontalStackLayout { Spacing = 10, Children = { iconHost, text } }
        };
        return new Grid { InputTransparent = true, CascadeInputTransparent = true, Opacity = 0, Children = { card } };
    }

    private static void AddOverlay(ContentPage page, View overlay)
    {
        if (page.Content is Grid grid)
        {
            Grid.SetRow(overlay, 0);
            Grid.SetRowSpan(overlay, Math.Max(1, grid.RowDefinitions.Count));
            Grid.SetColumn(overlay, 0);
            Grid.SetColumnSpan(overlay, Math.Max(1, grid.ColumnDefinitions.Count));
            grid.Children.Add(overlay);
            return;
        }

        var host = new Grid { Children = { overlay } };
        if (page.Content is not null) host.Children.Insert(0, page.Content);
        page.Content = host;
    }

    private static void RemoveOverlay(ContentPage page, View overlay)
    {
        if (overlay.Parent is Grid grid) grid.Children.Remove(overlay);
    }

    /// <summary>وميض ناعم لهيكل التحميل الظاهر داخل الشاشة.</summary>
    public static async Task ShimmerAsync(VisualElement view, CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            await view.FadeToAsync(1, 520, Easing.SinInOut);
            if (token.IsCancellationRequested) return;
            await view.FadeToAsync(0.45, 520, Easing.SinInOut);
        }
    }

    private static void FireAndForget(Task task)
        => _ = task.ContinueWith(t => _ = t.Exception, TaskContinuationOptions.OnlyOnFaulted);
}
