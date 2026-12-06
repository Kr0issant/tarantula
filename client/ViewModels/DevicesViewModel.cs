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
    private readonly AppSettings _settings;

    [ObservableProperty]
    private string _nicknameInput;

    [ObservableProperty]
    private string _hubUrlInput;

    public ObservableCollection<DeviceInfo> ConnectedDevices { get; } = [];

    public DevicesViewModel(MainWindowViewModel mainVm, SignalRService signalRService, AppSettings settings)
    {
        _mainVm = mainVm;
        _signalRService = signalRService;
        _settings = settings;
        _nicknameInput = settings.DeviceNickname;
        _hubUrlInput = settings.HubUrl;

        _signalRService.DevicesUpdated += devices =>
            Dispatcher.UIThread.Post(() => UpdateDevices(devices));

        RefreshSelfDevice();
    }

    [RelayCommand]
    private async Task SaveNicknameAsync()
    {
        if (!string.IsNullOrWhiteSpace(NicknameInput))
        {
            var name = NicknameInput.Trim();
            _mainVm.UpdateNickname(name);
            await _signalRService.SetNicknameAsync(name);
        }
    }

    [RelayCommand]
    private async Task ConnectToHubAsync()
    {
        if (!string.IsNullOrWhiteSpace(HubUrlInput))
        {
            await _mainVm.ConnectToHubAsync(HubUrlInput.Trim());
        }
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
                IsConnected = d.ConnectionId is not null
            });
        }
    }

    public void RefreshSelfDevice()
    {
        var existingSelf = ConnectedDevices.FirstOrDefault(d => d.IsSelf);
        if (existingSelf is not null)
        {
            ConnectedDevices.Remove(existingSelf);
        }

        ConnectedDevices.Insert(0, new DeviceInfo
        {
            ConnectionId = "local",
            Nickname = $"{_settings.DeviceNickname} (This device)",
            IpAddress = "Local",
            IsConnected = true,
            IsSelf = true
        });
    }
}
