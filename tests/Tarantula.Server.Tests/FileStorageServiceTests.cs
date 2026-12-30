using System.Text;
using Microsoft.AspNetCore.Http;
using Models;
using Services;
using Xunit;

namespace Tarantula.Server.Tests;

[Collection("ServerConfig")]
public class FileStorageServiceTests : IDisposable
{
    private readonly string _rootDir;
    private readonly string _tempDir;
    private readonly string _permanentDir;

    public FileStorageServiceTests()
    {
        _rootDir = Path.Combine(Path.GetTempPath(), $"tarantula-storage-tests-{Guid.NewGuid():N}");
        _tempDir = Path.Combine(_rootDir, "temp");
        _permanentDir = Path.Combine(_rootDir, "perm");
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_rootDir))
                Directory.Delete(_rootDir, recursive: true);
        }
        catch
        {
            // Ignore cleanup errors on temp test directory.
        }
    }

    private static IFormFile CreateFormFile(string fileName, string content)
    {
        var bytes = Encoding.UTF8.GetBytes(content);
        var stream = new MemoryStream(bytes);
        return new FormFile(stream, 0, bytes.Length, "file", fileName);
    }

    [Theory]
    [InlineData("../../etc/passwd", "passwd")]
    [InlineData(@"..\..\Windows\system.ini", "system.ini")]
    [InlineData("permanent-index.json", "permanent-index_upload.json")]
    [InlineData("PERMANENT-INDEX.JSON", "permanent-index_upload.json")]
    public void SanitizeFileName_StripsTraversalAndProtectsIndexFile(string input, string expected)
    {
        Assert.Equal(expected, FileStorageService.SanitizeFileName(input));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(".")]
    [InlineData("..")]
    public void SanitizeFileName_GeneratesSafeFallbackForInvalidNames(string input)
    {
        var sanitized = FileStorageService.SanitizeFileName(input);
        Assert.StartsWith("file_", sanitized);
        Assert.DoesNotContain('/', sanitized);
        Assert.DoesNotContain('\\', sanitized);
    }

    [Fact]
    public async Task SaveFileAsync_PersistsPermanentIndexWithUploadedAtAcrossRestarts()
    {
        var storage = new FileStorageService(_tempDir, _permanentDir);
        var saved = await storage.SaveFileAsync(
            CreateFormFile("notes.txt", "hello permanent"),
            isPermanent: true,
            isQuickie: false,
            senderNickname: "Desktop");

        var reloaded = new FileStorageService(_tempDir, _permanentDir);
        var (items, total) = reloaded.GetPaged(1, 10);

        Assert.Equal(1, total);
        Assert.Equal(saved.Id, items[0].Id);
        Assert.Equal("notes.txt", items[0].FileName);
        Assert.Equal(saved.UploadedAt, items[0].UploadedAt);
    }

    [Fact]
    public void Constructor_CleansStaleTempFilesOnStartup()
    {
        Directory.CreateDirectory(_tempDir);
        var staleFile = Path.Combine(_tempDir, "stale.bin");
        File.WriteAllText(staleFile, "old data");

        _ = new FileStorageService(_tempDir, _permanentDir);

        Assert.False(File.Exists(staleFile));
    }

    [Fact]
    public async Task SaveFileAsync_ConcurrentSameFilenameUploads_DoNotCorruptRegistry()
    {
        var storage = new FileStorageService(_tempDir, _permanentDir);

        var tasks = Enumerable.Range(0, 5)
            .Select(i => storage.SaveFileAsync(
                CreateFormFile("shared.txt", $"payload-{i}"),
                isPermanent: false,
                isQuickie: true,
                senderNickname: $"User-{i}"))
            .ToArray();

        await Task.WhenAll(tasks);

        var (items, total) = storage.GetPaged(1, 10);
        Assert.Equal(1, total);
        Assert.Equal("shared.txt", items[0].FileName);

        var read = storage.OpenRead(items[0].Id);
        Assert.NotNull(read);
        read.Value.Stream.Dispose();
    }

    [Fact]
    public async Task EvictLruTempFiles_RemovesOldestTempFilesAndKeepsPermanentFiles()
    {
        var originalLimit = ServerConfig.MAX_TEMP_STORAGE_BYTES;
        try
        {
            ServerConfig.MAX_TEMP_STORAGE_BYTES = 10;
            var storage = new FileStorageService(_tempDir, _permanentDir);

            await storage.SaveFileAsync(CreateFormFile("a.txt", "12345678"), isPermanent: false, isQuickie: false, senderNickname: "A");
            await Task.Delay(15);
            await storage.SaveFileAsync(CreateFormFile("b.txt", "12345678"), isPermanent: false, isQuickie: false, senderNickname: "A");
            await storage.SaveFileAsync(CreateFormFile("keep.txt", "123456789012345"), isPermanent: true, isQuickie: false, senderNickname: "A");

            var evicted = storage.EvictLruTempFiles();
            Assert.Equal(1, evicted);

            var (items, _) = storage.GetPaged(1, 10);
            Assert.DoesNotContain(items, f => f.FileName == "a.txt");
            Assert.Contains(items, f => f.FileName == "b.txt");
            Assert.Contains(items, f => f.FileName == "keep.txt");
        }
        finally
        {
            ServerConfig.MAX_TEMP_STORAGE_BYTES = originalLimit;
        }
    }
}
