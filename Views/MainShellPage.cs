using YrPlayerProMobile.Models;

namespace YrPlayerProMobile.Views;

/// <summary>غلاف التطبيق: قائمة جانبية وتبويبات سفلية تعمل بقياسات الهاتف.</summary>
public sealed partial class MainShellPage : FlyoutPage
{
    public static MainShellPage? Current { get; private set; }

    private readonly MainTabsPage _tabs;

    public MainShellPage(DeviceSummary summary)
    {
        Current = this;
        FlowDirection = FlowDirection.RightToLeft;
        _tabs = new MainTabsPage(summary);
        Flyout = new SideMenuPage(summary);
        Detail = _tabs.CurrentPage;
        FlyoutLayoutBehavior = FlyoutLayoutBehavior.Popover;
        IsPresentedChanged += (_, _) =>
        {
            if (IsPresented) CloseMenuAnimation();
        };
    }

    public void OpenMenu() => IsPresented = true;

    public void CloseMenu() => IsPresented = false;

    public void SwitchTab(int index)
    {
        if (index >= 0 && index < _tabs.Count)
        {
            _tabs.SwitchTab(index);
            Detail = _tabs.CurrentPage;
        }
        CloseMenu();
    }

    private async void CloseMenuAnimation()
    {
        if (Flyout is not SideMenuPage menu) return;
        await menu.AnimateInAsync();
    }
}
