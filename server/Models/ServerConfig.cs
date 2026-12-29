using System.Text.Json;

namespace Models;

public class ServerSettings
{
    public string ListenUrl { get; set; } = "http://0.0.0.0:5168";
    public int DeviceTimeoutMinutes { get; set; } = 5;
    public int CleanupIntervalMinutes { get; set; } = 5;
    public int ClipboardHistoryLimit { get; set; } = 20;
    public long MaxQuickieBytes { get; set; } = 10 * 1024 * 1024;
    public long MaxTempStorageBytes { get; set; } = 10L * 1024 * 1024 * 1024;
    public string PermanentStoragePath { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        "Downloads",
        "tarantula");

    public string GitHubRepo { get; set; } = "Kr0issant/tarantula";
    public bool CheckForUpdates { get; set; } = true;
    public bool AutoUpdate { get; set; } = false;
    public int UpdateCheckIntervalMinutes { get; set; } = 360;
}

public static class ServerConfig
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public static string LISTEN_URL = "http://0.0.0.0:5168";
    public static int DEVICE_TIMEOUT_MINUTES = 5;
    public static int CLEANUP_INTERVAL_MINUTES = 5;
    public static int CLIPBOARD_HISTORY_LIMIT = 20;
    public static long MAX_QUICKIE_BYTES = 10 * 1024 * 1024;
    public static long MAX_TEMP_STORAGE_BYTES = 10L * 1024 * 1024 * 1024;
    public static string PERMANENT_STORAGE_PATH = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        "Downloads",
        "tarantula");

    public static string GITHUB_REPO = "Kr0issant/tarantula";
    public static bool CHECK_FOR_UPDATES = true;
    public static bool AUTO_UPDATE = false;
    public static int UPDATE_CHECK_INTERVAL_MINUTES = 360;

    public static string GetDefaultConfigPath()
    {
        var envPath = Environment.GetEnvironmentVariable("TARANTULA_CONFIG");
        if (!string.IsNullOrWhiteSpace(envPath))
            return envPath;

        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        return Path.Combine(appData, "Tarantula", "server-config.json");
    }

    public static ServerSettings LoadOrCreate(string? configPath = null)
    {
        var path = string.IsNullOrWhiteSpace(configPath) ? GetDefaultConfigPath() : configPath;
        ServerSettings settings;

        if (File.Exists(path))
        {
            try
            {
                var json = File.ReadAllText(path);
                settings = JsonSerializer.Deserialize<ServerSettings>(json, JsonOptions) ?? new ServerSettings();
            }
            catch
            {
                settings = new ServerSettings();
            }
        }
        else
        {
            settings = new ServerSettings();
            try
            {
                var dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir))
                    Directory.CreateDirectory(dir);
                File.WriteAllText(path, JsonSerializer.Serialize(settings, JsonOptions));
            }
            catch
            {
                // Ignore if config directory is read-only.
            }
        }

        Apply(settings);
        return settings;
    }

    public static void Apply(ServerSettings settings)
    {
        if (!string.IsNullOrWhiteSpace(settings.ListenUrl))
            LISTEN_URL = settings.ListenUrl;

        DEVICE_TIMEOUT_MINUTES = Math.Max(1, settings.DeviceTimeoutMinutes);
        CLEANUP_INTERVAL_MINUTES = Math.Max(1, settings.CleanupIntervalMinutes);
        CLIPBOARD_HISTORY_LIMIT = Math.Max(1, settings.ClipboardHistoryLimit);
        MAX_QUICKIE_BYTES = Math.Max(1024, settings.MaxQuickieBytes);
        MAX_TEMP_STORAGE_BYTES = Math.Max(1024 * 1024, settings.MaxTempStorageBytes);

        if (!string.IsNullOrWhiteSpace(settings.PermanentStoragePath))
            PERMANENT_STORAGE_PATH = settings.PermanentStoragePath;

        if (!string.IsNullOrWhiteSpace(settings.GitHubRepo))
            GITHUB_REPO = settings.GitHubRepo;

        CHECK_FOR_UPDATES = settings.CheckForUpdates;
        AUTO_UPDATE = settings.AutoUpdate;
        UPDATE_CHECK_INTERVAL_MINUTES = Math.Max(5, settings.UpdateCheckIntervalMinutes);
    }
}
