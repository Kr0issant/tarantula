using System.IO;

namespace client.Models;

public class AppSettings
{
    public string HubUrl { get; set; } = "http://100.115.110.3:5168/tarantula";
    public string? DeviceId { get; set; }
    public string DeviceNickname { get; set; } = Environment.MachineName;
    public bool AutoConnectOnStartup { get; set; } = false;

    public bool AutoSyncLocalClipboard { get; set; } = false;
    public bool AutoSyncHubClipboard { get; set; } = false;

    public string LocalTempFolder { get; set; } = Path.Combine(
        Path.GetTempPath(),
        "tarantula");

    public string LocalPermanentFolder { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        "Downloads");

    public int MaxZoneAFiles { get; set; } = 10;
}
