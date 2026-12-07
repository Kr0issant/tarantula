using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using client.Models;
using client.Services;

namespace client.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly SettingsService _settingsService;
    private readonly AppSettings _settings;
    private readonly MainWindowViewModel _mainVm;

    [ObservableProperty]
    private string _hubUrl;

    [ObservableProperty]
    private bool _autoConnectOnStartup;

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

    [ObservableProperty]
    private string? _savedMessage;

    public SettingsViewModel(
        SettingsService settingsService,
        AppSettings settings,
        MainWindowViewModel mainVm)
    {
        _settingsService = settingsService;
        _settings = settings;
        _mainVm = mainVm;

        _hubUrl = settings.HubUrl;
        _autoConnectOnStartup = settings.AutoConnectOnStartup;
        _autoSyncLocalClipboard = settings.AutoSyncLocalClipboard;
        _autoSyncHubClipboard = settings.AutoSyncHubClipboard;
        _localTempFolder = settings.LocalTempFolder;
        _localPermanentFolder = settings.LocalPermanentFolder;
        _maxZoneAFiles = settings.MaxZoneAFiles;
    }

    [RelayCommand]
    private void SaveSettings()
    {
        _settings.HubUrl = HubUrl.Trim();
        _settings.AutoConnectOnStartup = AutoConnectOnStartup;
        _settings.AutoSyncLocalClipboard = AutoSyncLocalClipboard;
        _settings.AutoSyncHubClipboard = AutoSyncHubClipboard;
        _settings.LocalTempFolder = LocalTempFolder.Trim();
        _settings.LocalPermanentFolder = LocalPermanentFolder.Trim();
        _settings.MaxZoneAFiles = Math.Max(1, MaxZoneAFiles);

        _settingsService.Save(_settings);
        _mainVm.Devices.HubUrlInput = _settings.HubUrl;
        _mainVm.NotifySettingsChanged();
        SavedMessage = "Settings saved.";
    }
}
