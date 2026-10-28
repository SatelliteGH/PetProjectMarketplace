using System.Security.Claims;
using PetProject.API.Domain.Exceptions;
using PetProject.API.Infrastructure.Authorization;

namespace PetProject.API.Features.Products.PublishProduct;

public static class PublishProductEndpoint
{
    public static void MapPublishProductEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapPost("api/products/{id:int}/publish", PublishProduct)
           .RequireAuthorization(PermissionCodes.ProductsEditOwn);
    }


    private static async Task<IResult> PublishProduct(int id,
                                                      ClaimsPrincipal user,
                                                      PublishProductHandler handler,
                                                      CancellationToken cancellationToken)
    {
        string? userIdValue = user.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue, out int userId))
            return Results.Unauthorized();


        try
        {
            await handler.Handle(id, userId, cancellationToken);
        }
        catch (ProductNotFoundException)
        {
            return Results.NotFound();
        }
        catch (ProductOwnershipException)
        {
            return Results.Forbid();
        }

        return Results.Ok(new { publishedID = id });
    }
}