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
            var path = folders[0].TryGetLocalPath();
            if (!string.IsNullOrEmpty(path))
            {
                vm.LocalPermanentFolder = path;
            }
        }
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
