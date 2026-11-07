using System.Security.Claims;
using PetProject.API.Common;
using PetProject.API.Common.Extensions;
using PetProject.API.Infrastructure.Authorization;

namespace PetProject.API.Features.Products.PublishProduct;

public static class PublishProductEndpoint
{
    public static void MapPublishProductEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapPost("api/products/{id:int}/publish", PublishProduct)
           .WithTags(ApiRouteTags.Products)
           .WithSummary(nameof(PublishProduct).ToDisplayName())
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


        await handler.Handle(id, userId, cancellationToken);

        return Results.Ok(new { publishedID = id });
    }
}