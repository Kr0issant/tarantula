using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using client.ViewModels;
using mobile.Services;

namespace mobile.Views;

public partial class SettingsView : UserControl
{
    public SettingsView()
    {
        InitializeComponent();
    }

    private async void OnBrowsePermanentFolderClick(object? sender, RoutedEventArgs e)
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null || DataContext is not SettingsViewModel vm)
            return;

        var folders = await topLevel.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = "Select Downloads Folder",
            AllowMultiple = false
        });

        if (folders.Count > 0)
        {
            var folder = folders[0];
            var path = folder.TryGetLocalPath() ?? TryResolveAndroidTreePath(folder.Path);
            if (!string.IsNullOrEmpty(path))
            {
                vm.LocalPermanentFolder = path;
            }
        }
    }

    private static string? TryResolveAndroidTreePath(Uri? uri)
    {
        if (uri is null)
            return null;

        var decoded = Uri.UnescapeDataString(uri.ToString());
        foreach (var marker in new[] { "/document/primary:", "/tree/primary:" })
        {
            var idx = decoded.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
            if (idx >= 0)
            {
                var rel = decoded[(idx + marker.Length)..].TrimStart('/');
                var slashIdx = rel.IndexOf("/document/", StringComparison.OrdinalIgnoreCase);
                if (slashIdx >= 0)
                    rel = rel[..slashIdx];

                var root = Android.OS.Environment.ExternalStorageDirectory?.AbsolutePath ?? "/storage/emulated/0";
                return string.IsNullOrEmpty(rel) ? root : Path.Combine(root, rel);
            }
        }

        return null;
    }

    private void OnSaveClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is SettingsViewModel vm)
        {
            TarantulaForegroundService.SyncState(
                Android.App.Application.Context,
                vm.KeepConnectedInBackground,
                vm.ShowBackgroundNotification);
        }
    }
}
