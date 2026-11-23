using System.Security.Claims;
using PetProject.API.Common;
using PetProject.API.Common.Extensions;
using PetProject.API.Features.Orders.CancelOrderItem;

namespace PetProject.API.Features.Orders.SellerCancelOrderItem;

public static class SellerCancelOrderItemEndpoint
{
    public static void MapSellerCancelOrderItemEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/seller/order-items/{id:int}/cancel", SellerCancelOrderItem)
           .WithTags(ApiRouteTags.Orders)
           .WithSummary(nameof(SellerCancelOrderItem).ToDisplayName())
           .RequireAuthorization();
    }


    private static async Task<IResult> SellerCancelOrderItem(int id,
                                                             ClaimsPrincipal user,
                                                             SellerCancelOrderItemHandler handler,
                                                             CancellationToken cancellationToken)
    {
        string? userIdValue = user.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue, out int userId))
            return Results.Unauthorized();

        CancelOrderItemResponse response = await handler.Handle(id, userId, cancellationToken);

        return Results.Ok(response);
    }
}
