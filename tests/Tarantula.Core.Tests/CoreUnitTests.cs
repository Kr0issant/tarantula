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
