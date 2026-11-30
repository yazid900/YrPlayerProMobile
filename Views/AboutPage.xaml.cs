using YrPlayerProMobile.Services;

namespace YrPlayerProMobile.Views;

public partial class AboutPage : ContentPage
{
    public AboutPage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        UiMotion.AttachPressTree(this);
        MiniPlayerBar.Refresh(this);
        await UiMotion.RevealAsync(this);
    }
}
