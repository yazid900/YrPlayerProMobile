using YrPlayerProMobile.Services;

namespace YrPlayerProMobile.Views;

public partial class SplashPage : ContentPage
{
    private bool _navigated;

    public SplashPage()
    {
        InitializeComponent();
        NavigationPage.SetHasNavigationBar(this, false);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_navigated) return;

        IconCard.Opacity = 0;
        IconCard.Scale = 0.72;
        ShadowCard.Opacity = 0;
        ShadowCard.Scale = 0.72;
        Caption.Opacity = 0;
        Caption.TranslationY = 18;

        await Task.WhenAll(
            IconCard.FadeToAsync(1, 420, Easing.SinOut),
            IconCard.ScaleToAsync(1, 520, Easing.SinOut),
            ShadowCard.FadeToAsync(1, 420, Easing.SinOut),
            ShadowCard.ScaleToAsync(1, 520, Easing.SinOut));
        await Task.WhenAll(
            Caption.FadeToAsync(1, 320, Easing.SinOut),
            Caption.TranslateToAsync(0, 0, 320, Easing.SinOut));
        await UiMotion.PulseAsync(IconCard, 1.05);
        await IconImage.ScaleToAsync(1.04, 280, Easing.SinOut);
        await Task.Delay(420);

        _navigated = true;
        App.Show(new PairingPage());
    }
}
