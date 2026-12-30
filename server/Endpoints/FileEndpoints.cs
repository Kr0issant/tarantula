using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using server.Hubs;
using Services;

namespace Endpoints;

public static class FileEndpoints
{
    public static IEndpointRouteBuilder MapFileEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/tarantula/files");

        group.MapGet("/{id:guid}", GetFile);
        group.MapGet("/", GetAllFiles);
        group.MapPost("/", UploadFile).DisableAntiforgery();

        return app;
    }

    private static IResult GetFile(string id, FileStorageService storage)
    {
        var result = storage.OpenRead(id);
        if (result is null)
        {
            return Results.NotFound();
        }

        var (stream, metadata) = result.Value;
        return Results.File(stream, "application/octet-stream", metadata.FileName, enableRangeProcessing: true);
    }

    private static IResult GetAllFiles(
        FileStorageService storage,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var (items, totalCount) = storage.GetPaged(page, pageSize);
        return Results.Ok(new
        {
            Page = Math.Max(1, page),
            PageSize = Math.Clamp(pageSize, 1, 100),
            TotalCount = totalCount,
            Items = items
        });
    }

    private static async Task<IResult> UploadFile(
        IFormFile file,
        [FromForm] bool isPermanent,
        [FromForm] bool isQuickie,
        [FromForm] string? senderNickname,
        [FromForm] string? connectionId,
        FileStorageService storage,
        IHubContext<TarantulaHub> hub,
        CancellationToken ct)
    {
        if (file is null || file.Length == 0)
        {
            return Results.BadRequest("File is required.");
        }

        try
        {
            var metadata = await storage.SaveFileAsync(
                file,
                isPermanent,
                isQuickie,
                senderNickname ?? "Guest",
                ct);

            var targets = string.IsNullOrWhiteSpace(connectionId)
                ? hub.Clients.All
                : hub.Clients.AllExcept(connectionId);

            await targets.SendAsync("ReceiveFileMetadata", metadata, CancellationToken.None);
            return Results.Ok(metadata);
        }
        catch (IOException ex)
        {
            return Results.Conflict(new { Error = ex.Message });
        }
    }
}
