using server.Hubs;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSignalR();

var app = builder.Build();

app.MapGet("/", () => "Starting Server");

app.MapHub<TestHub>("/test");

app.Run();
