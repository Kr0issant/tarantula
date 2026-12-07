using System.Collections.ObjectModel;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using client.Models;
using client.Services;

namespace client.ViewModels;

public partial class DevicesViewModel : ObservableObject
{
    private readonly MainWindowViewModel _mainVm;
    private readonly SignalRService _signalRService;
    private readonly ToastService _toastService;
    private readonly AppSettings _settings;

    [ObservableProperty]
    private string _nicknameInput;

    [ObservableProperty]
    private string _hubUrlInput;

    public string DeviceIdDisplay => string.IsNullOrWhiteSpace(_settings.DeviceId)
        ? "Not assigned yet"
        : _settings.DeviceId;

    public bool HasNoDevices => ConnectedDevices.Count == 0;

    public ObservableCollection<DeviceInfo> ConnectedDevices { get; } = [];

    public DevicesViewModel(
        MainWindowViewModel mainVm,
        SignalRService signalRService,
        ToastService toastService,
        AppSettings settings)
    {
        _mainVm = mainVm;
        _signalRService = signalRService;
        _toastService = toastService;
        _settings = settings;
        _nicknameInput = settings.DeviceNickname;
        _hubUrlInput = settings.HubUrl;

        ConnectedDevices.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasNoDevices));

        _signalRService.DevicesUpdated += devices =>
            Dispatcher.UIThread.Post(() => UpdateDevices(devices));

        RefreshSelfDevice();
    }

    [RelayCommand]
    private async Task SaveNicknameAsync()
    {
        if (string.IsNullOrWhiteSpace(NicknameInput))
        {
            _toastService.Show("Nickname cannot be empty", ToastKind.Error);
            return;
        }

        var name = NicknameInput.Trim();
        _mainVm.UpdateNickname(name);
        await _signalRService.SetNicknameAsync(name);
        _toastService.Show("Nickname updated", ToastKind.Success, 2000);
    }

    [RelayCommand]
    private async Task ConnectToHubAsync()
    {
        if (string.IsNullOrWhiteSpace(HubUrlInput))
        {
            _toastService.Show("Hub URL cannot be empty", ToastKind.Error);
            return;
        }

        await _mainVm.ConnectToHubAsync(HubUrlInput.Trim());
    }

    private void UpdateDevices(List<ServerDeviceInfo> devices)
    {
        ConnectedDevices.Clear();
        foreach (var d in devices)
        {
            ConnectedDevices.Add(new DeviceInfo
            {
                ConnectionId = d.ConnectionId ?? string.Empty,
                Nickname = d.Nickname,
                IpAddress = d.ConnectionId is not null ? "Connected" : "Idle",
                IsConnected = d.ConnectionId is not null,
                LastActiveUtc = DateTime.SpecifyKind(d.LastActive, DateTimeKind.Utc)
            });
        }
        OnPropertyChanged(nameof(DeviceIdDisplay));
    }

    public void RefreshSelfDevice()
    {
        OnPropertyChanged(nameof(DeviceIdDisplay));

        var existingSelf = ConnectedDevices.FirstOrDefault(d => d.IsSelf);
        if (existingSelf is not null)
        {
            ConnectedDevices.Remove(existingSelf);
        }

        if (ConnectedDevices.Count == 0)
        {
            ConnectedDevices.Add(new DeviceInfo
            {
                ConnectionId = "local",
                Nickname = _settings.DeviceNickname,
                IpAddress = "Local",
                IsConnected = true,
                IsSelf = true
            });
        }
    }
}
