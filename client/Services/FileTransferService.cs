using client.Models;

namespace client.Services;

/// <summary>
/// Handles HTTP upload/download for Zone A and Zone B files.
/// </summary>
public class FileTransferService
{
    public Task<FileMetadata> UploadFileAsync(string localPath, bool keepPermanently, CancellationToken ct = default)
    {
        // TODO: Implement HTTP multipart/stream upload to server.
        throw new NotImplementedException("HTTP file upload not yet implemented on server.");
    }

    public Task DownloadFileAsync(FileMetadata file, string destinationFolder, IProgress<double>? progress = null, CancellationToken ct = default)
    {
        // TODO: Implement HTTP file download from server.
        throw new NotImplementedException("HTTP file download not yet implemented on server.");
    }
}
