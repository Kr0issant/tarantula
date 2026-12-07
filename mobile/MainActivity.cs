using Android.App;
using Android.Content.PM;
using Avalonia.Android;

namespace mobile;

[Activity(
    Label = "Tarantula",
    Theme = "@style/MyTheme.NoActionBar",
    MainLauncher = true,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode)]
public class MainActivity : AvaloniaMainActivity
{
}
