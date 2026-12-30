using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Android.Provider;
using Avalonia.Android;
using Avalonia.Controls.ApplicationLifetimes;
using mobile.Views;

namespace mobile;

[Activity(
    Label = "Tarantula",
    Theme = "@style/MyTheme.NoActionBar",
    Icon = "@mipmap/ic_launcher",
    MainLauncher = true,
    LaunchMode = LaunchMode.SingleTask,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode)]
[IntentFilter(
    [Intent.ActionSend],
    Categories = [Intent.CategoryDefault],
    DataMimeType = "text/plain")]
[IntentFilter(
    [Intent.ActionSend],
    Categories = [Intent.CategoryDefault],
    DataMimeType = "*/*")]
[IntentFilter(
    [Intent.ActionSendMultiple],
    Categories = [Intent.CategoryDefault],
    DataMimeType = "*/*")]
public class MainActivity : AvaloniaMainActivity
{
    private Intent? _pendingShareIntent;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        if (IsShareIntent(Intent))
        {
            _pendingShareIntent = Intent;
        }
    }

    protected override void OnNewIntent(Intent? intent)
    {
        base.OnNewIntent(intent);
        if (IsShareIntent(intent))
        {
            _pendingShareIntent = intent;
            TryProcessPendingShare();
        }
    }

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

        TryProcessPendingShare();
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

    private static bool IsShareIntent(Intent? intent) =>
        intent?.Action is Intent.ActionSend or Intent.ActionSendMultiple;

    private void TryProcessPendingShare()
    {
        if (_pendingShareIntent is null || Avalonia.Application.Current is not App { MainVm: { } vm })
            return;

        var intent = _pendingShareIntent;
        _pendingShareIntent = null;

        if (intent.Action == Intent.ActionSend)
        {
            var sharedText = intent.GetStringExtra(Intent.ExtraText);
            if (!string.IsNullOrWhiteSpace(sharedText))
            {
                vm.Feed.TextInput = sharedText;
                vm.SelectedTabIndex = 0;
                return;
            }

            var uri = GetParcelableUri(intent, Intent.ExtraStream);
            if (uri is not null)
            {
                _ = StageSharedUrisAsync(vm, [uri]);
            }
        }
        else if (intent.Action == Intent.ActionSendMultiple)
        {
            var uris = GetParcelableUriList(intent, Intent.ExtraStream);
            if (uris.Count > 0)
            {
                _ = StageSharedUrisAsync(vm, uris);
            }
        }
    }

    private async Task StageSharedUrisAsync(client.ViewModels.MainWindowViewModel vm, List<Android.Net.Uri> uris)
    {
        var paths = await Task.Run(() =>
        {
            var result = new List<string>();
            foreach (var uri in uris)
            {
                var path = CopyContentUriToCache(uri);
                if (!string.IsNullOrEmpty(path))
                {
                    result.Add(path);
                }
            }
            return result;
        });

        if (paths.Count == 0)
            return;

        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            foreach (var path in paths)
            {
                vm.Feed.AddStagedFile(path);
            }
            vm.SelectedTabIndex = 0;
        });
    }

    private static Android.Net.Uri? GetParcelableUri(Intent intent, string key)
    {
        if (OperatingSystem.IsAndroidVersionAtLeast(33))
        {
            return intent.GetParcelableExtra(key, Java.Lang.Class.FromType(typeof(Android.Net.Uri))) as Android.Net.Uri;
        }
#pragma warning disable CA1422
        return intent.GetParcelableExtra(key) as Android.Net.Uri;
#pragma warning restore CA1422
    }

    private static List<Android.Net.Uri> GetParcelableUriList(Intent intent, string key)
    {
        var result = new List<Android.Net.Uri>();
        System.Collections.IList? list;

        if (OperatingSystem.IsAndroidVersionAtLeast(33))
        {
            list = intent.GetParcelableArrayListExtra(key, Java.Lang.Class.FromType(typeof(Android.Net.Uri)));
        }
        else
        {
#pragma warning disable CA1422
            list = intent.GetParcelableArrayListExtra(key);
#pragma warning restore CA1422
        }

        if (list is not null)
        {
            foreach (var item in list)
            {
                if (item is Android.Net.Uri u)
                    result.Add(u);
            }
        }

        return result;
    }

    private string? CopyContentUriToCache(Android.Net.Uri uri)
    {
        try
        {
            var rawName = ResolveDisplayName(uri) ?? $"shared_{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}";
            var fileName = client.Services.FileTransferService.SanitizeFileName(rawName);
            var cacheDir = Path.Combine(Path.GetTempPath(), "tarantula_shared");
            Directory.CreateDirectory(cacheDir);
            var destPath = Path.Combine(cacheDir, fileName);

            using var src = ContentResolver?.OpenInputStream(uri);
            if (src is null)
                return null;

            using var dst = File.Create(destPath);
            src.CopyTo(dst);
            return destPath;
        }
        catch
        {
            return null;
        }
    }

    private string? ResolveDisplayName(Android.Net.Uri uri)
    {
        try
        {
            using var cursor = ContentResolver?.Query(uri, [IOpenableColumns.DisplayName], null, null, null);
            if (cursor is not null && cursor.MoveToFirst())
            {
                var idx = cursor.GetColumnIndex(IOpenableColumns.DisplayName);
                if (idx >= 0)
                    return cursor.GetString(idx);
            }
        }
        catch
        {
            // Fall back to generated name.
        }

        return null;
    }
}
