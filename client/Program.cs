using Microsoft.AspNetCore.SignalR.Client;

var connection = new HubConnectionBuilder()
    .WithUrl("http://100.115.110.3:5168/test")
    .WithAutomaticReconnect()
    .Build();

connection.On<string>("ReceiveMessage", (message) =>
{
    Console.WriteLine($"\n{message}");
});

connection.Reconnecting += error =>
{
    Console.WriteLine("Connection lost. Reconnecting...");
    return Task.CompletedTask;
};

connection.Reconnected += connectionId =>
{
    Console.WriteLine("Reconnected to the server.");
    return Task.CompletedTask;
};

try
{
    await connection.StartAsync();
    Console.WriteLine("Connected to the SignalR hub! Type a message and press Enter (or 'exit' to quit).");
}
catch (Exception ex)
{
    Console.WriteLine($"Error connecting to hub: {ex.Message}");
    return;
}

while (true)
{
    var message = Console.ReadLine();
    if (string.Equals(message, "exit", StringComparison.OrdinalIgnoreCase))
        break;

    if (!string.IsNullOrWhiteSpace(message))
    {
        await connection.InvokeAsync("Sync", message);
    }
}

await connection.DisposeAsync();
