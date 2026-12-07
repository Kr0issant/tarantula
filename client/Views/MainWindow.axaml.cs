using Avalonia.Controls;
using Avalonia.Input.Platform;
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
        Closed += (_, _) => _clipboardTimer.Stop();
    }

    private void OnWindowOpened(object? sender, EventArgs e)
    {
        if (DataContext is MainWindowViewModel vm)
        {
            vm.RemoteTextForClipboard += async text =>
            {
                _lastSeenClipboardText = text;
                var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
                if (clipboard is not null)
                {
                    await clipboard.SetTextAsync(text);
                }
            };
        }

        _clipboardTimer.Start();
    }

    private async void OnClipboardTick(object? sender, EventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm)
            return;

        if (!vm.Settings.IntegrateClipboard || vm.ConnectionStatusText != "Connected")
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
