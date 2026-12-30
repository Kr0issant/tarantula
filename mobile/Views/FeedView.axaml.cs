using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using client.ViewModels;

namespace mobile.Views;

public partial class FeedView : UserControl
{
    public FeedView()
    {
        InitializeComponent();
    }

    private async void OnPickFileClick(object? sender, RoutedEventArgs e)
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null || DataContext is not FeedViewModel vm)
            return;

        var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Select files to upload",
            AllowMultiple = true
        });

        foreach (var file in files)
        {
            var path = await CopyStorageFileToCacheAsync(file);
            if (!string.IsNullOrEmpty(path))
            {
                vm.AddStagedFile(path);
            }
        }
    }

    private static async Task<string?> CopyStorageFileToCacheAsync(IStorageFile file)
    {
        var localPath = file.TryGetLocalPath();
        if (!string.IsNullOrEmpty(localPath) && File.Exists(localPath))
            return localPath;

        var cacheDir = Path.Combine(Path.GetTempPath(), "tarantula_picked");
        Directory.CreateDirectory(cacheDir);
        var safeName = client.Services.FileTransferService.SanitizeFileName(file.Name);
        var destPath = Path.Combine(cacheDir, safeName);

        await using var src = await file.OpenReadAsync();
        await using var dst = File.Create(destPath);
        await src.CopyToAsync(dst);
        return destPath;
    }

    private async void OnPasteAndSendClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not FeedViewModel vm)
            return;

        var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
        if (clipboard is null)
            return;

        var text = await clipboard.TryGetTextAsync();
        if (!string.IsNullOrWhiteSpace(text))
        {
            await vm.SyncFromClipboardAsync(text);
        }
    }

    private async void OnCopyTextClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Avalonia.Controls.Button { Tag: string text })
        {
            var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
            if (clipboard is not null)
            {
                await clipboard.SetTextAsync(text);
                if (DataContext is FeedViewModel vm)
                {
                    vm.NotifyCopied("text", text);
                }
            }
        }
    }
}
