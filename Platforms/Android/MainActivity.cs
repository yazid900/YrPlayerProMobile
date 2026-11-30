using Android.App;
using Android.Content.PM;
using Android.OS;

namespace YrPlayerProMobile;

[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ScreenOrientation = ScreenOrientation.Portrait, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        try
        {
#pragma warning disable CA1422
            Window?.SetStatusBarColor(Android.Graphics.Color.ParseColor("#004D28"));
#pragma warning restore CA1422
        }
        catch
        {
            // لون شريط الحالة تحسين شكلي فقط.
        }
    }
}
