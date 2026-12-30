using Services;
using Xunit;

namespace Tarantula.Server.Tests;

public class DeviceRegistryTests
{
    [Fact]
    public void RegisterOrReconnect_AssignsNewId_AndReconnectsExistingId()
    {
        var registry = new DeviceRegistry();

        var assignedId = registry.RegisterOrReconnect(null, "conn-1", "Desktop");
        Assert.False(string.IsNullOrWhiteSpace(assignedId));
        Assert.True(registry.TryGetDevice(assignedId, out var device));
        Assert.Equal("Desktop", device!.Nickname);
        Assert.Equal("conn-1", device.ConnectionId);

        var reconnectedId = registry.RegisterOrReconnect(assignedId, "conn-2", "Desktop-Renamed");
        Assert.Equal(assignedId, reconnectedId);
        Assert.Equal("conn-2", device.ConnectionId);
        Assert.Equal("Desktop-Renamed", device.Nickname);
    }

    [Fact]
    public void MarkDisconnected_ClearsConnectionId_AndUpdatesNicknameByConnection()
    {
        var registry = new DeviceRegistry();
        var id = registry.RegisterOrReconnect(null, "conn-1", "Phone");

        registry.UpdateNicknameByConnectionId("conn-1", "Pixel");
        Assert.True(registry.TryGetDevice(id, out var device));
        Assert.Equal("Pixel", device!.Nickname);

        registry.MarkDisconnected("conn-1");
        Assert.Null(device.ConnectionId);
        Assert.False(registry.TryGetByConnectionId("conn-1", out _, out _));
    }

    [Fact]
    public void MarkDisconnected_StaleConnectionId_DoesNotClearNewConnection()
    {
        var registry = new DeviceRegistry();
        var id = registry.RegisterOrReconnect(null, "conn-old", "Laptop");
        registry.RegisterOrReconnect(id, "conn-new", "Laptop");

        registry.MarkDisconnected("conn-old");

        Assert.True(registry.TryGetDevice(id, out var device));
        Assert.Equal("conn-new", device!.ConnectionId);
    }
}
