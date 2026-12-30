using System.Formats.Tar;
using System.IO.Compression;
using System.Net.Http.Headers;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using Models;

namespace Services;

public record UpdateCheckResult(
    string CurrentVersion,
    string? LatestVersion,
    bool IsUpdateAvailable,
    string? ReleaseUrl,
    string? AssetDownloadUrl,
    string? AssetName,
    string? ChecksumsUrl = null);

public class UpdateService
{
    private readonly HttpClient _http;
    private readonly ILogger<UpdateService>? _logger;

    public UpdateCheckResult? LastCheckResult { get; private set; }

    public UpdateService(ILogger<UpdateService>? logger = null, HttpClient? httpClient = null)
    {
        _logger = logger;
        _http = httpClient ?? new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        if (!_http.DefaultRequestHeaders.UserAgent.Any())
        {
            _http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("Tarantula-Server", GetCurrentVersion()));
        }
    }

    public static string GetCurrentVersion()
    {
        var asm = Assembly.GetExecutingAssembly();
        var infoVersion = asm.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (!string.IsNullOrWhiteSpace(infoVersion))
        {
            // Strip git commit metadata (+sha) if present.
            var plusIdx = infoVersion.IndexOf('+');
            return plusIdx >= 0 ? infoVersion[..plusIdx] : infoVersion;
        }

        return asm.GetName().Version?.ToString(3) ?? "0.1.0";
    }

    public static bool IsNewerVersion(string currentVersion, string latestTag)
    {
        var currentTrimmed = currentVersion.TrimStart('v', 'V');
        var latestTrimmed = latestTag.TrimStart('v', 'V');

        var currentParts = currentTrimmed.Split('-', 2);
        var latestParts = latestTrimmed.Split('-', 2);
        var cleanCurrent = currentParts[0];
        var cleanLatest = latestParts[0];

        if (Version.TryParse(cleanCurrent, out var cur) && Version.TryParse(cleanLatest, out var lat))
        {
            if (lat != cur)
                return lat > cur;

            var currentIsPrerelease = currentParts.Length > 1;
            var latestIsPrerelease = latestParts.Length > 1;
            return currentIsPrerelease && !latestIsPrerelease;
        }

        return !string.Equals(cleanCurrent, cleanLatest, StringComparison.OrdinalIgnoreCase);
    }

    public static string? ParseExpectedSha256(string checksumsContent, string assetName)
    {
        foreach (var rawLine in checksumsContent.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var line = rawLine.Trim();
            if (string.IsNullOrEmpty(line))
                continue;

            var parts = line.Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 2)
                continue;

            var fileName = Path.GetFileName(parts[^1].TrimStart('*'));
            if (string.Equals(fileName, assetName, StringComparison.OrdinalIgnoreCase))
            {
                return parts[0].ToLowerInvariant();
            }
        }

        return null;
    }

    public static string GetExpectedAssetName()
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            return "tarantula-server-win-x64.exe";

        var arch = RuntimeInformation.ProcessArchitecture == Architecture.Arm64 ? "arm64" : "x64";
        return $"tarantula-server-linux-{arch}.tar.gz";
    }

    public async Task<UpdateCheckResult> CheckForUpdateAsync(CancellationToken ct = default)
    {
        var current = GetCurrentVersion();
        var url = $"https://api.github.com/repos/{ServerConfig.GITHUB_REPO}/releases/latest";

        try
        {
            using var response = await _http.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode)
            {
                _logger?.LogWarning("Update check returned HTTP {StatusCode}.", (int)response.StatusCode);
                return LastCheckResult = new UpdateCheckResult(current, null, false, null, null, null);
            }

            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            var root = doc.RootElement;

            var tagName = root.TryGetProperty("tag_name", out var tagProp) ? tagProp.GetString() : null;
            var htmlUrl = root.TryGetProperty("html_url", out var htmlProp) ? htmlProp.GetString() : null;

            string? assetUrl = null;
            string? assetName = null;
            string? checksumsUrl = null;
            var expectedAsset = GetExpectedAssetName();

            if (root.TryGetProperty("assets", out var assetsProp) && assetsProp.ValueKind == JsonValueKind.Array)
            {
                foreach (var asset in assetsProp.EnumerateArray())
                {
                    var name = asset.TryGetProperty("name", out var n) ? n.GetString() : null;
                    var downloadUrl = asset.TryGetProperty("browser_download_url", out var dl) ? dl.GetString() : null;

                    if (string.Equals(name, expectedAsset, StringComparison.OrdinalIgnoreCase))
                    {
                        assetName = name;
                        assetUrl = downloadUrl;
                    }
                    else if (string.Equals(name, "SHA256SUMS.txt", StringComparison.OrdinalIgnoreCase))
                    {
                        checksumsUrl = downloadUrl;
                    }
                }
            }

            var isNewer = !string.IsNullOrWhiteSpace(tagName) && IsNewerVersion(current, tagName);
            LastCheckResult = new UpdateCheckResult(current, tagName, isNewer, htmlUrl, assetUrl, assetName, checksumsUrl);
            return LastCheckResult;
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Failed to check for updates.");
            return LastCheckResult = new UpdateCheckResult(current, null, false, null, null, null);
        }
    }

    public async Task<bool> ApplyUpdateAsync(UpdateCheckResult update, CancellationToken ct = default)
    {
        if (!update.IsUpdateAvailable || string.IsNullOrWhiteSpace(update.AssetDownloadUrl) || string.IsNullOrWhiteSpace(update.AssetName))
            return false;

        if (string.IsNullOrWhiteSpace(update.ChecksumsUrl))
        {
            _logger?.LogWarning("Release {Version} does not provide SHA256SUMS.txt; skipping automatic binary replacement.", update.LatestVersion);
            return false;
        }

        var currentExe = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(currentExe) || Path.GetFileNameWithoutExtension(currentExe).Equals("dotnet", StringComparison.OrdinalIgnoreCase))
        {
            _logger?.LogWarning("Self-update is only supported when running the published binary (not via 'dotnet run').");
            return false;
        }

        var exeDir = Path.GetDirectoryName(currentExe)!;
        var tempDownload = Path.Combine(Path.GetTempPath(), $"tarantula-update-{Guid.NewGuid():N}");
        var stagedExe = Path.Combine(exeDir, $".{Path.GetFileName(currentExe)}.new");

        try
        {
            using var downloadClient = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
            downloadClient.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("Tarantula-Server", update.CurrentVersion));

            var checksumsContent = await downloadClient.GetStringAsync(update.ChecksumsUrl, ct);
            var expectedHash = ParseExpectedSha256(checksumsContent, update.AssetName);
            if (string.IsNullOrWhiteSpace(expectedHash))
            {
                _logger?.LogError("SHA256SUMS.txt did not contain an entry for {AssetName}.", update.AssetName);
                return false;
            }

            await using (var remote = await downloadClient.GetStreamAsync(update.AssetDownloadUrl, ct))
            await using (var local = File.Create(tempDownload))
            {
                await remote.CopyToAsync(local, ct);
            }

            var actualHash = await ComputeSha256Async(tempDownload, ct);
            if (!string.Equals(actualHash, expectedHash, StringComparison.OrdinalIgnoreCase))
            {
                _logger?.LogError(
                    "SHA-256 mismatch for {AssetName}. Expected {Expected}, got {Actual}.",
                    update.AssetName,
                    expectedHash,
                    actualHash);
                return false;
            }

            if (update.AssetName.EndsWith(".tar.gz", StringComparison.OrdinalIgnoreCase))
            {
                await ExtractBinaryFromTarGzAsync(tempDownload, stagedExe, ct);
            }
            else
            {
                File.Move(tempDownload, stagedExe, overwrite: true);
            }

            if (!OperatingSystem.IsWindows())
            {
                File.SetUnixFileMode(
                    stagedExe,
                    UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute |
                    UnixFileMode.GroupRead | UnixFileMode.GroupExecute |
                    UnixFileMode.OtherRead | UnixFileMode.OtherExecute);
                File.Move(stagedExe, currentExe, overwrite: true);
            }
            else
            {
                var backupExe = currentExe + ".old";
                if (File.Exists(backupExe)) File.Delete(backupExe);
                File.Move(currentExe, backupExe);
                try
                {
                    File.Move(stagedExe, currentExe);
                }
                catch
                {
                    if (!File.Exists(currentExe) && File.Exists(backupExe))
                    {
                        File.Move(backupExe, currentExe);
                    }
                    throw;
                }
            }

            _logger?.LogInformation("Updated server binary to {Version}.", update.LatestVersion);
            return true;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed to apply update {Version}.", update.LatestVersion);
            return false;
        }
        finally
        {
            try { if (File.Exists(tempDownload)) File.Delete(tempDownload); } catch { }
            try { if (File.Exists(stagedExe)) File.Delete(stagedExe); } catch { }
        }
    }

    public static async Task<string> ComputeSha256Async(string filePath, CancellationToken ct = default)
    {
        await using var stream = File.OpenRead(filePath);
        var hash = await SHA256.HashDataAsync(stream, ct);
        return Convert.ToHexStringLower(hash);
    }

    private static async Task ExtractBinaryFromTarGzAsync(string tarGzPath, string destinationPath, CancellationToken ct)
    {
        await using var fs = File.OpenRead(tarGzPath);
        await using var gz = new GZipStream(fs, CompressionMode.Decompress);
        await using var tar = new TarReader(gz);

        while (await tar.GetNextEntryAsync(copyData: false, ct) is { } entry)
        {
            if (entry.EntryType == TarEntryType.RegularFile && entry.DataStream is not null)
            {
                var fileName = Path.GetFileName(entry.Name);
                if (fileName is "server" or "tarantula-server")
                {
                    await using var dst = File.Create(destinationPath);
                    await entry.DataStream.CopyToAsync(dst, ct);
                    return;
                }
            }
        }

        throw new InvalidOperationException("Release archive did not contain the server binary.");
    }
}

public class UpdateCheckBackgroundService : BackgroundService
{
    private readonly UpdateService _updateService;
    private readonly IHostApplicationLifetime _lifetime;
    private readonly ILogger<UpdateCheckBackgroundService> _logger;

    public UpdateCheckBackgroundService(
        UpdateService updateService,
        IHostApplicationLifetime lifetime,
        ILogger<UpdateCheckBackgroundService> logger)
    {
        _updateService = updateService;
        _lifetime = lifetime;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!ServerConfig.CHECK_FOR_UPDATES)
            return;

        await RunCheckSafeAsync(stoppingToken);

        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(ServerConfig.UPDATE_CHECK_INTERVAL_MINUTES));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await RunCheckSafeAsync(stoppingToken);
        }
    }

    private async Task RunCheckSafeAsync(CancellationToken ct)
    {
        try
        {
            await RunCheckAsync(ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Background update check failed.");
        }
    }

    private async Task RunCheckAsync(CancellationToken ct)
    {
        var result = await _updateService.CheckForUpdateAsync(ct);
        if (!result.IsUpdateAvailable)
            return;

        _logger.LogInformation(
            "New Tarantula Server version available: {Latest} (current: {Current}). {Url}",
            result.LatestVersion,
            result.CurrentVersion,
            result.ReleaseUrl);

        if (ServerConfig.AUTO_UPDATE)
        {
            _logger.LogInformation("AutoUpdate is enabled. Downloading {Latest}...", result.LatestVersion);
            if (await _updateService.ApplyUpdateAsync(result, ct))
            {
                _logger.LogInformation("Restarting server to load {Latest}...", result.LatestVersion);
                _lifetime.StopApplication();
            }
        }
    }
}
