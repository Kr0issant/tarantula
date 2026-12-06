using System.Collections.Concurrent;
using Models;

namespace Services;

public class DeviceRegistry
{
    private readonly ConcurrentDictionary<string, DeviceInfo> _devices;
    public DeviceRegistry()
    {
        _devices = new ConcurrentDictionary<string, DeviceInfo>();
    }
    public string RegisterOrReconnect(string? deviceId, string connectionId, string? nickname = null)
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
        else
        {
            var newDeviceId = Guid.NewGuid().ToString(); 
            _devices[newDeviceId] = new DeviceInfo(connectionId, nickname);
            return newDeviceId;
        }
    }

    public bool TryGetDevice(string deviceId, out DeviceInfo? device)
    {
        return _devices.TryGetValue(deviceId, out device);
    }

    public List<string> GetAllDevices()
    {
        List<string> devices = new List<string>();
        foreach (var device in _devices.Values)
        {
            devices.Add(device.Nickname);
        }
        return devices;
    }

    public void UpdateNickname(string connectionId, string newNickname)
    {
        var match = _devices.FirstOrDefault(kvp => kvp.Value.ConnectionId == connectionId);
        if (match.Key is not null)
        {
            match.Value.ChangeNickname(newNickname);
        }
    }

    public void RemoveDevice(string connectionId)
    {
        var match = _devices.FirstOrDefault(kvp => kvp.Value.ConnectionId == connectionId);
        if (match.Key is not null)
        {
            // TODO: set connection id to null and only remove after timeout (isvalid is false)
            match.Value.UpdateLastActive();
            _devices.TryRemove(match);
        }
    }
}