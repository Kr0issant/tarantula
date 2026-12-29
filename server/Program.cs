using Endpoints;
using Microsoft.AspNetCore.Http.Features;
using Models;
using server.Hubs;
using Services;

string? configPath = null;
for (var i = 0; i < args.Length; i++)
{
    if (args[i] == "--config" && i + 1 < args.Length)
    {
        configPath = args[i + 1];
    }
}

ServerConfig.LoadOrCreate(configPath);

if (args.Contains("--version"))
{
    Console.WriteLine(UpdateService.GetCurrentVersion());
    return;
}

if (args.Contains("--check-update") || args.Contains("--update"))
{
    var updater = new UpdateService();
    var result = await updater.CheckForUpdateAsync();
    Console.WriteLine($"Current version: {result.CurrentVersion}");

    if (result.LatestVersion is null)
    {
        Console.WriteLine("Could not fetch latest release from GitHub.");
        return;
    }

    if (!result.IsUpdateAvailable)
    {
        Console.WriteLine($"Up to date (latest: {result.LatestVersion}).");
        return;
    }

    Console.WriteLine($"Update available: {result.LatestVersion} ({result.ReleaseUrl})");
    if (args.Contains("--update"))
    {
        var applied = await updater.ApplyUpdateAsync(result);
        Console.WriteLine(applied
            ? "Update applied. Restart the service to run the new version."
            : "Update could not be applied automatically.");
    }
    return;
}

var builder = WebApplication.CreateBuilder(args);

if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ASPNETCORE_URLS")) &&
    !args.Any(a => a.StartsWith("--urls", StringComparison.OrdinalIgnoreCase)))
{
    builder.WebHost.UseUrls(ServerConfig.LISTEN_URL);
}

builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = null;
});

builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = long.MaxValue;
});

builder.Services.AddSignalR();
builder.Services.AddSingleton<DeviceRegistry>();
builder.Services.AddSingleton<ClipboardHistoryService>();
builder.Services.AddSingleton<FileStorageService>();
builder.Services.AddSingleton<UpdateService>();
builder.Services.AddHostedService<CleanupService>();
builder.Services.AddHostedService<UpdateCheckBackgroundService>();

var app = builder.Build();

app.MapGet("/", () => $"Tarantula Server v{UpdateService.GetCurrentVersion()} Running");
app.MapGet("/tarantula/version", (UpdateService updater) => Results.Ok(new
{
    Version = UpdateService.GetCurrentVersion(),
    updater.LastCheckResult?.LatestVersion,
    UpdateAvailable = updater.LastCheckResult?.IsUpdateAvailable ?? false
}));
app.MapGet("/tarantula/devices", (DeviceRegistry registry) => Results.Ok(registry.GetAllDevices()));
app.MapHub<TarantulaHub>("/tarantula");
app.MapFileEndpoints();

app.Run();
