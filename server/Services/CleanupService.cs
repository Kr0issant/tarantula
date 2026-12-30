using Microsoft.AspNetCore.SignalR;
using Models;
using server.Hubs;

namespace Services;

public class CleanupService : BackgroundService
{
    private readonly FileStorageService _storage;
    private readonly DeviceRegistry _registry;
    private readonly IHubContext<TarantulaHub> _hub;
    private readonly ILogger<CleanupService> _logger;

    public CleanupService(
        FileStorageService storage,
        DeviceRegistry registry,
        IHubContext<TarantulaHub> hub,
        ILogger<CleanupService> logger)
    {
        _storage = storage;
        _registry = registry;
        _hub = hub;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(ServerConfig.CLEANUP_INTERVAL_MINUTES));

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                var evictedFiles = _storage.EvictLruTempFiles();
                var removedDevices = _registry.RemoveExpiredDevices();

                if (evictedFiles > 0)
                {
                    _logger.LogInformation("Evicted {Count} temp file(s) via LRU cleanup.", evictedFiles);
                }

                if (removedDevices > 0)
                {
                    _logger.LogInformation("Removed {Count} expired device(s).", removedDevices);
                    await _hub.Clients.All.SendAsync("DevicesUpdated", _registry.GetAllDevices(), stoppingToken);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(ex, "Cleanup cycle failed.");
            }
        }
    }
}
