using System.Collections.ObjectModel;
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

    public ToastService Toast { get; }

    [ObservableProperty]
    private AppSettings _settings;

    [ObservableProperty]
    private string _hubUrl = string.Empty;

    [ObservableProperty]
    private string _deviceNickname = string.Empty;

    [ObservableProperty]
    private string _connectionStatusText = "Disconnected";

    [ObservableProperty]
    private IBrush _connectionStatusBrush = Brushes.IndianRed;

    [ObservableProperty]
    private string _connectButtonText = "Connect";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsFeedActive))]
    [NotifyPropertyChangedFor(nameof(IsFilesActive))]
    [NotifyPropertyChangedFor(nameof(IsTransfersActive))]
    [NotifyPropertyChangedFor(nameof(IsDevicesActive))]
    [NotifyPropertyChangedFor(nameof(IsSettingsActive))]
    private int _selectedTabIndex;

    public bool IsFeedActive => SelectedTabIndex == 0;
    public bool IsFilesActive => SelectedTabIndex == 1;
    public bool IsTransfersActive => SelectedTabIndex == 2;
    public bool IsDevicesActive => SelectedTabIndex == 3;
    public bool IsSettingsActive => SelectedTabIndex == 4;

    public ObservableCollection<ToastItem> Toasts => Toast.Toasts;

    public event Action<string>? RemoteTextForClipboard;

    public FeedViewModel Feed { get; }
    public FilesViewModel Files { get; }
    public TransfersViewModel Transfers { get; }
    public DevicesViewModel Devices { get; }
    public SettingsViewModel SettingsVm { get; }

    public MainWindowViewModel(
        SettingsService settingsService,
        SignalRService signalRService,
        FileTransferService fileTransferService,
        ToastService toastService,
        IPlatformService platformService)
    {
        _settingsService = settingsService;
        _signalRService = signalRService;
        Toast = toastService;
        _settings = _settingsService.Load();
        if (string.IsNullOrWhiteSpace(_settings.LocalPermanentFolder))
        {
            _settings.LocalPermanentFolder = platformService.GetDefaultPermanentFolder();
        }
        _hubUrl = _settings.HubUrl;
        _deviceNickname = _settings.DeviceNickname;

        Transfers = new TransfersViewModel(platformService);
        Feed = new FeedViewModel(signalRService, fileTransferService, Transfers, toastService, platformService, _settings);
        Files = new FilesViewModel(signalRService, fileTransferService, Transfers, toastService, platformService, _settings);
        Devices = new DevicesViewModel(this, signalRService, toastService, _settings);
        SettingsVm = new SettingsViewModel(settingsService, toastService, platformService, _settings, this);

        Feed.FileUploaded += metadata => Files.UpsertLocalUpload(metadata);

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
            Dispatcher.UIThread.Post(() => Toast.Show(error, ToastKind.Error));

        if (_settings.AutoConnectOnStartup)
        {
            _ = ConnectOrDisconnectAsync();
        }
    }

    [RelayCommand]
    private void SelectTab(string indexStr)
    {
        if (int.TryParse(indexStr, out var idx))
        {
            SelectedTabIndex = idx;
        }
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    public async Task ConnectOrDisconnectAsync()
    {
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
        SettingsVm.HubUrl = hubUrl;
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

    public void SaveWindowSize(double width, double height)
    {
        if (width >= 700 && height >= 480)
        {
            Settings.WindowWidth = width;
            Settings.WindowHeight = height;
            _settingsService.Save(Settings);
        }
    }

    private void OnConnectionStatusChanged(ConnectionStatus status)
    {
        switch (status)
        {
            case ConnectionStatus.Connected:
                ConnectionStatusText = "Connected";
                ConnectionStatusBrush = Brushes.LimeGreen;
                ConnectButtonText = "Disconnect";
                Toast.Show("Connected to hub", ToastKind.Success, 2200);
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
