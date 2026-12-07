using System.Collections.Concurrent;
using Models;

namespace Services;

public class FileStorageService
{
    private readonly ConcurrentDictionary<string, FileMetadata> _files = new();
    private readonly string _tempDir;
    private readonly string _permanentDir;

    public FileStorageService()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "tarantula");
        _permanentDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "Downloads",
            "tarantula");

        Directory.CreateDirectory(_tempDir);
        Directory.CreateDirectory(_permanentDir);
    }

    public async Task<FileMetadata> SaveFileAsync(
        IFormFile file,
        bool isPermanent,
        bool isQuickie,
        string senderNickname,
        CancellationToken ct = default)
    {
        var safeFileName = Path.GetFileName(file.FileName);
        if (string.IsNullOrWhiteSpace(safeFileName))
        {
            safeFileName = $"file_{Guid.NewGuid():N}";
        }

        // Replace existing entry with the same filename if one exists
        var existing = _files.Values.FirstOrDefault(f =>
            string.Equals(f.FileName, safeFileName, StringComparison.OrdinalIgnoreCase));
        if (existing is not null)
        {
            DeleteFile(existing.Id);
        }

        var id = Guid.NewGuid().ToString();
        var targetDir = isPermanent ? _permanentDir : _tempDir;
        var storagePath = Path.Combine(targetDir, safeFileName);

        await using (var stream = new FileStream(storagePath, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            await file.CopyToAsync(stream, ct);
        }

        var metadata = new FileMetadata(
            id,
            safeFileName,
            file.Length,
            string.IsNullOrWhiteSpace(senderNickname) ? "Guest" : senderNickname,
            isPermanent,
            isQuickie,
            storagePath);

        _files[id] = metadata;
        return metadata;
    }

    public (FileStream Stream, FileMetadata Metadata)? OpenRead(string id)
    {
        if (!_files.TryGetValue(id, out var metadata) || !File.Exists(metadata.StoragePath))
        {
            return null;
        }

        metadata.Touch();
        var stream = new FileStream(metadata.StoragePath, FileMode.Open, FileAccess.Read, FileShare.Read);
        return (stream, metadata);
    }

    public (List<FileMetadata> Items, int TotalCount) GetPaged(int page, int pageSize)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var ordered = _files.Values
            .OrderByDescending(f => f.UploadedAt)
            .ToList();

        var items = ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return (items, ordered.Count);
    }

    public int EvictLruTempFiles()
    {
        var tempFiles = _files.Values
            .Where(f => !f.IsPermanent)
            .OrderBy(f => f.LastAccessedAt)
            .ToList();

        long totalBytes = tempFiles.Sum(f => f.SizeBytes);
        var removed = 0;

        foreach (var file in tempFiles)
        {
            if (totalBytes <= ServerConfig.MAX_TEMP_STORAGE_BYTES)
                break;

            if (DeleteFile(file.Id))
            {
                totalBytes -= file.SizeBytes;
                removed++;
            }
        }

        return removed;
    }

    private bool DeleteFile(string id)
    {
        if (!_files.TryRemove(id, out var metadata))
            return false;

        if (File.Exists(metadata.StoragePath))
        {
            File.Delete(metadata.StoragePath);
        }
        return true;
    }
}
