using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;

namespace client.Models;

public partial class PendingUploadFile : ObservableObject
{
    public const long MaxQuickieBytes = 10 * 1024 * 1024;

    public string LocalPath { get; }
    public string FileName { get; }
    public long SizeBytes { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanBeQuickie))]
    private bool _keepPermanently;

    [ObservableProperty]
    private bool _isQuickie;

    public bool CanBeQuickie => !KeepPermanently && SizeBytes <= MaxQuickieBytes;

    public PendingUploadFile(string localPath, bool keepPermanently)
    {
        LocalPath = localPath;
        FileName = Path.GetFileName(localPath);
        SizeBytes = File.Exists(localPath) ? new FileInfo(localPath).Length : 0;
        _keepPermanently = keepPermanently;
        _isQuickie = !keepPermanently && SizeBytes <= MaxQuickieBytes;
    }

    partial void OnKeepPermanentlyChanged(bool value)
    {
        if (value)
        {
            IsQuickie = false;
        }
    }

    public string FormattedSize
    {
        get
        {
            if (SizeBytes < 1024) return $"{SizeBytes} B";
            if (SizeBytes < 1024 * 1024) return $"{SizeBytes / 1024.0:F1} KB";
            return $"{SizeBytes / (1024.0 * 1024.0):F1} MB";
        }
    }
}
