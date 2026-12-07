using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using client.Models;
using client.Services;

namespace client.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly SettingsService _settingsService;
    private readonly ToastService _toastService;
    private readonly IPlatformService _platformService;
    private readonly AppSettings _settings;
    private readonly MainWindowViewModel _mainVm;

    [ObservableProperty]
    private string _hubUrl;

    [ObservableProperty]
    private bool _autoConnectOnStartup;

    [ObservableProperty]
    private bool _minimizeToTray;

    [ObservableProperty]
    private bool _keepConnectedInBackground;

    [ObservableProperty]
    private bool _showBackgroundNotification;

    [ObservableProperty]
    private bool _autoSyncLocalClipboard;

    [ObservableProperty]
    private bool _autoSyncHubClipboard;

    [ObservableProperty]
    private string _localTempFolder;

    [ObservableProperty]
    private string _localPermanentFolder;

    [ObservableProperty]
    private int _maxZoneAFiles;

    public SettingsViewModel(
        SettingsService settingsService,
        ToastService toastService,
        IPlatformService platformService,
        AppSettings settings,
        MainWindowViewModel mainVm)
    {
        _settingsService = settingsService;
        _toastService = toastService;
        _platformService = platformService;
        _settings = settings;
        _mainVm = mainVm;

        _hubUrl = settings.HubUrl;
        _autoConnectOnStartup = settings.AutoConnectOnStartup;
        _minimizeToTray = settings.MinimizeToTray;
        _keepConnectedInBackground = settings.KeepConnectedInBackground;
        _showBackgroundNotification = settings.ShowBackgroundNotification;
        _autoSyncLocalClipboard = settings.AutoSyncLocalClipboard;
        _autoSyncHubClipboard = settings.AutoSyncHubClipboard;
        _localTempFolder = settings.LocalTempFolder;
        _localPermanentFolder = settings.LocalPermanentFolder;
        _maxZoneAFiles = settings.MaxZoneAFiles;
    }

    [RelayCommand]
    private void OpenTempFolder()
    {
        _platformService.OpenFolder(LocalTempFolder);
    }

    [RelayCommand]
    private void OpenPermanentFolder()
    {
        _platformService.OpenFolder(LocalPermanentFolder);
    }

    [RelayCommand]
    private void SaveSettings()
    {
        var trimmedUrl = HubUrl.Trim();
        if (!Uri.TryCreate(trimmedUrl, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            _toastService.Show("Hub URL must be a valid http:// or https:// address", ToastKind.Error);
            return;
        }

        _settings.HubUrl = trimmedUrl;
        _settings.AutoConnectOnStartup = AutoConnectOnStartup;
        _settings.MinimizeToTray = MinimizeToTray;
        _settings.KeepConnectedInBackground = KeepConnectedInBackground;
        _settings.ShowBackgroundNotification = ShowBackgroundNotification;
        _settings.AutoSyncLocalClipboard = AutoSyncLocalClipboard;
        _settings.AutoSyncHubClipboard = AutoSyncHubClipboard;
        _settings.LocalTempFolder = LocalTempFolder.Trim();
        _settings.LocalPermanentFolder = LocalPermanentFolder.Trim();
        _settings.MaxZoneAFiles = Math.Max(1, MaxZoneAFiles);

        _settingsService.Save(_settings);
        _mainVm.Devices.HubUrlInput = _settings.HubUrl;
        _mainVm.NotifySettingsChanged();
        _toastService.Show("Settings saved", ToastKind.Success, 2000);
    }
}
