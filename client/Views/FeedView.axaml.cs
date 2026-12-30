using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using client.ViewModels;

namespace client.Views;

public partial class FeedView : UserControl
{
    public FeedView()
    {
        InitializeComponent();
        AddHandler(DragDrop.DragOverEvent, OnDragOver);
        AddHandler(DragDrop.DragLeaveEvent, OnDragLeave);
        AddHandler(DragDrop.DropEvent, OnDrop);
        TextInputBox.AddHandler(KeyDownEvent, OnTextInputKeyDown, RoutingStrategies.Tunnel);
    }

    private void OnDragOver(object? sender, DragEventArgs e)
    {
        var hasFiles = e.DataTransfer.Contains(DataFormat.File);
        e.DragEffects = hasFiles ? DragDropEffects.Copy : DragDropEffects.None;
        DropOverlay.IsVisible = hasFiles;
        e.Handled = true;
    }

    private void OnDragLeave(object? sender, DragEventArgs e)
    {
        DropOverlay.IsVisible = false;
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
            var path = file.TryGetLocalPath();
            if (!string.IsNullOrEmpty(path))
            {
                vm.AddStagedFile(path);
            }
        }
    }

    private void OnDrop(object? sender, DragEventArgs e)
    {
        DropOverlay.IsVisible = false;

        if (DataContext is not FeedViewModel vm)
            return;

        var files = e.DataTransfer.TryGetFiles();
        if (files is null)
            return;

        foreach (var file in files)
        {
            var path = file.TryGetLocalPath();
            if (!string.IsNullOrEmpty(path))
            {
                vm.AddStagedFile(path);
            }
        }

        e.Handled = true;
    }

    private async void OnTextInputKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && !e.KeyModifiers.HasFlag(KeyModifiers.Shift))
        {
            if (DataContext is FeedViewModel vm)
            {
                e.Handled = true;
                await vm.SendTextCommand.ExecuteAsync(null);
            }
        }
    }

    private async void OnCopyTextClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string text })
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

    private async void OnCopyFileClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string localPath } && !string.IsNullOrEmpty(localPath))
        {
            var topLevel = TopLevel.GetTopLevel(this);
            if (topLevel?.Clipboard is null)
                return;

            var storageFile = await topLevel.StorageProvider.TryGetFileFromPathAsync(localPath);
            if (storageFile is null)
                return;

            var data = new DataTransfer();
            data.Add(DataTransferItem.CreateFile(storageFile));
            await topLevel.Clipboard.SetDataAsync(data);
            if (DataContext is FeedViewModel vm)
            {
                vm.NotifyCopied("file");
            }
        }
    }
}
