#if ANDROID
using Android.Content.PM;
using Android.Views;
using AndroidX.Core.View;
#endif
using Microsoft.Maui.ApplicationModel;

namespace YrPlayerProMobile.Services;

/// <summary>
/// وضع المشاهدة: يقلب الشاشة بالعرض ويخفي أشرطة النظام (ملء الشاشة)، ثم يعيد كل شيء عند الخروج.
/// باقي التطبيق مقفل على الوضع الرأسي (انظر MainActivity).
/// </summary>
public static class ScreenService
{
    public static void EnterWatchMode()
    {
#if ANDROID
        try
        {
            var activity = Platform.CurrentActivity;
            var window = activity?.Window;
            if (activity is null || window is null) return;

            activity.RequestedOrientation = ScreenOrientation.SensorLandscape;

            if (OperatingSystem.IsAndroidVersionAtLeast(28))
            {
                var attrs = window.Attributes;
                if (attrs is not null)
                {
                    attrs.LayoutInDisplayCutoutMode = LayoutInDisplayCutoutMode.ShortEdges;
                    window.Attributes = attrs;
                }
            }

            var controller = WindowCompat.GetInsetsController(window, window.DecorView);
            if (controller is not null)
            {
                controller.SystemBarsBehavior = WindowInsetsControllerCompat.BehaviorShowTransientBarsBySwipe;
                controller.Hide(WindowInsetsCompat.Type.SystemBars());
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("[YRP] EnterWatchMode: " + ex.Message);
        }
#endif
    }

    public static void ExitWatchMode()
    {
#if ANDROID
        try
        {
            var activity = Platform.CurrentActivity;
            var window = activity?.Window;
            if (activity is null || window is null) return;

            var controller = WindowCompat.GetInsetsController(window, window.DecorView);
            controller?.Show(WindowInsetsCompat.Type.SystemBars());

            if (OperatingSystem.IsAndroidVersionAtLeast(28))
            {
                var attrs = window.Attributes;
                if (attrs is not null)
                {
                    attrs.LayoutInDisplayCutoutMode = LayoutInDisplayCutoutMode.Default;
                    window.Attributes = attrs;
                }
            }

            activity.RequestedOrientation = ScreenOrientation.Portrait;
        }
        catch (Exception ex)
        {
            Console.WriteLine("[YRP] ExitWatchMode: " + ex.Message);
        }
#endif
    }
}
