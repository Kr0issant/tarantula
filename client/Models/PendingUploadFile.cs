using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;

namespace client.Models;

public partial class PendingUploadFile : ObservableObject
{
    public string LocalPath { get; }
    public string FileName { get; }
    public long SizeBytes { get; }

    [ObservableProperty]
    private bool _keepPermanently;

    public PendingUploadFile(string localPath, bool keepPermanently)
    {
        LocalPath = localPath;
        FileName = Path.GetFileName(localPath);
        SizeBytes = File.Exists(localPath) ? new FileInfo(localPath).Length : 0;
        _keepPermanently = keepPermanently;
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
