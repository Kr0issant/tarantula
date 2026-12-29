using System.Formats.Tar;
using System.IO.Compression;
using System.Net.Http.Headers;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;
using Models;

namespace Services;

public record UpdateCheckResult(
    string CurrentVersion,
    string? LatestVersion,
    bool IsUpdateAvailable,
    string? ReleaseUrl,
    string? AssetDownloadUrl,
    string? AssetName);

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
        var cleanCurrent = currentVersion.TrimStart('v', 'V').Split('-')[0];
        var cleanLatest = latestTag.TrimStart('v', 'V').Split('-')[0];

        if (Version.TryParse(cleanCurrent, out var cur) && Version.TryParse(cleanLatest, out var lat))
        {
            return lat > cur;
        }

        return !string.Equals(cleanCurrent, cleanLatest, StringComparison.OrdinalIgnoreCase);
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
            var expectedAsset = GetExpectedAssetName();

            if (root.TryGetProperty("assets", out var assetsProp) && assetsProp.ValueKind == JsonValueKind.Array)
            {
                foreach (var asset in assetsProp.EnumerateArray())
                {
                    var name = asset.TryGetProperty("name", out var n) ? n.GetString() : null;
                    if (string.Equals(name, expectedAsset, StringComparison.OrdinalIgnoreCase))
                    {
                        assetName = name;
                        assetUrl = asset.TryGetProperty("browser_download_url", out var dl) ? dl.GetString() : null;
                        break;
                    }
                }
            }

            var isNewer = !string.IsNullOrWhiteSpace(tagName) && IsNewerVersion(current, tagName);
            LastCheckResult = new UpdateCheckResult(current, tagName, isNewer, htmlUrl, assetUrl, assetName);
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
        if (!update.IsUpdateAvailable || string.IsNullOrWhiteSpace(update.AssetDownloadUrl))
            return false;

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

            await using (var remote = await downloadClient.GetStreamAsync(update.AssetDownloadUrl, ct))
            await using (var local = File.Create(tempDownload))
            {
                await remote.CopyToAsync(local, ct);
            }

            if (update.AssetName?.EndsWith(".tar.gz", StringComparison.OrdinalIgnoreCase) == true)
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
                File.Move(stagedExe, currentExe);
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

        await RunCheckAsync(stoppingToken);

        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(ServerConfig.UPDATE_CHECK_INTERVAL_MINUTES));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await RunCheckAsync(stoppingToken);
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
