using System.IO;

namespace client.Models;

public class AppSettings
{
    public string HubUrl { get; set; } = "http://127.0.0.1:5168";
    public string? DeviceId { get; set; }
    public string DeviceNickname { get; set; } = Environment.MachineName;
    public bool AutoConnectOnStartup { get; set; } = false;
    public bool MinimizeToTray { get; set; } = true;
    public bool KeepConnectedInBackground { get; set; } = false;
    public bool ShowBackgroundNotification { get; set; } = true;

    public bool AutoSyncLocalClipboard { get; set; } = false;
    public bool AutoSyncHubClipboard { get; set; } = false;

    public string LocalTempFolder { get; set; } = Path.Combine(
        Path.GetTempPath(),
        "tarantula");

    public string LocalPermanentFolder { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        "Downloads");

    public int MaxZoneAFiles { get; set; } = 10;

    public double WindowWidth { get; set; } = 960;
    public double WindowHeight { get; set; } = 660;
}
