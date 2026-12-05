using System.IO;

namespace client.Models;

public class AppSettings
{
    public string HubUrl { get; set; } = "http://100.115.110.3:5168/tarantula";
    public string? DeviceId { get; set; }
    public string DeviceNickname { get; set; } = Environment.MachineName;
    public bool AutoConnectOnStartup { get; set; } = false;

    public string CopyHotkey { get; set; } = "Ctrl+Shift+C";
    public string PasteHotkey { get; set; } = "Ctrl+Shift+V";

    public string LocalTempFolder { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Tarantula",
        "Temp");

    public int MaxZoneAFiles { get; set; } = 10;
}
