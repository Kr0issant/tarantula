using System.Text.Json;
using client.Models;
using client.Services;
using Xunit;

namespace Tarantula.Core.Tests;

public class CoreUnitTests
{
    [Theory]
    [InlineData("http://127.0.0.1:5168", null, null, "http://127.0.0.1:5168/tarantula")]
    [InlineData("http://127.0.0.1:5168/", null, null, "http://127.0.0.1:5168/tarantula")]
    [InlineData("http://127.0.0.1:5168/tarantula", "abc", "My PC", "http://127.0.0.1:5168/tarantula?deviceId=abc&deviceNickname=My%20PC")]
    public void BuildHubUrl_NormalizesPathAndQueryParams(string raw, string? id, string? nick, string expected)
    {
        Assert.Equal(expected, SignalRService.BuildHubUrl(raw, id, nick));
    }

    [Theory]
    [InlineData("http://127.0.0.1:5168", "http://127.0.0.1:5168")]
    [InlineData("http://127.0.0.1:5168/tarantula", "http://127.0.0.1:5168")]
    [InlineData("https://example.com/clip/tarantula/", "https://example.com/clip")]
    public void FileTransferService_GetBaseUrl_PreservesPathPrefixAndStripsHubSegment(string input, string expected)
    {
        Assert.Equal(expected, FileTransferService.GetBaseUrl(input));
    }

    [Theory]
    [InlineData("../../secret.txt", "secret.txt")]
    [InlineData(@"..\..\secret.txt", "secret.txt")]
    public void FileTransferService_SanitizeFileName_StripsTraversal(string input, string expected)
    {
        Assert.Equal(expected, FileTransferService.SanitizeFileName(input));
    }

    [Fact]
    public void ServerDeviceInfo_DeserializesServerPayload()
    {
        const string json = """
            {"deviceId":"dev-123","nickname":"Workstation","isConnected":true,"lastActive":"2026-12-30T10:00:00Z"}
            """;

        var dto = JsonSerializer.Deserialize<ServerDeviceInfo>(
            json,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        Assert.NotNull(dto);
        Assert.Equal("dev-123", dto.DeviceId);
        Assert.Equal("Workstation", dto.Nickname);
        Assert.True(dto.IsConnected);
    }

    [Fact]
    public void TransferItem_CancelAndDispose_AreIdempotent()
    {
        var item = new TransferItem("sample.bin", TransferDirection.Download, 1024);
        item.Cancel();
        Assert.True(item.CancellationSource.IsCancellationRequested);

        item.DisposeCancellationSource();
        item.DisposeCancellationSource();
        item.Cancel();
    }

    [Theory]
    [InlineData(512, "512 B")]
    [InlineData(2048, "2.0 KB")]
    [InlineData(5 * 1024 * 1024, "5.0 MB")]
    [InlineData(2L * 1024 * 1024 * 1024, "2.00 GB")]
    public void FormatBytes_UsesAppropriateUnit(long bytes, string expected)
    {
        Assert.Equal(expected, TransferItem.FormatBytes(bytes));
    }

    [Fact]
    public void PendingUploadFile_DisablesQuickieWhenMarkedPermanent()
    {
        var tempFile = Path.Combine(Path.GetTempPath(), $"tarantula-unit-{Guid.NewGuid():N}.txt");
        try
        {
            File.WriteAllText(tempFile, "hello");
            var staged = new PendingUploadFile(tempFile, keepPermanently: false);

            Assert.True(staged.CanBeQuickie);
            Assert.True(staged.IsQuickie);

            staged.KeepPermanently = true;
            Assert.False(staged.CanBeQuickie);
            Assert.False(staged.IsQuickie);
        }
        finally
        {
            if (File.Exists(tempFile)) File.Delete(tempFile);
        }
    }
}
