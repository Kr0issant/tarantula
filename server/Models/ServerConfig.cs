namespace Models;

public static class ServerConfig
{
    public static int DEVICE_TIMEOUT_MINUTES = 5;
    public static int CLIPBOARD_HISTORY_LIMIT = 20;
    public static long MAX_QUICKIE_BYTES = 10 * 1024 * 1024;
    public static long MAX_TEMP_STORAGE_BYTES = 500 * 1024 * 1024;
    public static long MAX_UPLOAD_BYTES = 500 * 1024 * 1024;
    public static int CLEANUP_INTERVAL_MINUTES = 2;
    public static string PERMANENT_STORAGE_PATH = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        "Downloads",
        "tarantula");
}
