using System.Security.Claims;
using PetProject.API.Common;
using PetProject.API.Common.Extensions;

namespace PetProject.API.Features.Orders.ConfirmOrderItem;

public static class ConfirmOrderItemEndpoint
{
    public static void MapConfirmOrderItemEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/seller/order-items/{id:int}/confirm", ConfirmOrderItem)
           .WithTags(ApiRouteTags.Orders)
           .WithSummary(nameof(ConfirmOrderItem).ToDisplayName())
           .RequireAuthorization();
    }


    private static async Task<IResult> ConfirmOrderItem(int id,
                                                        ClaimsPrincipal user,
                                                        ConfirmOrderItemHandler handler,
                                                        CancellationToken cancellationToken)
    {
        string? userIdValue = user.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue, out int userId))
            return Results.Unauthorized();

        ConfirmOrderItemResponse response = await handler.Handle(id, userId, cancellationToken);

        return Results.Ok(response);
    }
}
