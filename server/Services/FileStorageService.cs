using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Models;

namespace Services;

public class FileStorageService
{
    private const string PermanentIndexFileName = "permanent-index.json";
    private static readonly JsonSerializerOptions IndexJsonOptions = new() { WriteIndented = true };

    private readonly ConcurrentDictionary<string, FileMetadata> _files = new();
    private readonly string _tempDir;
    private readonly string _permanentDir;
    private readonly string _permanentIndexPath;
    private readonly Lock _indexLock = new();
    private readonly SemaphoreSlim _writeLock = new(1, 1);

    [ActivatorUtilitiesConstructor]
    public FileStorageService() : this(null, null)
    {
    }

    public FileStorageService(string? tempDir, string? permanentDir)
    {
        _tempDir = Path.GetFullPath(string.IsNullOrWhiteSpace(tempDir)
            ? Path.Combine(Path.GetTempPath(), "tarantula")
            : tempDir);
        _permanentDir = Path.GetFullPath(string.IsNullOrWhiteSpace(permanentDir)
            ? ServerConfig.PERMANENT_STORAGE_PATH
            : permanentDir);
        _permanentIndexPath = Path.Combine(_permanentDir, PermanentIndexFileName);

        Directory.CreateDirectory(_tempDir);
        Directory.CreateDirectory(_permanentDir);
        CleanStaleTempFiles();
        LoadPermanentIndex();
    }

    public static string SanitizeFileName(string? rawFileName)
    {
        var normalized = (rawFileName ?? string.Empty).Replace('\\', '/');
        var fileName = Path.GetFileName(normalized).Trim();

        if (string.IsNullOrWhiteSpace(fileName) || fileName is "." or "..")
        {
            return $"file_{Guid.NewGuid():N}";
        }

        var invalidChars = Path.GetInvalidFileNameChars();
        if (fileName.IndexOfAny(invalidChars) >= 0)
        {
            fileName = string.Concat(fileName.Select(c => invalidChars.Contains(c) ? '_' : c));
        }

        if (string.IsNullOrWhiteSpace(fileName) || fileName is "." or "..")
        {
            return $"file_{Guid.NewGuid():N}";
        }

        if (string.Equals(fileName, PermanentIndexFileName, StringComparison.OrdinalIgnoreCase))
        {
            fileName = "permanent-index_upload.json";
        }

        return fileName;
    }

    public async Task<FileMetadata> SaveFileAsync(
        IFormFile file,
        bool isPermanent,
        bool isQuickie,
        string senderNickname,
        CancellationToken ct = default)
    {
        var safeFileName = SanitizeFileName(file.FileName);
        var id = Guid.NewGuid().ToString();
        var targetDir = isPermanent ? _permanentDir : _tempDir;
        var storagePath = Path.GetFullPath(Path.Combine(targetDir, safeFileName));
        var expectedPrefix = targetDir.EndsWith(Path.DirectorySeparatorChar)
            ? targetDir
            : targetDir + Path.DirectorySeparatorChar;

        if (!storagePath.StartsWith(expectedPrefix, StringComparison.OrdinalIgnoreCase))
        {
            throw new IOException($"Invalid file path for '{safeFileName}'.");
        }

        var partPath = Path.Combine(targetDir, $".{id}.part");

        try
        {
            await using (var stream = new FileStream(partPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                await file.CopyToAsync(stream, ct);
            }

            await _writeLock.WaitAsync(ct);
            try
            {
                var existing = _files.Values.FirstOrDefault(f =>
                    string.Equals(f.FileName, safeFileName, StringComparison.OrdinalIgnoreCase));
                if (existing is not null)
                {
                    if (!DeleteFile(existing.Id))
                    {
                        throw new IOException($"File '{safeFileName}' is currently in use and cannot be replaced.");
                    }
                }

                File.Move(partPath, storagePath, overwrite: true);

                var metadata = new FileMetadata(
                    id,
                    safeFileName,
                    file.Length,
                    string.IsNullOrWhiteSpace(senderNickname) ? "Guest" : senderNickname,
                    isPermanent,
                    isQuickie,
                    storagePath);

                _files[id] = metadata;
                if (isPermanent)
                {
                    SavePermanentIndex();
                }

                return metadata;
            }
            finally
            {
                _writeLock.Release();
            }
        }
        catch
        {
            try
            {
                if (File.Exists(partPath))
                    File.Delete(partPath);
            }
            catch
            {
                // Ignore cleanup failure for staging file.
            }
            throw;
        }
    }

    public (FileStream Stream, FileMetadata Metadata)? OpenRead(string id)
    {
        if (!_files.TryGetValue(id, out var metadata) || !File.Exists(metadata.StoragePath))
        {
            return null;
        }

        try
        {
            metadata.Touch();
            var stream = new FileStream(metadata.StoragePath, FileMode.Open, FileAccess.Read, FileShare.Read);
            return (stream, metadata);
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return null;
        }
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
        if (!_files.TryGetValue(id, out var metadata))
            return false;

        try
        {
            if (File.Exists(metadata.StoragePath))
            {
                File.Delete(metadata.StoragePath);
            }
        }
        catch (IOException)
        {
            return false;
        }

        _files.TryRemove(id, out _);
        if (metadata.IsPermanent)
        {
            SavePermanentIndex();
        }

        return true;
    }

    private void CleanStaleTempFiles()
    {
        try
        {
            foreach (var file in Directory.EnumerateFiles(_tempDir))
            {
                try { File.Delete(file); } catch { /* ignore locked files */ }
            }
        }
        catch
        {
            // Ignore temp directory enumeration errors on startup.
        }
    }

    private void LoadPermanentIndex()
    {
        if (!File.Exists(_permanentIndexPath))
            return;

        try
        {
            var json = File.ReadAllText(_permanentIndexPath);
            var entries = JsonSerializer.Deserialize<List<PermanentIndexEntry>>(json);
            if (entries is null)
                return;

            foreach (var entry in entries)
            {
                if (!File.Exists(entry.StoragePath))
                    continue;

                var metadata = new FileMetadata(
                    entry.Id,
                    entry.FileName,
                    entry.SizeBytes,
                    entry.SenderNickname,
                    isPermanent: true,
                    isQuickie: false,
                    entry.StoragePath,
                    entry.UploadedAt == default ? null : entry.UploadedAt);

                _files[entry.Id] = metadata;
            }
        }
        catch
        {
            // Ignore corrupt index on startup
        }
    }

    private void SavePermanentIndex()
    {
        lock (_indexLock)
        {
            var entries = _files.Values
                .Where(f => f.IsPermanent)
                .Select(f => new PermanentIndexEntry(
                    f.Id,
                    f.FileName,
                    f.SizeBytes,
                    f.SenderNickname,
                    f.StoragePath,
                    f.UploadedAt))
                .ToList();

            var json = JsonSerializer.Serialize(entries, IndexJsonOptions);
            var tempIndexPath = _permanentIndexPath + ".tmp";
            File.WriteAllText(tempIndexPath, json);
            File.Move(tempIndexPath, _permanentIndexPath, overwrite: true);
        }
    }

    private sealed record PermanentIndexEntry(
        string Id,
        string FileName,
        long SizeBytes,
        string SenderNickname,
        string StoragePath,
        DateTime UploadedAt = default);
}
