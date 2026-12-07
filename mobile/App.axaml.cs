using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using client.Services;
using client.ViewModels;
using mobile.Services;
using mobile.Views;

namespace mobile;

public partial class App : Avalonia.Application
{
    public MainWindowViewModel? MainVm { get; private set; }

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is ISingleViewApplicationLifetime singleViewPlatform)
        {
            var settingsService = new SettingsService();
            var signalRService = new SignalRService();
            var fileTransferService = new FileTransferService();
            var toastService = new ToastService();
            var platformService = new AndroidPlatformService();

            MainVm = new MainWindowViewModel(
                settingsService,
                signalRService,
                fileTransferService,
                toastService,
                platformService);

            singleViewPlatform.MainView = new MainView
            {
                DataContext = MainVm
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}
