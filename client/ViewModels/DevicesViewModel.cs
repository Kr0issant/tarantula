using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using client.Models;

namespace client.ViewModels;

public partial class DevicesViewModel : ObservableObject
{
    private readonly MainWindowViewModel _mainVm;
    private readonly AppSettings _settings;

    [ObservableProperty]
    private string _nicknameInput;

    [ObservableProperty]
    private string _hubUrlInput;

    public ObservableCollection<DeviceInfo> ConnectedDevices { get; } = [];

    public DevicesViewModel(MainWindowViewModel mainVm, AppSettings settings)
    {
        _mainVm = mainVm;
        _settings = settings;
        _nicknameInput = settings.DeviceNickname;
        _hubUrlInput = settings.HubUrl;

        RefreshSelfDevice();
    }

    [RelayCommand]
    private void SaveNickname()
    {
        if (!string.IsNullOrWhiteSpace(NicknameInput))
        {
            _mainVm.UpdateNickname(NicknameInput.Trim());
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
