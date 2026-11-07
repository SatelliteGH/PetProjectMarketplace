using System.Security.Claims;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Mvc;
using PetProject.API.Common;

namespace PetProject.API.Features.Carts.AddItemToCart;

public static class AddItemToCartEndpoint
{
    public static void MapAddItemToCartEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/carts/items", AddItemToCart)
           .WithTags(ApiRouteTags.Carts)
           .RequireAuthorization();
    }


    private static async Task<IResult> AddItemToCart([FromBody] AddItemToCartRequest request,
                                                     ClaimsPrincipal user,
                                                     AddItemToCartHandler handler,
                                                     IValidator<AddItemToCartRequest> validator,
                                                     CancellationToken cancellationToken)
    {
        string? userIdValue = user.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue, out int userId))
            return Results.Unauthorized();

        ValidationResult validationResult = await validator.ValidateAsync(request, cancellationToken);

        if (!validationResult.IsValid)
            return Results.ValidationProblem(validationResult.ToDictionary());

        await handler.Handle(userId, request, cancellationToken);

        return Results.Ok();
    }
}