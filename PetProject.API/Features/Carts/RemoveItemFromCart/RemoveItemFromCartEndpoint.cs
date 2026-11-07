using System.Security.Claims;
using PetProject.API.Common;
using PetProject.API.Common.Extensions;

namespace PetProject.API.Features.Carts.RemoveItemFromCart;

public static class RemoveItemFromCartEndpoint
{
    public static void MapRemoveItemFromCartEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapDelete("/api/carts/{cartId:int}/items/{productId:int}", RemoveItemFromCart)
           .WithTags(ApiRouteTags.Carts)
           .WithSummary(nameof(RemoveItemFromCart).ToDisplayName())
           .RequireAuthorization();
    }


    private static async Task<IResult> RemoveItemFromCart(int cartId,
                                                          int productId,
                                                          ClaimsPrincipal user,
                                                          RemoveItemFromCartHandler handler,
                                                          CancellationToken cancellationToken)
    {
        string? userIdValue = user.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue, out int userId))
            return Results.Unauthorized();

        await handler.Handle(userId, cartId, productId, cancellationToken);

        return Results.NoContent();
    }
}