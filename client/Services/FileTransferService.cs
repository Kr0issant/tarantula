using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace client.Services;

public record PagedFilesResponse(int Page, int PageSize, int TotalCount, List<ServerFileMetadata> Items);

/// <summary>
/// Handles HTTP upload/download for files via /tarantula/files.
/// </summary>
public class FileTransferService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly HttpClient _http = new();

    private static string GetBaseUrl(string hubUrl)
    {
        var uri = new Uri(hubUrl);
        return uri.GetLeftPart(UriPartial.Authority);
    }

    public async Task<ServerFileMetadata?> UploadFileAsync(
        string hubUrl,
        string localPath,
        bool isPermanent,
        bool isQuickie,
        string senderNickname,
        CancellationToken ct = default)
    {
        var baseUrl = GetBaseUrl(hubUrl);
        using var form = new MultipartFormDataContent();

        await using var fileStream = File.OpenRead(localPath);
        using var streamContent = new StreamContent(fileStream);
        streamContent.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");

        form.Add(streamContent, "file", Path.GetFileName(localPath));
        form.Add(new StringContent(isPermanent.ToString().ToLowerInvariant()), "isPermanent");
        form.Add(new StringContent(isQuickie.ToString().ToLowerInvariant()), "isQuickie");
        form.Add(new StringContent(senderNickname), "senderNickname");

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
        CancellationToken ct = default)
    {
        Directory.CreateDirectory(destinationFolder);
        var destinationPath = Path.Combine(destinationFolder, fileName);

        var baseUrl = GetBaseUrl(hubUrl);
        using var response = await _http.GetAsync($"{baseUrl}/tarantula/files/{fileId}", HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();

        await using var remoteStream = await response.Content.ReadAsStreamAsync(ct);
        await using var localStream = File.Create(destinationPath);
        await remoteStream.CopyToAsync(localStream, ct);

        return destinationPath;
    }
}
