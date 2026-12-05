namespace client.Models;

public class DeviceInfo
{
    public string ConnectionId { get; set; } = string.Empty;
    public string Nickname { get; set; } = "Unknown Device";
    public string IpAddress { get; set; } = string.Empty;
    public bool IsConnected { get; set; }
    public bool IsSelf { get; set; }

    public string StatusText => IsConnected ? "Online" : "Offline";
}
