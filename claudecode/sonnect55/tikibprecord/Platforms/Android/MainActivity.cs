using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using tikibprecord.Platforms.Android;

namespace tikibprecord;

// 세로 고정 (Rules_tikibprecord.md §5-9)
[Activity(Theme = "@style/Maui.SplashTheme",
          MainLauncher = true,
          ScreenOrientation = ScreenOrientation.Portrait,
          ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    protected override void OnActivityResult(int requestCode, Result resultCode, Intent? data)
    {
        base.OnActivityResult(requestCode, resultCode, data);
        AndroidDocumentSaver.OnActivityResult(requestCode, resultCode, data);
    }
}
