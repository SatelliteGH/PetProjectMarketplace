using System.Security.Claims;

namespace PetProject.API.Features.Carts.GetCart;

public static class GetCartEndpoint
{
    public static void MapGetCartEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/carts/{id:int}", GetCart)
           .RequireAuthorization();
    }


    private static async Task<IResult> GetCart(int id,
                                               ClaimsPrincipal user,
                                               GetCartHandler handler,
                                               HttpContext context,
                                               CancellationToken cancellationToken)
    {
        string? userIdValue = user.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue, out int userId))
            return Results.Unauthorized();

        GetCartResponse cart = await handler.Handle(id, userId, cancellationToken);

        return Results.Ok(cart);
    }
}