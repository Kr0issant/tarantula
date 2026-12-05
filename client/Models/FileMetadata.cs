namespace client.Models;

public enum FileStorageKind
{
    TempZoneB,
    Permanent
}

public class FileMetadata
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string FileName { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public string SenderNickname { get; set; } = "Unknown";
    public DateTimeOffset UploadedAt { get; set; } = DateTimeOffset.Now;
    public FileStorageKind StorageKind { get; set; } = FileStorageKind.TempZoneB;
    public bool IsDownloaded { get; set; }
    public string? LocalPath { get; set; }
    public double DownloadProgress { get; set; }

    public bool IsPermanent => StorageKind == FileStorageKind.Permanent;
    public string BadgeText => IsPermanent ? "Permanent" : "Temp (Zone B)";
    public string FormattedUploadedAt => UploadedAt.LocalDateTime.ToString("g");

    public string FormattedSize
    {
        get
        {
            if (SizeBytes < 1024) return $"{SizeBytes} B";
            if (SizeBytes < 1024 * 1024) return $"{SizeBytes / 1024.0:F1} KB";
            if (SizeBytes < 1024L * 1024 * 1024) return $"{SizeBytes / (1024.0 * 1024.0):F1} MB";
            return $"{SizeBytes / (1024.0 * 1024.0 * 1024.0):F2} GB";
        }
    }
}
