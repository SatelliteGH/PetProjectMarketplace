using System.Security.Claims;
using PetProject.API.Common;
using PetProject.API.Common.Extensions;

namespace PetProject.API.Features.Orders.CancelOrderItem;

public static class CancelOrderItemEndpoint
{
    public static void MapCancelOrderItemEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/orders/items/{id:int}/cancel", CancelOrderItem)
           .WithTags(ApiRouteTags.Orders)
           .WithSummary(nameof(CancelOrderItem).ToDisplayName())
           .RequireAuthorization();
    }


    private static async Task<IResult> CancelOrderItem(int id,
                                                       ClaimsPrincipal user,
                                                       CancelOrderItemHandler handler,
                                                       CancellationToken cancellationToken)
    {
        string? userIdValue = user.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue, out int userId))
            return Results.Unauthorized();

        CancelOrderItemResponse response = await handler.Handle(id, userId, cancellationToken);

        return Results.Ok(response);
    }
}
