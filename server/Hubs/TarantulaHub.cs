using Microsoft.AspNetCore.SignalR;
using Services;

namespace server.Hubs;

public class TarantulaHub : Hub
{
    private readonly DeviceRegistry _registry;
    private readonly ClipboardHistoryService _clipboard;

    public TarantulaHub(DeviceRegistry registry, ClipboardHistoryService clipboard)
    {
        _registry = registry;
        _clipboard = clipboard;
    }

    public override async Task OnConnectedAsync()
    {
        var queryDeviceId = Context.GetHttpContext()?.Request.Query["deviceId"].ToString();
        var queryDeviceNickname = Context.GetHttpContext()?.Request.Query["deviceNickname"].ToString();
        var assignedDeviceId = _registry.RegisterOrReconnect(queryDeviceId, Context.ConnectionId, queryDeviceNickname);

        await Clients.Caller.SendAsync("AssignedDeviceId", assignedDeviceId);
        await Clients.Caller.SendAsync("ClipboardHistory", _clipboard.GetAllEntries());
        await Clients.All.SendAsync("DevicesUpdated", _registry.GetAllDevices());

        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        _registry.MarkDisconnected(Context.ConnectionId);
        await Clients.All.SendAsync("DevicesUpdated", _registry.GetAllDevices());
        await base.OnDisconnectedAsync(exception);
    }

    public async Task SetNickname(string name)
    {
        _registry.UpdateNicknameByConnectionId(Context.ConnectionId, name);
        await Clients.All.SendAsync("DevicesUpdated", _registry.GetAllDevices());
    }

    public async Task SyncText(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;

        var nickname = _registry.TryGetByConnectionId(Context.ConnectionId, out _, out var device) && device is not null
            ? device.Nickname
            : "Guest";

        var entry = _clipboard.AddEntry(nickname, text);
        await Clients.Others.SendAsync("ReceiveText", entry);
    }
}
