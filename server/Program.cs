using Endpoints;
using Microsoft.AspNetCore.Http.Features;
using Models;
using server.Hubs;
using Services;

var builder = WebApplication.CreateBuilder(args);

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
builder.Services.AddHostedService<CleanupService>();

var app = builder.Build();

app.MapGet("/", () => "Tarantula Server Running");
app.MapGet("/tarantula/devices", (DeviceRegistry registry) => Results.Ok(registry.GetAllDevices()));
app.MapHub<TarantulaHub>("/tarantula");
app.MapFileEndpoints();

app.Run();
