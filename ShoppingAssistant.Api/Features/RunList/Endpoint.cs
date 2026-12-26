using Microsoft.AspNetCore.Routing;

namespace ShoppingAssistant.Features.RunList;

public static class Endpoint
{
    public static void MapRunListEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/list/run", async (
            RunRequest request,
            Handler handler,
            CancellationToken cancellationToken) =>
        {
            if (string.IsNullOrWhiteSpace(request.ListId))
                return Results.BadRequest(new { error = "listId is required" });

            if (string.IsNullOrWhiteSpace(request.Message))
                return Results.BadRequest(new { error = "message is required" });

            var response = await handler.HandleAsync(request, cancellationToken);
            return Results.Ok(response);
        });
    }
}
