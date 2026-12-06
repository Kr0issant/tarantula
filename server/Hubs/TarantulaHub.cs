using Microsoft.AspNetCore.SignalR;
using Services;

namespace server.Hubs;

public class TarantulaHub : Hub
{
    private readonly DeviceRegistry _deviceRegistry;
    private readonly ClipboardHistoryService _clipboardHistory;

    public TarantulaHub(DeviceRegistry deviceRegistry, ClipboardHistoryService clipboardHistory)
    {
        _deviceRegistry = deviceRegistry;
        _clipboardHistory = clipboardHistory;
    }
    public override async Task OnConnectedAsync()
    {
        var queryDeviceId = Context.GetHttpContext()?.Request.Query["deviceId"].ToString();
        var queryDeviceNickname = Context.GetHttpContext()?.Request.Query["deviceNickname"].ToString();
        var assignedDeviceId = _deviceRegistry.RegisterOrReconnect(queryDeviceId, Context.ConnectionId, queryDeviceNickname);

        await Clients.Caller.SendAsync("AssignedDeviceId", assignedDeviceId);
        await Clients.Caller.SendAsync("ClipboardUpdated", _clipboardHistory.GetAllEntries());

        await Clients.All.SendAsync("DevicesUpdated", _deviceRegistry.GetAllDevices());

        await base.OnConnectedAsync();
    }
    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        _deviceRegistry.RemoveDevice(Context.ConnectionId);

        await Clients.All.SendAsync("DevicesUpdated", _deviceRegistry.GetAllDevices());

        await base.OnDisconnectedAsync(exception);
    }
    public async Task SetNickname(string name)
    {
        _deviceRegistry.UpdateNickname(Context.ConnectionId, name);
        
        await Clients.All.SendAsync("DevicesUpdated", _deviceRegistry.GetAllDevices());
    }

    public async Task SyncText(string deviceId, string text)
    {
        if (_deviceRegistry.TryGetDevice(deviceId, out var device))
        {
            _clipboardHistory.AddEntry(device?.Nickname ?? "Guest", text);

            await Clients.All.SendAsync("ClipboardUpdated", _clipboardHistory.GetAllEntries());
        }
    }
}
