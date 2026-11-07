using System.Security.Claims;
using PetProject.API.Common;
using PetProject.API.Common.Extensions;

namespace PetProject.API.Features.Carts.ClearCart;

public static class ClearCartEndpoint
{
    public static void MapClearCartEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapDelete("/api/carts/{cartId:int}/items", ClearCart)
           .WithTags(ApiRouteTags.Carts)
           .WithSummary(nameof(ClearCart).ToDisplayName())
           .RequireAuthorization();
    }


    private static async Task<IResult> ClearCart(int cartId,
                                                 ClaimsPrincipal user,
                                                 ClearCartHandler handler,
                                                 CancellationToken cancellationToken)
    {
        string? userIdValue = user.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue, out int userId))
            return Results.Unauthorized();

        await handler.Handle(userId, cartId, cancellationToken);

        return Results.NoContent();
    }
}
