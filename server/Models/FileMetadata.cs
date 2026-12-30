using System.Text.Json.Serialization;

namespace Models;

public class FileMetadata
{
    public string Id { get; }
    public string FileName { get; private set; }
    public long SizeBytes { get; }
    public string SenderNickname { get; }
    public bool IsPermanent { get; }
    public bool IsQuickie { get; }
    public DateTime UploadedAt { get; }
    public DateTime LastAccessedAt { get; private set; }

    [JsonIgnore]
    public string StoragePath { get; }

    public FileMetadata(
        string id,
        string fileName,
        long sizeBytes,
        string senderNickname,
        bool isPermanent,
        bool isQuickie,
        string storagePath,
        DateTime? uploadedAt = null)
    {
        Id = id;
        FileName = fileName;
        SizeBytes = sizeBytes;
        SenderNickname = senderNickname;
        IsPermanent = isPermanent;
        IsQuickie = !isPermanent && isQuickie && sizeBytes <= ServerConfig.MAX_QUICKIE_BYTES;
        UploadedAt = uploadedAt ?? DateTime.UtcNow;
        LastAccessedAt = UploadedAt;
        StoragePath = storagePath;
    }

    public void Touch()
    {
        LastAccessedAt = DateTime.UtcNow;
    }

    public void ChangeFileName(string newFileName)
    {
        if (!string.IsNullOrWhiteSpace(newFileName))
        {
            FileName = newFileName;
        }
    }
}
