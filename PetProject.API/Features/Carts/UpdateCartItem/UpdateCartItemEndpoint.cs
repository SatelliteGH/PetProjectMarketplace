using System.Security.Claims;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Mvc;
using PetProject.API.Common;
using PetProject.API.Common.Extensions;

namespace PetProject.API.Features.Carts.UpdateCartItem;

public static class UpdateCartItemEndpoint
{
    public static void MapUpdateCartItemEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapPatch("/api/carts/{cartId:int}/items/{productId:int}", UpdateCartItem)
           .WithTags(ApiRouteTags.Carts)
           .WithSummary(nameof(UpdateCartItem).ToDisplayName())
           .RequireAuthorization();
    }


    private static async Task<IResult> UpdateCartItem(int cartId,
                                                      int productId,
                                                      [FromBody] UpdateCartItemRequest request,
                                                      ClaimsPrincipal user,
                                                      IValidator<UpdateCartItemRequest> validator,
                                                      UpdateCartItemHandler handler,
                                                      CancellationToken cancellationToken)
    {
        string? userIdValue = user.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue, out int userId))
            return Results.Unauthorized();

        ValidationResult validationResult = await validator.ValidateAsync(request, cancellationToken);

        if (!validationResult.IsValid)
            return Results.ValidationProblem(validationResult.ToDictionary());

        await handler.Handle(userId, cartId, productId, request, cancellationToken);

        return Results.Ok();
    }
}