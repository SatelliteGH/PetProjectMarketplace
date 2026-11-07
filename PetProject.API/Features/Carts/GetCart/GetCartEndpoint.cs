using System.Security.Claims;
using PetProject.API.Common;
using PetProject.API.Common.Extensions;

namespace PetProject.API.Features.Carts.GetCart;

public static class GetCartEndpoint
{
    public static void MapGetCartEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/carts/{id:int}", GetCart)
           .WithTags(ApiRouteTags.Carts)
           .WithSummary(nameof(GetCart).ToDisplayName())
           .RequireAuthorization();
    }


    private static async Task<IResult> GetCart(int id,
                                               ClaimsPrincipal user,
                                               GetCartHandler handler,
                                               CancellationToken cancellationToken)
    {
        string? userIdValue = user.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue, out int userId))
            return Results.Unauthorized();

        GetCartResponse cart = await handler.Handle(id, userId, cancellationToken);

        return Results.Ok(cart);
    }
}