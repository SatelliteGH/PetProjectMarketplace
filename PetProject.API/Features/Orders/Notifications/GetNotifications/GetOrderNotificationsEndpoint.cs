using System.Security.Claims;
using PetProject.API.Common;
using PetProject.API.Common.Extensions;

namespace PetProject.API.Features.Orders.Notifications.GetNotifications;

public static class GetOrderNotificationsEndpoint
{
    public static void MapGetNotificationsEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/order-notifications", GetNotifications)
           .WithTags(ApiRouteTags.Notifications)
           .WithSummary(nameof(GetNotifications).ToDisplayName())
           .RequireAuthorization();
    }


    private static async Task<IResult> GetNotifications(ClaimsPrincipal user,
                                                        GetOrderNotificationsHandler handler,
                                                        CancellationToken cancellationToken)
    {
        string? userIdValue = user.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue, out int userId))
            return Results.Unauthorized();

        IReadOnlyList<OrderNotificationResponse> notifications = await handler.Handle(userId, cancellationToken);

        return Results.Ok(notifications);
    }
}