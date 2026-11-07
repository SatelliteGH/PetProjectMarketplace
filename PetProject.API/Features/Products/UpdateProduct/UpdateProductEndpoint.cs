using System.Security.Claims;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Mvc;
using PetProject.API.Common;
using PetProject.API.Common.Extensions;
using PetProject.API.Infrastructure.Authorization;

namespace PetProject.API.Features.Products.UpdateProduct;

public static class UpdateProductEndpoint
{
    public static void MapUpdateProductEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapPatch("/api/products/{id:int}", UpdateProduct)
           .WithTags(ApiRouteTags.Products)
           .WithSummary(nameof(UpdateProduct).ToDisplayName())
           .RequireAuthorization(PermissionCodes.ProductsEditOwn);
    }


    private static async Task<IResult> UpdateProduct(int id,
                                                     [FromBody] UpdateProductRequest request,
                                                     ClaimsPrincipal user,
                                                     IValidator<UpdateProductRequest> validator,
                                                     UpdateProductHandler handler,
                                                     CancellationToken cancellationToken)
    {
        string? userIdValue = user.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue, out int userId))
            return Results.Unauthorized();

        ValidationResult validationResult = await validator.ValidateAsync(request, cancellationToken);

        if (!validationResult.IsValid)
            return Results.ValidationProblem(validationResult.ToDictionary());


        await handler.Handle(id, userId, request, cancellationToken);
        return Results.NoContent();
    }
}