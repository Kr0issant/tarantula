using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using client.ViewModels;

namespace client.Views;

public partial class MainWindow : Window
{
    private readonly DispatcherTimer _clipboardTimer;
    private string? _lastSeenClipboardText;
    private bool _forceClose;
    private bool _eventsWired;
    private bool _isPollingClipboard;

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
        AddHandler(KeyDownEvent, OnWindowKeyDown, RoutingStrategies.Tunnel);
    }

    public void ForceClose()
    {
        _forceClose = true;
        Close();
    }

    private void OnWindowKeyDown(object? sender, KeyEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm)
            return;

        if (e.KeyModifiers.HasFlag(KeyModifiers.Control))
        {
            var tab = e.Key switch
            {
                Key.D1 or Key.NumPad1 => 0,
                Key.D2 or Key.NumPad2 => 1,
                Key.D3 or Key.NumPad3 => 2,
                Key.D4 or Key.NumPad4 => 3,
                Key.D5 or Key.NumPad5 => 4,
                _ => -1
            };

            if (tab >= 0)
            {
                vm.SelectedTabIndex = tab;
                e.Handled = true;
                return;
            }
        }

        if (e.Key == Key.Escape)
        {
            if (vm.IsFilesActive && !string.IsNullOrEmpty(vm.Files.SearchQuery))
            {
                vm.Files.SearchQuery = string.Empty;
                e.Handled = true;
            }
            else if (vm.IsFeedActive && vm.Feed.HasStagedFiles)
            {
                vm.Feed.StagedFiles.Clear();
                e.Handled = true;
            }
        }
    }

    private void OnWindowOpened(object? sender, EventArgs e)
    {
        if (DataContext is MainWindowViewModel vm)
        {
            Width = vm.Settings.WindowWidth;
            Height = vm.Settings.WindowHeight;

            if (!_eventsWired)
            {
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
        }

        _clipboardTimer.Start();
    }

    private void OnWindowClosing(object? sender, WindowClosingEventArgs e)
    {
        if (DataContext is MainWindowViewModel vm)
        {
            vm.SaveWindowSize(Width, Height);

            if (!_forceClose && vm.Settings.MinimizeToTray)
            {
                e.Cancel = true;
                Hide();
                return;
            }
        }

        _clipboardTimer.Stop();
    }

    private async void OnClipboardTick(object? sender, EventArgs e)
    {
        if (_isPollingClipboard || DataContext is not MainWindowViewModel vm)
            return;

        if (!vm.Settings.AutoSyncLocalClipboard || vm.ConnectionStatusText != "Connected")
            return;

        var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
        if (clipboard is null)
            return;

        _isPollingClipboard = true;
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
        finally
        {
            _isPollingClipboard = false;
        }
    }
}
