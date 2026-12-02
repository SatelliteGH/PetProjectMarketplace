using System.Security.Claims;
using PetProject.API.Common;
using PetProject.API.Common.Extensions;

namespace PetProject.API.Features.Orders.Notifications.MarkNotificationRead;

public static class MarkOrderNotificationReadEndpoint
{
    public static void MapMarkNotificationReadEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/order-notifications/{id:int}/read", MarkNotificationRead)
           .WithTags(ApiRouteTags.Notifications)
           .WithSummary(nameof(MarkNotificationRead).ToDisplayName())
           .RequireAuthorization();
    }


    private static async Task<IResult> MarkNotificationRead(int id,
                                                            ClaimsPrincipal user,
                                                            MarkOrderNotificationReadHandler handler,
                                                            CancellationToken cancellationToken)
    {
        string? userIdValue = user.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue, out int userId))
            return Results.Unauthorized();

        await handler.Handle(id, userId, cancellationToken);

        return Results.NoContent();
    }
}