namespace Models;

public class DeviceInfo
{
    private readonly Lock _lock = new();
    private string? _connectionId;
    private string _nickname;
    private DateTime _lastActive;

    public string? ConnectionId
    {
        get { lock (_lock) { return _connectionId; } }
    }

    public string Nickname
    {
        get { lock (_lock) { return _nickname; } }
    }

    public DateTime LastActive
    {
        get { lock (_lock) { return _lastActive; } }
    }

    public DeviceInfo(string connectionId, string? nickname)
    {
        _connectionId = connectionId;
        _nickname = string.IsNullOrWhiteSpace(nickname) ? "Guest" : nickname;
        _lastActive = DateTime.UtcNow;
    }

    public void UpdateConnectionId(string? newConnectionId)
    {
        lock (_lock)
        {
            _connectionId = newConnectionId;
            _lastActive = DateTime.UtcNow;
        }
    }

    public bool TryClearConnectionId(string expectedConnectionId)
    {
        lock (_lock)
        {
            if (_connectionId != expectedConnectionId)
                return false;

            _connectionId = null;
            _lastActive = DateTime.UtcNow;
            return true;
        }
    }

    public void ChangeNickname(string nickname)
    {
        if (string.IsNullOrWhiteSpace(nickname))
            return;

        lock (_lock)
        {
            _nickname = nickname;
            _lastActive = DateTime.UtcNow;
        }
    }

    public bool IsValid()
    {
        lock (_lock)
        {
            return _connectionId is not null || (DateTime.UtcNow - _lastActive).TotalMinutes < ServerConfig.DEVICE_TIMEOUT_MINUTES;
        }
    }
}
