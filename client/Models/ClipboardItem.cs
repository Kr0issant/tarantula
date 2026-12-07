using CommunityToolkit.Mvvm.ComponentModel;

namespace client.Models;

public enum FeedItemKind
{
    Text,
    ZoneAFile
}

public partial class ClipboardItem : ObservableObject
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public FeedItemKind Kind { get; set; } = FeedItemKind.Text;
    public string SenderNickname { get; set; } = "Unknown";
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.Now;

    // Text payload
    public string? TextContent { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MaxTextLines))]
    [NotifyPropertyChangedFor(nameof(ExpandButtonText))]
    private bool _isExpanded;

    // Zone A file payload
    public string? FileName { get; set; }
    public long FileSizeBytes { get; set; }
    public string? LocalFilePath { get; set; }
    public string FileStatus { get; set; } = "Auto-downloaded";

    public bool IsText => Kind == FeedItemKind.Text;
    public bool IsFile => Kind == FeedItemKind.ZoneAFile;

    public bool IsLongText => IsText && !string.IsNullOrEmpty(TextContent)
        && (TextContent.Length > 260 || TextContent.Count(c => c == '\n') >= 4);

    public int MaxTextLines => IsExpanded ? 0 : 5;
    public string ExpandButtonText => IsExpanded ? "Show less" : "Show more";

    public string FormattedTimestamp => Timestamp.LocalDateTime.ToString("HH:mm:ss");
    public string FormattedSize => FormatBytes(FileSizeBytes);

    private static string FormatBytes(long bytes)
    {
        if (bytes < 1024) return $"{bytes} B";
        if (bytes < 1024 * 1024) return $"{bytes / 1024.0:F1} KB";
        return $"{bytes / (1024.0 * 1024.0):F1} MB";
    }
}
