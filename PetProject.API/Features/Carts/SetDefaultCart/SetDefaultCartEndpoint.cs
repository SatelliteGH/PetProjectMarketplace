using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using PetProject.API.Common;
using PetProject.API.Common.Extensions;
using PetProject.API.Domain.Exceptions;

namespace PetProject.API.Features.Carts.SetDefaultCart;

public static class SetDefaultCartEndpoint
{
    public static void MapSetDefaultCartEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapPatch("/api/carts/{id:int}/set-default", SetDefaultCart)
           .WithTags(ApiRouteTags.Carts)
           .WithSummary(nameof(SetDefaultCart).ToDisplayName())
           .RequireAuthorization();
    }


    private static async Task<IResult> SetDefaultCart(int id,
                                                      ClaimsPrincipal user,
                                                      HttpContext context,
                                                      CancellationToken cancellationToken, SetDefaultCartHandler handler)
    {
        string? userIdValue = user.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue, out int userId))
            return Results.Unauthorized();

        try
        {
            int cartId = await handler.Handle(id, userId, cancellationToken);

            return Results.Ok(new { id = cartId });
        }
        catch (DbUpdateException exception) when (exception.IsUniqueViolation())
        {
            throw new DefaultCartAlreadyExistsException(userId);
        }
    }
}