using Microsoft.AspNetCore.SignalR.Client;

namespace client.Services;

public enum ConnectionStatus
{
    Disconnected,
    Connecting,
    Connected,
    Reconnecting
}

public record ServerClipboardEntry(string SenderNickname, string Text, DateTime CreatedAt);
public record ServerDeviceInfo(string? DeviceId, string Nickname, bool IsConnected, DateTime LastActive);
public record ServerFileMetadata(
    string Id,
    string FileName,
    long SizeBytes,
    string SenderNickname,
    bool IsPermanent,
    bool IsQuickie,
    DateTime UploadedAt,
    DateTime LastAccessedAt);

public class SignalRService : IAsyncDisposable
{
    private readonly SemaphoreSlim _lifecycleLock = new(1, 1);
    private HubConnection? _connection;
    private CancellationTokenSource? _connectCts;

    public ConnectionStatus Status { get; private set; } = ConnectionStatus.Disconnected;
    public string? ConnectionId => _connection?.ConnectionId;

    public event Action<ConnectionStatus>? StatusChanged;
    public event Action<string>? DeviceIdAssigned;
    public event Action<List<ServerClipboardEntry>>? ClipboardHistoryReceived;
    public event Action<ServerClipboardEntry>? TextReceived;
    public event Action<List<ServerDeviceInfo>>? DevicesUpdated;
    public event Action<ServerFileMetadata>? FileMetadataReceived;
    public event Action<string>? ErrorOccurred;

    public async Task ConnectAsync(string hubUrl, string? deviceId = null, string? deviceNickname = null)
    {
        CancelPendingConnect();
        await _lifecycleLock.WaitAsync();
        try
        {
            await DisconnectInternalAsync();

            SetStatus(ConnectionStatus.Connecting);

            var urlWithQuery = BuildHubUrl(hubUrl, deviceId, deviceNickname);

            _connection = new HubConnectionBuilder()
                .WithUrl(urlWithQuery)
                .WithAutomaticReconnect()
                .Build();

            _connection.On<string>("AssignedDeviceId", assignedId =>
            {
                DeviceIdAssigned?.Invoke(assignedId);
            });

            _connection.On<List<ServerClipboardEntry>>("ClipboardHistory", entries =>
            {
                ClipboardHistoryReceived?.Invoke(entries);
            });

            _connection.On<ServerClipboardEntry>("ReceiveText", entry =>
            {
                TextReceived?.Invoke(entry);
            });

            _connection.On<List<ServerDeviceInfo>>("DevicesUpdated", devices =>
            {
                DevicesUpdated?.Invoke(devices);
            });

            _connection.On<ServerFileMetadata>("ReceiveFileMetadata", metadata =>
            {
                FileMetadataReceived?.Invoke(metadata);
            });

            _connection.Reconnecting += _ =>
            {
                SetStatus(ConnectionStatus.Reconnecting);
                return Task.CompletedTask;
            };

            _connection.Reconnected += _ =>
            {
                SetStatus(ConnectionStatus.Connected);
                return Task.CompletedTask;
            };

            _connection.Closed += _ =>
            {
                SetStatus(ConnectionStatus.Disconnected);
                return Task.CompletedTask;
            };

            _connectCts = new CancellationTokenSource();
            var ct = _connectCts.Token;

            try
            {
                await _connection.StartAsync(ct);
                SetStatus(ConnectionStatus.Connected);
            }
            catch (OperationCanceledException)
            {
                await DisconnectInternalAsync();
            }
            catch (Exception ex)
            {
                await DisconnectInternalAsync();
                ErrorOccurred?.Invoke($"Connection failed: {ex.Message}");
            }
        }
        finally
        {
            _lifecycleLock.Release();
        }
    }

    public async Task DisconnectAsync()
    {
        CancelPendingConnect();
        await _lifecycleLock.WaitAsync();
        try
        {
            await DisconnectInternalAsync();
        }
        finally
        {
            _lifecycleLock.Release();
        }
    }

    private void CancelPendingConnect()
    {
        try
        {
            _connectCts?.Cancel();
        }
        catch (ObjectDisposedException)
        {
            // Ignore if already disposed.
        }
    }

    private async Task DisconnectInternalAsync()
    {
        var cts = Interlocked.Exchange(ref _connectCts, null);
        if (cts is not null)
        {
            try { cts.Cancel(); } catch (ObjectDisposedException) { }
            cts.Dispose();
        }

        if (_connection is not null)
        {
            var conn = _connection;
            _connection = null;
            try
            {
                await conn.StopAsync();
                await conn.DisposeAsync();
            }
            catch
            {
                // Ignore cleanup errors on disconnect.
            }
            finally
            {
                SetStatus(ConnectionStatus.Disconnected);
            }
        }
        else if (Status != ConnectionStatus.Disconnected)
        {
            SetStatus(ConnectionStatus.Disconnected);
        }
    }

    public async Task<bool> SendTextAsync(string text)
    {
        var conn = _connection;
        if (conn is null || conn.State != HubConnectionState.Connected)
        {
            ErrorOccurred?.Invoke("Cannot send: not connected to hub.");
            return false;
        }

        try
        {
            await conn.InvokeAsync("SyncText", text);
            return true;
        }
        catch (Exception ex)
        {
            ErrorOccurred?.Invoke($"Failed to send text: {ex.Message}");
            return false;
        }
    }

    public async Task SetNicknameAsync(string nickname)
    {
        var conn = _connection;
        if (conn is null || conn.State != HubConnectionState.Connected)
            return;

        try
        {
            await conn.InvokeAsync("SetNickname", nickname);
        }
        catch (Exception ex)
        {
            ErrorOccurred?.Invoke($"Failed to update nickname: {ex.Message}");
        }
    }

    public static string BuildHubUrl(string hubUrl, string? deviceId, string? deviceNickname)
    {
        var baseUrl = hubUrl.Trim().TrimEnd('/');
        if (!baseUrl.EndsWith("/tarantula", StringComparison.OrdinalIgnoreCase))
        {
            baseUrl += "/tarantula";
        }

        var queryParts = new List<string>();

        if (!string.IsNullOrWhiteSpace(deviceId))
            queryParts.Add($"deviceId={Uri.EscapeDataString(deviceId)}");

        if (!string.IsNullOrWhiteSpace(deviceNickname))
            queryParts.Add($"deviceNickname={Uri.EscapeDataString(deviceNickname)}");

        return queryParts.Count > 0
            ? $"{baseUrl}?{string.Join("&", queryParts)}"
            : baseUrl;
    }

    private void SetStatus(ConnectionStatus status)
    {
        Status = status;
        StatusChanged?.Invoke(status);
    }

    public async ValueTask DisposeAsync()
    {
        await DisconnectAsync();
    }
}
