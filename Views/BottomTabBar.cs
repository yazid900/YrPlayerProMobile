using Microsoft.Maui.Controls.Shapes;
using YrPlayerProMobile.Services;
using AppTheme = YrPlayerProMobile.Services.AppTheme;

namespace YrPlayerProMobile.Views;

/// <summary>شريط تبويبات سفلي أبيض بحد أحمر (نمط Yacine) بأيقونات FontAwesome.</summary>
public sealed class BottomTabBar : ContentView
{
    public static readonly BindableProperty ActiveIndexProperty =
        BindableProperty.Create(nameof(ActiveIndex), typeof(int), typeof(BottomTabBar), 0,
            propertyChanged: (b, _, _) => ((BottomTabBar)b).Refresh());

    public event EventHandler<int>? TabTapped;

    private sealed class Cell
    {
        public Border Pill { get; init; } = new();
        public Label Icon { get; init; } = new();
        public Label Text { get; init; } = new();
    }

    private static readonly (string Glyph, string Title)[] Tabs =
    {
        (Fa.Tv, "القنوات"),
        (Fa.Star, "الأكثر مشاهدة"),
        (Fa.Info, "عن التطبيق"),
        (Fa.User, "حسابي")
    };

    private readonly List<Cell> _cells = new();

    public int ActiveIndex
    {
        get => (int)GetValue(ActiveIndexProperty);
        set => SetValue(ActiveIndexProperty, value);
    }

    public BottomTabBar(int activeIndex = 0)
    {
        FlowDirection = FlowDirection.RightToLeft;
        BackgroundColor = Colors.Transparent;
        Padding = new Thickness(10, 0, 10, 10);

        var grid = new Grid();
        for (var i = 0; i < Tabs.Length; i++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            AddCell(grid, i, Tabs[i].Glyph, Tabs[i].Title);
        }

        Content = new Border
        {
            Padding = new Thickness(4, 6),
            BackgroundColor = Colors.White,
            Stroke = Color.FromArgb(AppTheme.CardStroke),
            StrokeThickness = 2,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(22) },
            Shadow = new Shadow { Brush = Colors.Black, Offset = new Point(0, 4), Radius = 12, Opacity = 0.25f },
            Content = grid
        };
        ActiveIndex = activeIndex;
        Refresh();
    }

    private void AddCell(Grid grid, int index, string glyph, string title)
    {
        var icon = new Label
        {
            Text = glyph,
            FontFamily = Fa.Font,
            FontSize = 20,
            HorizontalTextAlignment = TextAlignment.Center,
            VerticalTextAlignment = TextAlignment.Center,
            InputTransparent = true
        };
        var label = new Label
        {
            Text = title,
            FontFamily = "Tajawal",
            FontSize = 10.5,
            HorizontalTextAlignment = TextAlignment.Center,
            InputTransparent = true
        };
        var stack = new VerticalStackLayout
        {
            Spacing = 2,
            Padding = new Thickness(2, 6),
            HorizontalOptions = LayoutOptions.Center,
            InputTransparent = true,
            Children = { icon, label }
        };
        var pill = new Border
        {
            Padding = 0,
            Stroke = Colors.Transparent,
            BackgroundColor = Colors.Transparent,
            Margin = new Thickness(3, 0),
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(16) },
            Content = stack
        };
        pill.GestureRecognizers.Add(new TapGestureRecognizer
        {
            Command = new Command(() =>
            {
                _ = AnimateTap(index);
                TabTapped?.Invoke(this, index);
            })
        });

        Grid.SetColumn(pill, index);
        grid.Children.Add(pill);
        _cells.Add(new Cell { Pill = pill, Icon = icon, Text = label });
    }

    private async Task AnimateTap(int index)
    {
        if (index < 0 || index >= _cells.Count) return;
        var icon = _cells[index].Icon;
        await icon.ScaleToAsync(1.2, 80, Easing.SinOut);
        await icon.ScaleToAsync(1.0, 160, Easing.SpringOut);
    }

    private void Refresh()
    {
        for (var i = 0; i < _cells.Count; i++)
        {
            var active = i == ActiveIndex;
            var cell = _cells[i];
            cell.Pill.BackgroundColor = active ? Color.FromArgb(AppTheme.Tint) : Colors.Transparent;
            var tone = Color.FromArgb(active ? AppTheme.Ink : AppTheme.Inactive);
            cell.Icon.TextColor = tone;
            cell.Text.TextColor = tone;
            cell.Text.FontAttributes = active ? FontAttributes.Bold : FontAttributes.None;
        }
    }

    /// <summary>يضيف الشريط إلى أسفل محتوى الصفحة دون تغيير منطق الصفحة أو التنقل فيها.</summary>
    public static BottomTabBar Attach(ContentPage page, int activeIndex, Action<int> onTab)
    {
        var content = page.Content;
        var host = new Grid
        {
            RowDefinitions = new RowDefinitionCollection(
                new RowDefinition(GridLength.Star), new RowDefinition(GridLength.Auto))
        };

        if (content is not null)
        {
            Grid.SetRow(content, 0);
            host.Children.Add(content);
        }

        var bar = new BottomTabBar(activeIndex);
        bar.TabTapped += (_, index) => onTab(index);
        Grid.SetRow(bar, 1);
        host.Children.Add(bar);
        page.Content = host;
        return bar;
    }
}
