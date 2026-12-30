using Models;
using Services;
using Xunit;

namespace Tarantula.Server.Tests;

[Collection("ServerConfig")]
public class ClipboardHistoryServiceTests
{
    [Fact]
    public void AddEntry_EnforcesHistoryLimit_InFifoOrder()
    {
        var originalLimit = ServerConfig.CLIPBOARD_HISTORY_LIMIT;
        try
        {
            ServerConfig.CLIPBOARD_HISTORY_LIMIT = 3;
            var service = new ClipboardHistoryService();

            service.AddEntry("A", "one");
            service.AddEntry("A", "two");
            service.AddEntry("A", "three");
            service.AddEntry("A", "four");

            var entries = service.GetAllEntries();
            Assert.Equal(3, entries.Count);
            Assert.Equal(["two", "three", "four"], entries.Select(e => e.Text).ToArray());
        }
        finally
        {
            ServerConfig.CLIPBOARD_HISTORY_LIMIT = originalLimit;
        }
    }
}
