using CommunityToolkit.Maui;
using Microsoft.Extensions.Logging;

namespace YrPlayerProMobile;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .UseMauiCommunityToolkitMediaElement(false)
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("Tajawal-Regular.ttf", "Tajawal");
                fonts.AddFont("Tajawal-Bold.ttf", "TajawalBold");
                fonts.AddFont("FontAwesome.ttf", "FA");
            });

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
