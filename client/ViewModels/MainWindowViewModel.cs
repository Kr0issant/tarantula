using Avalonia.Media;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using client.Models;
using client.Services;

namespace client.ViewModels;

public partial class MainWindowViewModel : ObservableObject
{
    private readonly SettingsService _settingsService;
    private readonly SignalRService _signalRService;

    [ObservableProperty]
    private AppSettings _settings;

    [ObservableProperty]
    private string _hubUrl = string.Empty;

    [ObservableProperty]
    private string _deviceNickname = string.Empty;

    [ObservableProperty]
    private string _connectionStatusText = "Disconnected";

    [ObservableProperty]
    private IBrush _connectionStatusBrush = Brushes.Gray;

    [ObservableProperty]
    private string _connectButtonText = "Connect";

    [ObservableProperty]
    private string? _statusBannerMessage;

    [ObservableProperty]
    private int _selectedTabIndex;

    public event Action<string>? RemoteTextForClipboard;

    public FeedViewModel Feed { get; }
    public FilesViewModel Files { get; }
    public DevicesViewModel Devices { get; }
    public SettingsViewModel SettingsVm { get; }

    public MainWindowViewModel(
        SettingsService settingsService,
        SignalRService signalRService,
        FileTransferService fileTransferService)
    {
        _settingsService = settingsService;
        _signalRService = signalRService;
        _settings = _settingsService.Load();
        _hubUrl = _settings.HubUrl;
        _deviceNickname = _settings.DeviceNickname;

        Feed = new FeedViewModel(signalRService, fileTransferService, _settings);
        Files = new FilesViewModel(signalRService, fileTransferService, _settings);
        Devices = new DevicesViewModel(this, signalRService, _settings);
        SettingsVm = new SettingsViewModel(settingsService, _settings, this);

        _signalRService.StatusChanged += status =>
            Dispatcher.UIThread.Post(() => OnConnectionStatusChanged(status));

        _signalRService.DeviceIdAssigned += assignedId =>
            Dispatcher.UIThread.Post(() =>
            {
                if (Settings.DeviceId != assignedId)
                {
                    Settings.DeviceId = assignedId;
                    _settingsService.Save(Settings);
                    OnPropertyChanged(nameof(Settings));
                    Devices.RefreshSelfDevice();
                }
            });

        _signalRService.TextReceived += entry =>
            Dispatcher.UIThread.Post(() =>
            {
                if (Settings.AutoSyncHubClipboard)
                {
                    RemoteTextForClipboard?.Invoke(entry.Text);
                }
            });

        _signalRService.ErrorOccurred += error =>
            Dispatcher.UIThread.Post(() => StatusBannerMessage = error);

        if (_settings.AutoConnectOnStartup)
        {
            _ = ConnectOrDisconnectAsync();
        }
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    public async Task ConnectOrDisconnectAsync()
    {
        StatusBannerMessage = null;

        if (_signalRService.Status is ConnectionStatus.Connected or ConnectionStatus.Connecting or ConnectionStatus.Reconnecting)
        {
            await _signalRService.DisconnectAsync();
        }
        else
        {
            await _signalRService.ConnectAsync(Settings.HubUrl, Settings.DeviceId, Settings.DeviceNickname);
        }
    }

    public async Task ConnectToHubAsync(string hubUrl)
    {
        Settings.HubUrl = hubUrl;
        HubUrl = hubUrl;
        _settingsService.Save(Settings);
        await _signalRService.ConnectAsync(hubUrl, Settings.DeviceId, Settings.DeviceNickname);
    }

    public void UpdateNickname(string nickname)
    {
        Settings.DeviceNickname = nickname;
        DeviceNickname = nickname;
        _settingsService.Save(Settings);
        Devices.RefreshSelfDevice();
    }

    public void NotifySettingsChanged()
    {
        HubUrl = Settings.HubUrl;
        DeviceNickname = Settings.DeviceNickname;
    }

    private void OnConnectionStatusChanged(ConnectionStatus status)
    {
        switch (status)
        {
            case ConnectionStatus.Connected:
                ConnectionStatusText = "Connected";
                ConnectionStatusBrush = Brushes.LimeGreen;
                ConnectButtonText = "Disconnect";
                break;
            case ConnectionStatus.Connecting:
                ConnectionStatusText = "Connecting...";
                ConnectionStatusBrush = Brushes.Goldenrod;
                ConnectButtonText = "Cancel";
                break;
            case ConnectionStatus.Reconnecting:
                ConnectionStatusText = "Reconnecting...";
                ConnectionStatusBrush = Brushes.Goldenrod;
                ConnectButtonText = "Disconnect";
                break;
            default:
                ConnectionStatusText = "Disconnected";
                ConnectionStatusBrush = Brushes.IndianRed;
                ConnectButtonText = "Connect";
                break;
        }
    }
}
