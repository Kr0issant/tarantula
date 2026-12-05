using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using client.Services;
using client.ViewModels;
using client.Views;

namespace client;

public partial class App : Application
{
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
            var hotkeyService = new HotkeyService();

            var mainVm = new MainWindowViewModel(
                settingsService,
                signalRService,
                fileTransferService,
                hotkeyService);

            desktop.MainWindow = new MainWindow
            {
                DataContext = mainVm
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}
