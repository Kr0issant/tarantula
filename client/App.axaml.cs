using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Platform;
using client.Services;
using client.ViewModels;
using client.Views;

namespace client;

public partial class App : Application
{
    private TrayIcon? _trayIcon;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var settingsService = new SettingsService();
            var signalRService = new SignalRService();
            var fileTransferService = new FileTransferService();
            var toastService = new ToastService();
            var platformService = new DesktopPlatformService();

            var mainVm = new MainWindowViewModel(
                settingsService,
                signalRService,
                fileTransferService,
                toastService,
                platformService);

            var mainWindow = new MainWindow
            {
                DataContext = mainVm
            };

            desktop.MainWindow = mainWindow;
            desktop.ShutdownRequested += (_, _) =>
            {
                _trayIcon?.Dispose();
                _ = Task.Run(async () =>
                {
                    try { await signalRService.DisposeAsync(); } catch { }
                });
            };
            SetupTrayIcon(desktop, mainWindow, mainVm);
        }

        base.OnFrameworkInitializationCompleted();
    }

    private void SetupTrayIcon(
        IClassicDesktopStyleApplicationLifetime desktop,
        MainWindow mainWindow,
        MainWindowViewModel mainVm)
    {
        var showItem = new NativeMenuItem("Open Tarantula");
        showItem.Click += (_, _) => ShowMainWindow(mainWindow);

        var connectItem = new NativeMenuItem("Connect / Disconnect");
        connectItem.Click += (_, _) => _ = mainVm.ConnectOrDisconnectAsync();

        var quitItem = new NativeMenuItem("Quit");
        quitItem.Click += (_, _) =>
        {
            mainWindow.ForceClose();
            _trayIcon?.Dispose();
            desktop.Shutdown();
        };

        var menu = new NativeMenu();
        menu.Add(showItem);
        menu.Add(connectItem);
        menu.Add(new NativeMenuItemSeparator());
        menu.Add(quitItem);

        using var iconStream = AssetLoader.Open(new Uri("avares://tarantula/Assets/tarantula.png"));

        _trayIcon = new TrayIcon
        {
            ToolTipText = "Tarantula",
            Icon = new WindowIcon(iconStream),
            Menu = menu,
            IsVisible = true
        };
        _trayIcon.Clicked += (_, _) => ShowMainWindow(mainWindow);

        TrayIcon.SetIcons(this, [_trayIcon]);
    }

    private static void ShowMainWindow(MainWindow window)
    {
        window.Show();
        if (window.WindowState == WindowState.Minimized)
        {
            window.WindowState = WindowState.Normal;
        }
        window.Activate();
    }
}
