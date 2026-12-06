using server.Hubs;
using Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSignalR();
builder.Services.AddSingleton<DeviceRegistry>();
builder.Services.AddSingleton<ClipboardHistoryService>();

var app = builder.Build();

app.MapGet("/", () => "Tarantula Server Running");

app.MapHub<TarantulaHub>("/tarantula");

app.Run();
