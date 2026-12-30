using System.Collections.Concurrent;
using Models;

namespace Services;

public class DeviceRegistry
{
    private readonly ConcurrentDictionary<string, DeviceInfo> _devices = new();
    private readonly Lock _lifecycleLock = new();

    public string RegisterOrReconnect(string? deviceId, string connectionId, string? nickname = null)
    {
        lock (_lifecycleLock)
        {
            if (!string.IsNullOrWhiteSpace(deviceId) && _devices.TryGetValue(deviceId, out DeviceInfo? existing))
            {
                existing.UpdateConnectionId(connectionId);
                if (!string.IsNullOrWhiteSpace(nickname))
                {
                    existing.ChangeNickname(nickname);
                }

                return deviceId;
            }

            var newDeviceId = Guid.NewGuid().ToString();
            _devices[newDeviceId] = new DeviceInfo(connectionId, nickname);
            return newDeviceId;
        }
    }

    public bool TryGetDevice(string deviceId, out DeviceInfo? device)
    {
        return _devices.TryGetValue(deviceId, out device);
    }

    public bool TryGetByConnectionId(string connectionId, out string? deviceId, out DeviceInfo? device)
    {
        var match = _devices.FirstOrDefault(kvp => kvp.Value.ConnectionId == connectionId);
        if (match.Key is not null)
        {
            deviceId = match.Key;
            device = match.Value;
            return true;
        }

        deviceId = null;
        device = null;
        return false;
    }

    public void UpdateNickname(string deviceId, string newNickname)
    {
        if (_devices.TryGetValue(deviceId, out DeviceInfo? device))
        {
            device.ChangeNickname(newNickname);
        }
    }

    public void UpdateNicknameByConnectionId(string connectionId, string newNickname)
    {
        if (TryGetByConnectionId(connectionId, out _, out var device) && device is not null)
        {
            device.ChangeNickname(newNickname);
        }
    }

    public void MarkDisconnected(string connectionId)
    {
        if (TryGetByConnectionId(connectionId, out _, out var device) && device is not null)
        {
            device.TryClearConnectionId(connectionId);
        }
    }

    public int RemoveExpiredDevices()
    {
        var removed = 0;
        lock (_lifecycleLock)
        {
            foreach (var kvp in _devices)
            {
                if (!kvp.Value.IsValid() && _devices.TryRemove(kvp.Key, out _))
                {
                    removed++;
                }
            }
        }
        return removed;
    }

    public List<object> GetAllDevices()
    {
        return _devices
            .Select(kvp => (object)new
            {
                DeviceId = kvp.Key,
                kvp.Value.Nickname,
                IsConnected = kvp.Value.ConnectionId is not null,
                kvp.Value.LastActive
            })
            .ToList();
    }
}
