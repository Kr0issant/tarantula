namespace client.Models;

public class DeviceInfo
{
    public string ConnectionId { get; set; } = string.Empty;
    public string Nickname { get; set; } = "Unknown Device";
    public string IpAddress { get; set; } = string.Empty;
    public bool IsConnected { get; set; }
    public bool IsSelf { get; set; }
    public DateTime LastActiveUtc { get; set; } = DateTime.UtcNow;

    public string StatusText => IsConnected ? "Online" : "Idle";

    public string LastActiveText
    {
        get
        {
            if (IsConnected) return "Active now";
            var diff = DateTime.UtcNow - LastActiveUtc;
            if (diff.TotalMinutes < 1) return "Just now";
            if (diff.TotalMinutes < 60) return $"{(int)diff.TotalMinutes}m ago";
            return $"{(int)diff.TotalHours}h ago";
        }
    }
}
