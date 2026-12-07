using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using client.ViewModels;

namespace client.Views;

public partial class MainWindow : Window
{
    private readonly DispatcherTimer _clipboardTimer;
    private string? _lastSeenClipboardText;

    public MainWindow()
    {
        InitializeComponent();

        _clipboardTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(750)
        };
        _clipboardTimer.Tick += OnClipboardTick;
        Opened += OnWindowOpened;
        Closing += OnWindowClosing;
    }

    private void OnWindowOpened(object? sender, EventArgs e)
    {
        if (DataContext is MainWindowViewModel vm)
        {
            Width = vm.Settings.WindowWidth;
            Height = vm.Settings.WindowHeight;

            vm.RemoteTextForClipboard += async text =>
            {
                _lastSeenClipboardText = text;
                var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
                if (clipboard is not null)
                {
                    await clipboard.SetTextAsync(text);
                }
            };

            vm.Feed.RemoteFileForClipboard += async localPath =>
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
            };
        }

        _clipboardTimer.Start();
    }

    private void OnWindowClosing(object? sender, WindowClosingEventArgs e)
    {
        _clipboardTimer.Stop();
        if (DataContext is MainWindowViewModel vm)
        {
            vm.SaveWindowSize(Width, Height);
        }
    }

    private async void OnClipboardTick(object? sender, EventArgs e)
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
            // Ignore transient clipboard lock errors.
        }
    }
}
