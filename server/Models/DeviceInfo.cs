namespace Models;

public class DeviceInfo
{
    public string? ConnectionId { get; private set; }
    public string Nickname { get; private set; }
    public DateTime LastActive { get; private set; }

    public DeviceInfo(string connectionId, string? nickname)
    {
        ConnectionId = connectionId;
        Nickname = string.IsNullOrWhiteSpace(nickname) ? "Guest" : nickname;
    }

    public void UpdateConnectionId(string? newConnectionId)
    {
        ConnectionId = newConnectionId;
    }

    public void ChangeNickname(string nickname)
    {
        if (!string.IsNullOrWhiteSpace(nickname))
        {
            Nickname = nickname;
        }
    }

    public void UpdateLastActive()
    {
        LastActive = DateTime.UtcNow;
    }

    public bool IsValid()
    {
        return ConnectionId is not null || ((DateTime.UtcNow - LastActive).TotalMinutes < ServerConfig.DEVICE_TIMEOUT_MINUTES);
    }
}
