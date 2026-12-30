using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Platform.Storage;
using client.ViewModels;
using mobile.Services;

namespace mobile.Views;

public partial class MainView : UserControl
{
    private string? _lastSeenClipboardText;
    private bool _eventsWired;

    public MainView()
    {
        InitializeComponent();
        AttachedToVisualTree += OnAttached;
    }

    private void OnAttached(object? sender, Avalonia.VisualTreeAttachmentEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm)
            return;

        if (vm.Settings.KeepConnectedInBackground)
        {
            TarantulaForegroundService.SyncState(
                Android.App.Application.Context,
                keepConnected: true,
                vm.Settings.ShowBackgroundNotification);
        }

        if (_eventsWired)
            return;

        _eventsWired = true;

        vm.Feed.LocalTextCopied += text =>
        {
            _lastSeenClipboardText = text;
        };

        vm.RemoteTextForClipboard += async text =>
        {
            try
            {
                _lastSeenClipboardText = text;
                var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
                if (clipboard is not null)
                {
                    await clipboard.SetTextAsync(text);
                }
            }
            catch
            {
                // Ignore transient clipboard write failures.
            }
        };

        vm.Feed.RemoteFileForClipboard += async localPath =>
        {
            try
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
            }
            catch
            {
                // Ignore transient clipboard write failures.
            }
        };
    }

    public async Task SyncClipboardOnFocusAsync()
    {
        if (DataContext is not MainWindowViewModel vm)
            return;

        if (!vm.Settings.AutoSyncLocalClipboard || vm.ConnectionStatusText != "Connected")
            return;

        var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
        if (clipboard is null)
            return;

        try
        {
            var text = await clipboard.TryGetTextAsync();
            if (!string.IsNullOrWhiteSpace(text) && text != _lastSeenClipboardText)
            {
                _lastSeenClipboardText = text;
                await vm.Feed.SyncFromClipboardAsync(text);
            }
        }
        catch
        {
            // Ignore transient clipboard access failures.
        }
    }
}
