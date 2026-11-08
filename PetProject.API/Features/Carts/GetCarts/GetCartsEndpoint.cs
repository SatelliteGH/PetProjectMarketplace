using System.Security.Claims;
using PetProject.API.Common;
using PetProject.API.Common.Extensions;
using PetProject.API.Features.Carts.GetCart;

namespace PetProject.API.Features.Carts.GetCarts;

public static class GetCartsEndpoint
{
    public static void MapGetCartsEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/carts", GetCarts)
           .WithSummary(nameof(GetCarts).ToDisplayName())
           .WithTags(ApiRouteTags.Carts)
           .RequireAuthorization();
    }


    private static async Task<IResult> GetCarts(ClaimsPrincipal user,
                                                GetCartsHandler handler,
                                                CancellationToken cancellationToken)
    {
        string? userIdValue = user.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue, out int userId))
            return Results.Unauthorized();

        ICollection<GetCartResponse> carts = await handler.Handle(userId, cancellationToken);

        return Results.Ok(carts);
    }
}