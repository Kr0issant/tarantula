using Android.App;
using Android.Content.PM;
using Avalonia.Android;
using Avalonia.Controls.ApplicationLifetimes;
using mobile.Views;

namespace mobile;

[Activity(
    Label = "Tarantula",
    Theme = "@style/MyTheme.NoActionBar",
    MainLauncher = true,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode)]
public class MainActivity : AvaloniaMainActivity
{
    protected override void OnResume()
    {
        base.OnResume();

        if (Avalonia.Application.Current is App { MainVm: { } vm })
        {
            if (!vm.Settings.KeepConnectedInBackground &&
                vm.Settings.AutoConnectOnStartup &&
                vm.ConnectionStatusText == "Disconnected")
            {
                _ = vm.ConnectOrDisconnectAsync();
            }
        }
    }

    public override void OnWindowFocusChanged(bool hasFocus)
    {
        base.OnWindowFocusChanged(hasFocus);

        if (hasFocus &&
            Avalonia.Application.Current?.ApplicationLifetime is ISingleViewApplicationLifetime { MainView: MainView mainView })
        {
            _ = mainView.SyncClipboardOnFocusAsync();
        }
    }
}
