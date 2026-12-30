using CommunityToolkit.Mvvm.ComponentModel;

namespace client.Models;

public enum TransferDirection
{
    Upload,
    Download
}

public enum TransferStatus
{
    InProgress,
    Completed,
    Failed,
    Cancelled
}

public partial class TransferItem : ObservableObject
{
    private int _ctsDisposed;
    public string Id { get; } = Guid.NewGuid().ToString("N");
    public string FileName { get; }
    public TransferDirection Direction { get; }
    public DateTimeOffset StartedAt { get; } = DateTimeOffset.Now;
    public CancellationTokenSource CancellationSource { get; } = new();

    public void Cancel()
    {
        if (Volatile.Read(ref _ctsDisposed) != 0)
            return;

        try
        {
            CancellationSource.Cancel();
        }
        catch (ObjectDisposedException)
        {
            // Ignore if already disposed.
        }
    }

    public void DisposeCancellationSource()
    {
        if (Interlocked.Exchange(ref _ctsDisposed, 1) == 0)
        {
            CancellationSource.Dispose();
        }
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ProgressPercent))]
    [NotifyPropertyChangedFor(nameof(FormattedProgress))]
    private long _bytesTransferred;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ProgressPercent))]
    [NotifyPropertyChangedFor(nameof(FormattedProgress))]
    private long _totalBytes;

    [ObservableProperty]
    private string _speedText = "Starting...";

    [ObservableProperty]
    private string _etaText = "--";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsInProgress))]
    [NotifyPropertyChangedFor(nameof(IsCompleted))]
    [NotifyPropertyChangedFor(nameof(StatusLabel))]
    private TransferStatus _status = TransferStatus.InProgress;

    [ObservableProperty]
    private string? _localPath;

    public TransferItem(string fileName, TransferDirection direction, long totalBytes, string? localPath = null)
    {
        FileName = fileName;
        Direction = direction;
        _totalBytes = totalBytes;
        _localPath = localPath;
    }

    public string DirectionLabel => Direction == TransferDirection.Upload ? "Upload" : "Download";
    public bool IsInProgress => Status == TransferStatus.InProgress;
    public bool IsCompleted => Status == TransferStatus.Completed;

    public string StatusLabel => Status switch
    {
        TransferStatus.InProgress => DirectionLabel,
        TransferStatus.Completed => $"{DirectionLabel}ed",
        TransferStatus.Cancelled => "Cancelled",
        TransferStatus.Failed => "Failed",
        _ => DirectionLabel
    };

    public double ProgressPercent => TotalBytes > 0
        ? Math.Clamp(BytesTransferred * 100.0 / TotalBytes, 0, 100)
        : 0;

    public string FormattedProgress => TotalBytes > 0
        ? $"{FormatBytes(BytesTransferred)} / {FormatBytes(TotalBytes)}"
        : FormatBytes(BytesTransferred);

    public static string FormatBytes(long bytes)
    {
        if (bytes < 1024) return $"{bytes} B";
        if (bytes < 1024 * 1024) return $"{bytes / 1024.0:F1} KB";
        if (bytes < 1024L * 1024 * 1024) return $"{bytes / (1024.0 * 1024.0):F1} MB";
        return $"{bytes / (1024.0 * 1024.0 * 1024.0):F2} GB";
    }
}
