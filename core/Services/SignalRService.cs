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
public record ServerDeviceInfo(string? ConnectionId, string Nickname, DateTime LastActive);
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
    private HubConnection? _connection;
    private CancellationTokenSource? _connectCts;

    public ConnectionStatus Status { get; private set; } = ConnectionStatus.Disconnected;

    public event Action<ConnectionStatus>? StatusChanged;
    public event Action<string>? DeviceIdAssigned;
    public event Action<List<ServerClipboardEntry>>? ClipboardHistoryReceived;
    public event Action<ServerClipboardEntry>? TextReceived;
    public event Action<List<ServerDeviceInfo>>? DevicesUpdated;
    public event Action<ServerFileMetadata>? FileMetadataReceived;
    public event Action<string>? ErrorOccurred;

    public async Task ConnectAsync(string hubUrl, string? deviceId = null, string? deviceNickname = null)
    {
        await DisconnectAsync();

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
            SetStatus(ConnectionStatus.Disconnected);
        }
        catch (Exception ex)
        {
            SetStatus(ConnectionStatus.Disconnected);
            ErrorOccurred?.Invoke($"Connection failed: {ex.Message}");
        }
    }

    public async Task DisconnectAsync()
    {
        _connectCts?.Cancel();
        _connectCts?.Dispose();
        _connectCts = null;

        if (_connection is not null)
        {
            try
            {
                await _connection.StopAsync();
                await _connection.DisposeAsync();
            }
            catch
            {
                // Ignore cleanup errors on disconnect.
            }
            finally
            {
                _connection = null;
                SetStatus(ConnectionStatus.Disconnected);
            }
        }
    }

    public async Task SendTextAsync(string text)
    {
        if (_connection is null || _connection.State != HubConnectionState.Connected)
        {
            ErrorOccurred?.Invoke("Cannot send: not connected to hub.");
            return;
        }

        await _connection.InvokeAsync("SyncText", text);
    }

    public async Task SetNicknameAsync(string nickname)
    {
        if (_connection is null || _connection.State != HubConnectionState.Connected)
            return;

        await _connection.InvokeAsync("SetNickname", nickname);
    }

    private static string BuildHubUrl(string hubUrl, string? deviceId, string? deviceNickname)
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
