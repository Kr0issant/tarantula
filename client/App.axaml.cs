using System.IO;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Media.Imaging;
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

            var mainVm = new MainWindowViewModel(
                settingsService,
                signalRService,
                fileTransferService,
                toastService);

            var mainWindow = new MainWindow
            {
                DataContext = mainVm
            };

            desktop.MainWindow = mainWindow;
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

        _trayIcon = new TrayIcon
        {
            ToolTipText = "Tarantula",
            Icon = CreateTealTrayIcon(),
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

    private static WindowIcon CreateTealTrayIcon()
    {
        const int size = 16;
        var bitmap = new WriteableBitmap(
            new PixelSize(size, size),
            new Vector(96, 96),
            PixelFormat.Bgra8888,
            AlphaFormat.Premul);

        using (var fb = bitmap.Lock())
        {
            unsafe
            {
                var ptr = (uint*)fb.Address;
                for (var y = 0; y < size; y++)
                {
                    for (var x = 0; x < size; x++)
                    {
                        var isBorder = x == 0 || y == 0 || x == size - 1 || y == size - 1;
                        // BGRA: #0F9D8A -> B=0x8A, G=0x9D, R=0x0F, A=0xFF
                        ptr[y * size + x] = isBorder ? 0xFF14B8A6u : 0xFF0F9D8Au;
                    }
                }
            }
        }

        using var ms = new MemoryStream();
        bitmap.Save(ms);
        ms.Position = 0;
        return new WindowIcon(ms);
    }
}
