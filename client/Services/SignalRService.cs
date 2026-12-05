using Microsoft.AspNetCore.SignalR.Client;

namespace client.Services;

public enum ConnectionStatus
{
    Disconnected,
    Connecting,
    Connected,
    Reconnecting
}

public class SignalRService : IAsyncDisposable
{
    private HubConnection? _connection;

    public ConnectionStatus Status { get; private set; } = ConnectionStatus.Disconnected;

    public event Action<ConnectionStatus>? StatusChanged;
    public event Action<string>? MessageReceived;
    public event Action<string>? DeviceIdAssigned;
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

        _connection.On<string>("ReceiveMessage", message =>
        {
            MessageReceived?.Invoke(message);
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

        try
        {
            await _connection.StartAsync();
            SetStatus(ConnectionStatus.Connected);
        }
        catch (Exception ex)
        {
            SetStatus(ConnectionStatus.Disconnected);
            ErrorOccurred?.Invoke($"Connection failed: {ex.Message}");
        }
    }

    public async Task DisconnectAsync()
    {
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

    public async Task SendTextAsync(string message)
    {
        if (_connection is null || _connection.State != HubConnectionState.Connected)
        {
            ErrorOccurred?.Invoke("Cannot send: not connected to hub.");
            return;
        }

        await _connection.InvokeAsync("Sync", message);
    }

    private static string BuildHubUrl(string hubUrl, string? deviceId, string? deviceNickname)
    {
        var separator = hubUrl.Contains('?') ? "&" : "?";
        var queryParts = new List<string>();

        if (!string.IsNullOrWhiteSpace(deviceId))
            queryParts.Add($"deviceId={Uri.EscapeDataString(deviceId)}");

        if (!string.IsNullOrWhiteSpace(deviceNickname))
            queryParts.Add($"deviceNickname={Uri.EscapeDataString(deviceNickname)}");

        return queryParts.Count > 0
            ? $"{hubUrl}{separator}{string.Join("&", queryParts)}"
            : hubUrl;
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
