using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace client.Services;

public record PagedFilesResponse(int Page, int PageSize, int TotalCount, List<ServerFileMetadata> Items);

public readonly record struct TransferProgress(long BytesTransferred, long TotalBytes);

/// <summary>
/// Handles HTTP upload/download for files via /tarantula/files.
/// </summary>
public class FileTransferService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly HttpClient _http = new()
    {
        Timeout = Timeout.InfiniteTimeSpan
    };

    public static string GetBaseUrl(string hubUrl)
    {
        var trimmed = hubUrl.Trim().TrimEnd('/');
        if (trimmed.EndsWith("/tarantula", StringComparison.OrdinalIgnoreCase))
        {
            trimmed = trimmed[..^"/tarantula".Length].TrimEnd('/');
        }

        var uri = new Uri(trimmed, UriKind.Absolute);
        return uri.AbsoluteUri.TrimEnd('/');
    }

    public static string SanitizeFileName(string? rawFileName)
    {
        var normalized = (rawFileName ?? string.Empty).Replace('\\', '/');
        var fileName = Path.GetFileName(normalized).Trim();
        if (string.IsNullOrWhiteSpace(fileName) || fileName is "." or "..")
        {
            return $"download_{Guid.NewGuid():N}";
        }

        var invalidChars = Path.GetInvalidFileNameChars();
        if (fileName.IndexOfAny(invalidChars) >= 0)
        {
            fileName = string.Concat(fileName.Select(c => invalidChars.Contains(c) ? '_' : c));
        }

        return string.IsNullOrWhiteSpace(fileName) || fileName is "." or ".."
            ? $"download_{Guid.NewGuid():N}"
            : fileName;
    }

    public async Task<ServerFileMetadata?> UploadFileAsync(
        string hubUrl,
        string localPath,
        bool isPermanent,
        bool isQuickie,
        string senderNickname,
        IProgress<TransferProgress>? progress = null,
        CancellationToken ct = default,
        string? connectionId = null)
    {
        var baseUrl = GetBaseUrl(hubUrl);
        using var form = new MultipartFormDataContent();

        var fileInfo = new FileInfo(localPath);
        await using var fileStream = File.OpenRead(localPath);
        using var streamContent = new ProgressStreamContent(fileStream, fileInfo.Length, progress, ct);
        streamContent.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");

        form.Add(streamContent, "file", Path.GetFileName(localPath));
        form.Add(new StringContent(isPermanent.ToString().ToLowerInvariant()), "isPermanent");
        form.Add(new StringContent(isQuickie.ToString().ToLowerInvariant()), "isQuickie");
        form.Add(new StringContent(senderNickname), "senderNickname");
        if (!string.IsNullOrWhiteSpace(connectionId))
        {
            form.Add(new StringContent(connectionId), "connectionId");
        }

        using var response = await _http.PostAsync($"{baseUrl}/tarantula/files/", form, ct);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<ServerFileMetadata>(JsonOptions, ct);
    }

    public async Task<PagedFilesResponse?> GetFilesAsync(
        string hubUrl,
        int page = 1,
        int pageSize = 20,
        CancellationToken ct = default)
    {
        var baseUrl = GetBaseUrl(hubUrl);
        return await _http.GetFromJsonAsync<PagedFilesResponse>(
            $"{baseUrl}/tarantula/files/?page={page}&pageSize={pageSize}",
            JsonOptions,
            ct);
    }

    public async Task<string> DownloadFileAsync(
        string hubUrl,
        string fileId,
        string fileName,
        string destinationFolder,
        IProgress<TransferProgress>? progress = null,
        CancellationToken ct = default)
    {
        var fullDestDir = Path.GetFullPath(destinationFolder);
        Directory.CreateDirectory(fullDestDir);

        var safeFileName = SanitizeFileName(fileName);
        var destinationPath = Path.GetFullPath(Path.Combine(fullDestDir, safeFileName));
        var expectedPrefix = fullDestDir.EndsWith(Path.DirectorySeparatorChar)
            ? fullDestDir
            : fullDestDir + Path.DirectorySeparatorChar;
        if (!destinationPath.StartsWith(expectedPrefix, StringComparison.OrdinalIgnoreCase))
        {
            throw new IOException($"Invalid download filename '{fileName}'.");
        }

        var partPath = Path.Combine(fullDestDir, $".{Guid.NewGuid():N}.part");
        var baseUrl = GetBaseUrl(hubUrl);

        try
        {
            using var response = await _http.GetAsync(
                $"{baseUrl}/tarantula/files/{Uri.EscapeDataString(fileId)}",
                HttpCompletionOption.ResponseHeadersRead,
                ct);
            response.EnsureSuccessStatusCode();

            var totalBytes = response.Content.Headers.ContentLength ?? -1L;

            await using (var remoteStream = await response.Content.ReadAsStreamAsync(ct))
            await using (var localStream = File.Create(partPath))
            {
                var buffer = new byte[64 * 1024];
                long totalRead = 0;
                int bytesRead;

                while ((bytesRead = await remoteStream.ReadAsync(buffer, ct)) > 0)
                {
                    await localStream.WriteAsync(buffer.AsMemory(0, bytesRead), ct);
                    totalRead += bytesRead;
                    progress?.Report(new TransferProgress(totalRead, totalBytes));
                }
            }

            File.Move(partPath, destinationPath, overwrite: true);
            return destinationPath;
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
                // Ignore partial download cleanup failure.
            }
            throw;
        }
    }

    private sealed class ProgressStreamContent(
        Stream stream,
        long totalBytes,
        IProgress<TransferProgress>? progress,
        CancellationToken ct) : HttpContent
    {
        protected override async Task SerializeToStreamAsync(Stream target, TransportContext? context)
        {
            var buffer = new byte[64 * 1024];
            long totalSent = 0;
            int bytesRead;

            while ((bytesRead = await stream.ReadAsync(buffer, ct)) > 0)
            {
                await target.WriteAsync(buffer.AsMemory(0, bytesRead), ct);
                totalSent += bytesRead;
                progress?.Report(new TransferProgress(totalSent, totalBytes));
            }
        }

        protected override bool TryComputeLength(out long length)
        {
            length = totalBytes;
            return true;
        }
    }
}
