using Models;
using Services;
using Xunit;

namespace Tarantula.Server.Tests;

public class UpdateAndConfigTests
{
    [Theory]
    [InlineData("0.1.0", "v0.2.0", true)]
    [InlineData("0.1.0", "v1.0.0", true)]
    [InlineData("0.2.0", "v0.2.0", false)]
    [InlineData("0.2.0", "v0.1.9", false)]
    [InlineData("1.0.0-beta.1", "v1.0.1", true)]
    public void IsNewerVersion_ComparesSemverTags(string current, string latest, bool expected)
    {
        Assert.Equal(expected, UpdateService.IsNewerVersion(current, latest));
    }

    [Fact]
    public void LoadOrCreate_WritesAndReadsConfigFile()
    {
        var tempFile = Path.Combine(Path.GetTempPath(), $"tarantula-test-{Guid.NewGuid():N}.json");
        var originalLimit = ServerConfig.CLIPBOARD_HISTORY_LIMIT;
        var originalListen = ServerConfig.LISTEN_URL;

        try
        {
            var created = ServerConfig.LoadOrCreate(tempFile);
            Assert.True(File.Exists(tempFile));
            Assert.Equal("http://0.0.0.0:5168", created.ListenUrl);

            File.WriteAllText(tempFile, """{"ListenUrl":"http://0.0.0.0:6000","ClipboardHistoryLimit":42}""");
            var loaded = ServerConfig.LoadOrCreate(tempFile);
            Assert.Equal("http://0.0.0.0:6000", loaded.ListenUrl);
            Assert.Equal(42, ServerConfig.CLIPBOARD_HISTORY_LIMIT);
        }
        finally
        {
            ServerConfig.CLIPBOARD_HISTORY_LIMIT = originalLimit;
            ServerConfig.LISTEN_URL = originalListen;
            if (File.Exists(tempFile)) File.Delete(tempFile);
        }
    }
}
